using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Shared plumbing for the three bakery screens (Mix, Oven, Top): layout lookups, sprite helpers, the Done button, the HUD
/// (step tracker + instruction strip) and pointer input.
///
/// Input is POLLED once per Tick (Godot note: _Process-style polling, i.e. asking Input every frame, instead of reacting to events).
/// The pointer is the mouse position and "down" is the station_hold action, but only while this tab is current: station_hold includes
/// the left mouse button, so a click on a tab button would otherwise leak into a hidden screen. Smoke tests switch on
/// <see cref="ScriptedInput"/> and drive <see cref="SetPointer"/> / <see cref="SetDown"/> instead of the real mouse.
/// </summary>
public abstract partial class BakeryStationBase : Control, IStationScreen
{
	private static StationLayout _layout;
	private static readonly string[] StepNames = { "Mix", "Bake", "Top" };

	private readonly List<Tween> _tweens = new();
	private bool _prevDown, _doneHooked;
	private Vector2 _pointer, _lastMouse;
	private bool _down;
	private Tween _bounce;
	private const float KeyPointerSpeed = 90f; // px per second for the arrow-key virtual pointer

	protected StationShell Shell { get; private set; }
	protected abstract string LayoutScreen { get; }
	protected Button DoneButton { get; } = new();

	public event Action<IReadOnlyList<StationStepScore>> Finished;

	public bool IsActive { get; private set; }
	/// <summary>True: ignore the real mouse and keys (smoke tests, scripted play).</summary>
	public bool ScriptedInput { get; set; }
	public Vector2 Pointer => _pointer;
	public bool PointerDown => _down;
	// Test and HUD-layout hooks (read only)
	public bool DoneButtonVisible() => DoneButton.Visible;
	public Vector2 DoneButtonPosition() => DoneButton.Position;
	public string ShellInstruction() => Shell?.Instructions.Sentence;
	public bool BounceRunning => _bounce != null && _bounce.IsValid() && _bounce.IsRunning();

	protected BakeryStationBase()
	{
		StationArt.RegisterAll(); // idempotent: puts the station art keys into ArtCatalog
		MouseFilter = MouseFilterEnum.Ignore;
		TextureFilter = TextureFilterEnum.Nearest;
		SetAnchorsPreset(LayoutPreset.FullRect);

		DoneButton.Text = "Done";
		DoneButton.FocusMode = FocusModeEnum.None; // Space is station_hold; a focused button would also fire on Space
		DoneButton.Size = new Vector2(52, 16);
		DoneButton.CustomMinimumSize = new Vector2(52, 16);
		DoneButton.Visible = false;
		AddChild(DoneButton);
	}

	protected static StationLayout Layout => _layout ??= StationLayout.Load();

	protected Rect2 Part(string part)
	{
		var r = Layout.Part(LayoutScreen, part);
		return new Rect2(r.Position, r.Size);
	}

	// --- sprite helpers -------------------------------------------------------------------------------------------------
	public static string PastryKey(ItemId pastry, string state) => $"pastries__{pastry.ToString().ToLowerInvariant()}_{state}";
	public static string IngredientKey(Ingredient i) => $"ingredients__{i.ToString().ToLowerInvariant()}";

	protected TextureRect AddSprite(string key, Vector2 position, Node parent = null)
	{
		var tex = ArtCatalog.Get(key);
		var rect = new TextureRect
		{
			Texture = tex,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = TextureFilterEnum.Nearest,
			MouseFilter = MouseFilterEnum.Ignore,
			Size = tex.GetSize(),
			Position = position.Floor(),
		};
		(parent ?? this).AddChild(rect);
		return rect;
	}

	protected static void SetTexture(TextureRect sprite, string key)
	{
		var tex = ArtCatalog.Get(key);
		sprite.Texture = tex;
		sprite.Size = tex.GetSize();
	}

	/// <summary>Bottom-centre aligns a sprite of its own size inside an anchor rect (things sit on a tray or shelf).</summary>
	protected static Vector2 SitIn(Rect2 anchor, Vector2 spriteSize) =>
		new(Mathf.Floor(anchor.Position.X + (anchor.Size.X - spriteSize.X) / 2), anchor.End.Y - spriteSize.Y);

	protected static Vector2 CentreIn(Rect2 anchor, Vector2 spriteSize) =>
		new(Mathf.Floor(anchor.Position.X + (anchor.Size.X - spriteSize.X) / 2), Mathf.Floor(anchor.Position.Y + (anchor.Size.Y - spriteSize.Y) / 2));

	/// <summary>A Tween is Godot's built-in animation helper; this one is remembered so _ExitTree can kill it.</summary>
	protected Tween NewTween()
	{
		if (!IsInsideTree()) return null;
		var t = CreateTween();
		_tweens.Add(t);
		if (_tweens.Count > 16) _tweens.RemoveAll(x => !x.IsValid());
		return t;
	}

	/// <summary>Slides a sprite to a spot and hides it (a refused drag bouncing home). Without a tree it just hides.</summary>
	protected void BounceHome(TextureRect sprite, Vector2 home)
	{
		StopBounce();
		var tween = NewTween();
		if (tween == null) { sprite.Visible = false; return; }
		_bounce = tween;
		tween.TweenProperty(sprite, "position", home.Floor(), 0.18).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		tween.TweenCallback(Callable.From(() => { if (IsInstanceValid(sprite)) sprite.Visible = false; }));
	}

	/// <summary>Cancels a running bounce so its callback cannot hide or move the sprite once a new drag has started.</summary>
	protected void StopBounce()
	{
		if (_bounce != null && _bounce.IsValid()) _bounce.Kill();
		_bounce = null;
	}

	// --- HUD ------------------------------------------------------------------------------------------------------------
	protected void SetHud(int stepIndex, string sentence, params string[] chips)
	{
		if (Shell == null || !IsActive) return;
		Shell.Steps.Set(StepNames, stepIndex);
		Shell.Instructions.Set(StepNames[stepIndex], sentence, chips);
	}

	protected void ShowDone(bool visible)
	{
		DoneButton.Visible = visible;
	}

	protected void RaiseFinished(params StepResult[] results)
	{
		var list = new List<StationStepScore>();
		foreach (var r in results) list.Add(new StationStepScore(r.Step.ToString(), r.Score));
		Finished?.Invoke(list);
	}

	// --- IStationScreen ---------------------------------------------------------------------------------------------------
	public virtual void Bind(StationShell shell) => Shell = shell;

	public void Enter()
	{
		IsActive = true;
		_prevDown = ScriptedInput ? _down : Input.IsActionPressed("station_hold"); // swallow the click that selected this tab
		OnEnter();
	}

	public void Exit()
	{
		IsActive = false;
		OnExit();
	}

	public void Tick(double dt)
	{
		bool pressed = false, released = false;
		if (IsActive)
		{
			if (!ScriptedInput)
			{
				// Mouse movement wins; otherwise the arrow keys (station_left/right/up/down) nudge a virtual pointer,
				// and station_hold (Space, or the mouse button) is "down". Confirm (Z) is Done.
				var mouse = GetLocalMousePosition();
				if (mouse != _lastMouse) { _lastMouse = mouse; _pointer = mouse; }
				var key = Input.GetVector("station_left", "station_right", "station_up", "station_down");
				if (key != Vector2.Zero)
					_pointer = (_pointer + key * KeyPointerSpeed * (float)dt).Clamp(Vector2.Zero, new Vector2(319, 179)).Floor();
				_down = Input.IsActionPressed("station_hold");
			}
			pressed = _down && !_prevDown;
			released = !_down && _prevDown;
			_prevDown = _down;
		}
		OnTick(dt, pressed, released);
	}

	public void SetPointer(Vector2 p) => _pointer = p;
	public void SetDown(bool down) => _down = down;

	/// <summary>Finish this step (the Done button, or the confirm key).</summary>
	public virtual void Done() { }

	public override void _EnterTree()
	{
		if (_doneHooked) return;
		DoneButton.Pressed += OnDonePressed;
		_doneHooked = true;
	}

	public override void _ExitTree()
	{
		if (_doneHooked) DoneButton.Pressed -= OnDonePressed;
		_doneHooked = false;
		foreach (var t in _tweens) t?.Kill();
		_tweens.Clear();
		_bounce = null;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!IsActive || ScriptedInput || !DoneButton.Visible) return;
		if (@event.IsActionPressed("confirm")) { Done(); AcceptEvent(); }
	}

	private void OnDonePressed() => Done();

	protected virtual void OnEnter() { }
	protected virtual void OnExit() { }
	/// <summary>Every frame for every screen (active or not). pressed/released are only ever true while active.</summary>
	protected abstract void OnTick(double dt, bool pressed, bool released);
}
