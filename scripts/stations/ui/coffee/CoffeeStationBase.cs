using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Shared plumbing for the two coffee screens (Espresso, Milk): the <see cref="IStationScreen"/> life cycle, input, the HUD text
/// and turning step results into <see cref="StationStepScore"/>s. Each screen draws itself purely from the shared
/// <see cref="CoffeeOrderRun"/> (whatever step the run is on decides what is shown), so the two screens stay in step without talking
/// to each other.
///
/// Input rules (see WP-L notes): the hold button (station_hold = Space or left mouse) is only read through _UnhandledInput while this
/// tab is current, so a click on a tab or HUD button never starts a grind. Arrows/WASD (station_left/right/up/down) and the mouse
/// position are polled in Tick only while active.
/// Godot notes: _UnhandledInput receives events no Control consumed (so every node here uses MouseFilter Ignore);
/// GetLocalMousePosition is in the 320x180 game pixels because the whole game is stretched by the viewport.
///
/// Test hooks (public): <see cref="HoldPressed"/>, <see cref="HoldReleased"/>, <see cref="SetSteer"/>, <see cref="SetPointer"/>.
/// They do exactly what the real input does and work whether or not the tab is current.
/// </summary>
public abstract partial class CoffeeStationBase : Control, IStationScreen
{
	public const int KeyPointerSpeedPxPerSecond = 70;

	private static StationLayout _layout;
	private static bool _artRegistered;
	private StationShell _shell;
	private string _hudKey;
	private Vector2? _scriptSteer;
	private Vector2? _scriptPointer;
	private Vector2 _lastMouse = new(float.NaN, float.NaN);
	private bool _raised;

	public event Action<IReadOnlyList<StationStepScore>> Finished;

	/// <summary>The order being made (null until Setup).</summary>
	public CoffeeOrderRun Run { get; private set; }
	public bool Active { get; private set; }
	/// <summary>Where the pointer is (game pixels): the mouse, or a cursor moved by the arrow keys.</summary>
	public Vector2 Pointer { get; protected set; } = new Vector2(160, 90);
	/// <summary>True once the pointer moved since the hold began (mouse or keys), so a stale cursor position is not used as an order.</summary>
	protected bool PointerMoved { get; set; }
	/// <summary>True when the pointer's latest move came from the real mouse (or SetPointer), not the arrow keys. Steam uses this so arrow steering is not undone by a stale pointer.</summary>
	protected bool PointerFromMouse { get; set; }
	/// <summary>This tick's steer input, -1..1 per axis (scripted value, or the arrow keys).</summary>
	protected Vector2 Steer { get; private set; }
	protected bool HeldByMouse { get; set; }
	protected bool Held { get; set; }

	protected static StationLayout Layout => _layout ??= StationLayout.Load();
	/// <summary>"espresso" or "milk": the screen key in layout.json.</summary>
	protected abstract string ScreenKey { get; }
	/// <summary>The steps this screen performs.</summary>
	protected abstract StepId[] MySteps { get; }

	/// <summary>The step this screen is waiting for input on, or null (no work for this drink, not its turn yet, or finished).</summary>
	public StepId? Stage => Run != null && !Run.IsDone && Array.IndexOf(MySteps, Run.Current) >= 0 ? Run.Current : null;
	/// <summary>True if this drink uses any of this screen's steps.</summary>
	public bool HasWork => Run != null && Run.Steps.Any(s => Array.IndexOf(MySteps, s) >= 0);
	/// <summary>True once every step this screen owns for the drink has a result.</summary>
	public bool IsFinished => HasWork && Run.Steps.Where(s => Array.IndexOf(MySteps, s) >= 0).All(s => Run.Results.Any(r => r.Step == s));

	protected CoffeeStationBase()
	{
		if (!_artRegistered) { StationArt.RegisterAll(); _artRegistered = true; }
		MouseFilter = MouseFilterEnum.Ignore;
		TextureFilter = TextureFilterEnum.Nearest;
		CustomMinimumSize = new Vector2(StationShell.BaseWidth, StationShell.BaseHeight);
		Size = new Vector2(StationShell.BaseWidth, StationShell.BaseHeight);
	}

	// ---- IStationScreen ----
	public void Bind(StationShell shell) => _shell = shell;

	public void Enter()
	{
		Active = true;
		if (IsInsideTree())
		{
			_lastMouse = GetLocalMousePosition().Round();
			// Start from where the mouse really is (if it is over the screen), not the position left by the last order.
			if (_scriptPointer == null && new Rect2(Vector2.Zero, Size).HasPoint(_lastMouse)) Pointer = _lastMouse;
		}
		RefreshHud(true);
	}

	public void Exit()
	{
		Active = false;
		CancelHold();
	}

	public void Tick(double dt)
	{
		if (Run == null) return;
		Steer = _scriptSteer ?? Vector2.Zero;
		if (Active && _scriptSteer == null && IsInsideTree()) PollInput(dt);
		_scriptSteer = null;
		OnTick(dt);
		Render();
		RefreshHud(false);
	}

	/// <summary>Starts (or restarts) the screen for an order. Call before Enter; the run's lazily created models are read as steps begin.</summary>
	public void Setup(CoffeeOrderRun run)
	{
		Run = run ?? throw new ArgumentNullException(nameof(run));
		Held = false; HeldByMouse = false; PointerMoved = false; PointerFromMouse = false; _raised = false;
		OnSetup();
		ShowParts();
		Render();
		RefreshHud(true);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!Active || Run == null) return;
		if (@event.IsActionPressed("station_hold"))
		{
			HoldPressed(@event is InputEventMouseButton);
			GetViewport().SetInputAsHandled();
		}
		else if (@event.IsActionReleased("station_hold"))
		{
			HoldReleased();
		}
	}

	public override void _ExitTree()
	{
		Active = false; // nothing subscribed to autoloads here; just make sure a removed screen reads no input
	}

	// ---- test hooks ----
	/// <summary>Same as pressing station_hold (Space or left mouse).</summary>
	public void HoldPressed(bool fromMouse = false)
	{
		if (Run == null) return;
		HeldByMouse = fromMouse;
		PointerMoved = false;
		PointerFromMouse = false;
		OnHoldPressed();
		Render();
	}

	/// <summary>Same as releasing station_hold.</summary>
	public void HoldReleased()
	{
		if (Run == null) return;
		OnHoldReleased();
		Render();
	}

	/// <summary>Scripted arrow-key input for the next Tick only (-1..1 per axis).</summary>
	public void SetSteer(double dx, double dy) => _scriptSteer = new Vector2((float)Math.Clamp(dx, -1, 1), (float)Math.Clamp(dy, -1, 1));

	/// <summary>Scripted pointer position (game pixels); from now on the real mouse and keys no longer move it.</summary>
	public void SetPointer(Vector2 p)
	{
		_scriptPointer = p;
		Pointer = p;
		PointerMoved = true;
		PointerFromMouse = true;
	}

	/// <summary>Hides every part sprite/view until the first Setup, so a screen used without Setup does not show all parts at once. Call at the end of a subclass constructor.</summary>
	protected void HideParts() { foreach (var c in GetChildren()) if (c is CanvasItem ci) ci.Visible = false; }
	private void ShowParts() { foreach (var c in GetChildren()) if (c is CanvasItem ci) ci.Visible = true; }   // Render then hides what the step does not need

	// ---- for subclasses ----
	protected abstract void OnSetup();
	protected abstract void OnTick(double dt);
	protected abstract void OnHoldPressed();
	protected abstract void OnHoldReleased();
	/// <summary>Called when the tab is left mid-hold: release the models without finishing the step.</summary>
	protected abstract void OnCancelHold();
	/// <summary>Updates every sprite and view from the models.</summary>
	protected abstract void Render();
	/// <summary>Step name, one sentence and key chips for the instruction strip. The key changes whenever the text should be rebuilt.</summary>
	protected abstract (string key, string name, string sentence, string[] chips) HudText();

	protected void CancelHold()
	{
		if (Held) OnCancelHold();
		Held = false;
	}

	/// <summary>Submits a step result to the run, plays a sound hook and raises Finished once all of this screen's steps are done.</summary>
	protected void Submit(StepResult r)
	{
		if (!Run.Submit(r)) return;
		AudioHooks.Instance?.PlaySfx(SfxId.Confirm);
		if (!_raised && IsFinished)
		{
			_raised = true;
			var mine = Run.Results.Where(x => Array.IndexOf(MySteps, x.Step) >= 0)
				.Select(x => new StationStepScore(x.Step.ToString(), x.Score)).ToList();
			Finished?.Invoke(mine);
		}
	}

	/// <summary>A sprite at a layout part's top-left with a texture from the catalog.</summary>
	protected TextureRect AddSprite(string part, string artKey)
	{
		var rect = Layout.Part(ScreenKey, part);
		var sprite = new TextureRect
		{
			MouseFilter = MouseFilterEnum.Ignore,
			Texture = ArtCatalog.Get(artKey),
			Position = new Vector2(rect.Position.X, rect.Position.Y),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
		};
		sprite.Size = sprite.Texture.GetSize();
		AddChild(sprite);
		return sprite;
	}

	protected static void SetTexture(TextureRect sprite, string artKey)
	{
		var tex = ArtCatalog.Get(artKey);
		if (sprite.Texture != tex) sprite.Texture = tex;
	}

	protected T AddAtPart<T>(string part, T node) where T : Control
	{
		var rect = Layout.Part(ScreenKey, part);
		node.Position = new Vector2(rect.Position.X, rect.Position.Y);
		node.Size = new Vector2(rect.Size.X, rect.Size.Y);
		node.MouseFilter = MouseFilterEnum.Ignore;
		AddChild(node);
		return node;
	}

	private void PollInput(double dt)
	{
		var axis = new Vector2(Input.GetAxis("station_left", "station_right"), Input.GetAxis("station_up", "station_down"));
		if (axis != Vector2.Zero) Steer = axis;
		if (_scriptPointer != null) return;
		var mouse = GetLocalMousePosition().Round();
		if (mouse != _lastMouse)
		{
			if (!float.IsNaN(_lastMouse.X)) { Pointer = mouse; PointerMoved = true; PointerFromMouse = true; }
			_lastMouse = mouse;
		}
		if (axis != Vector2.Zero)
		{
			Pointer += axis * (float)(KeyPointerSpeedPxPerSecond * dt);
			PointerMoved = true;
		}
	}

	private void RefreshHud(bool force)
	{
		if (!Active || _shell == null || Run == null) return;
		var (key, name, sentence, chips) = HudText();
		if (!force && key == _hudKey) return;
		_hudKey = key;
		var names = Run.Steps.Select(s => s.ToString()).ToList();
		int index = Run.IsDone ? names.Count : Run.Results.Count;
		_shell.Steps.Set(names, index);
		_shell.Instructions.Set(name, sentence, chips);
	}
}
