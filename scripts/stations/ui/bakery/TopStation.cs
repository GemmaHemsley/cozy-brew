using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Bakery step 3: finish the baked pastry. Pick the right tool from the shelf, then
/// drizzle = hold and trace the dotted guide, dust = hover the sifter over the pastry, streusel / berries = click the markers.
/// Press Done to plate it. Drives a <see cref="ToppingModel"/>. The muffin has big hero art; the other pastries use their 16 px
/// sprite scaled x4 (nearest) until hero art exists. The dotted guide is the MODEL's ghost path (it is what gets scored),
/// not layout.json's muffin path, which would not match the scoring.
/// </summary>
public partial class TopStation : BakeryStationBase
{
	private const float SampleStepPx = 1.5f;
	private static readonly string[] ToolParts = { "tool_icing", "tool_sifter", "tool_sprinkles", "tool_berries", "tool_streusel" };
	private static readonly string[] ToolKeys =
	{
		StationArtKeys.TopToolIcing, StationArtKeys.TopToolSifter, StationArtKeys.TopToolSprinkles,
		StationArtKeys.TopToolBerries, StationArtKeys.TopToolStreusel,
	};
	private static readonly ToppingKind?[] ToolKind = { ToppingKind.Drizzle, ToppingKind.Dust, null, ToppingKind.Berries, ToppingKind.Streusel };

	private readonly TextureRect[] _tools = new TextureRect[5];
	private readonly TextureRect _hero, _held;
	private readonly ColorRect _toolBar = new() { Color = Palette.Lamplight, Size = new Vector2(12, 1), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
	private readonly TraceView _trace = new();
	private readonly TopOverlay _overlay = new();
	private readonly MeterView _meter = new();
	private readonly TextureRect[] _plates = new TextureRect[2];
	private readonly List<ItemId> _plated = new();
	private ToppingModel _topping;
	private ItemId _pastry;
	private int _tool = -1;
	private Rect2 _heroRect, _target;
	private Vector2 _lastPen;
	private bool _hasPen, _finished;
	private double _clock;
	private double _shownCoverage = -1;

	protected override string LayoutScreen => "top";
	public ToppingModel Model => _topping;
	public int SelectedTool => _tool;
	public bool IsFinished => _finished;
	public int PlatedCount => _plated.Count;
	public Rect2 HeroRect => _heroRect;
	/// <summary>The pastry area the model's 0..1 coordinates map onto, in screen pixels.</summary>
	public Rect2 Target => _target;
	public Rect2 ToolRect(string name) => Part("tool_" + name);
	public bool HeroIsMuffinArt { get; private set; }
	public bool HeroShown => _hero.Visible;
	public Vector2 HeroSize => _hero.Size;
	public Vector2 HeldPosition => _held.Position;
	public bool HeldShown => _held.Visible;
	public TopOverlay Overlay => _overlay;
	public TraceView Trace => _trace;
	public int GhostCount => _overlay.GhostCount;
	public MeterView Meter => _meter;
	public string PlateKey(int i) => i < _plated.Count ? PastryKey(_plated[i], "topped") : null;

	public Vector2 ToScreen(Pt n) => _target.Position + new Vector2((float)n.X, (float)n.Y) * _target.Size;

	public TopStation()
	{
		for (int i = 0; i < _tools.Length; i++)
			_tools[i] = AddSprite(ToolKeys[i], Part(ToolParts[i]).Position);
		_hero = AddSprite(StationArtKeys.PartTopHeroMuffinPlain, Part("hero_pastry").Position);
		AddChild(_toolBar);
		AddChild(_overlay);
		AddChild(_trace); // the player's line draws over the guide dots
		for (int i = 0; i < _plates.Length; i++)
		{
			_plates[i] = AddSprite(StationArtKeys.PastryMuffinTopped, Part("plate_" + i).Position);
			_plates[i].Visible = false;
		}
		_meter.CustomMinimumSize = Vector2.Zero;
		_meter.Vertical = true;
		_meter.Position = new Vector2(208, 48); _meter.Size = new Vector2(10, 60);
		_meter.Visible = false;
		AddChild(_meter);
		_held = AddSprite(StationArtKeys.PartTopHeldTool, Part("held_tool").Position);
		_held.Visible = false;
		DoneButton.Position = new Vector2(262, 17);
		_overlay.Size = new Vector2(320, 180);
	}

	/// <summary>Start (or restart) a topping job for a pastry. Call before Enter.</summary>
	public void Setup(ToppingModel topping, ItemId pastry)
	{
		_topping = topping ?? throw new ArgumentNullException(nameof(topping));
		_pastry = pastry;
		_finished = false; _tool = -1; _hasPen = false; _shownCoverage = -1;
		_heroRect = Part("hero_pastry");
		HeroIsMuffinArt = pastry == ItemId.Muffin;
		_hero.Visible = true;
		if (HeroIsMuffinArt)
		{
			SetTexture(_hero, StationArtKeys.PartTopHeroMuffinPlain);
			_hero.Position = _heroRect.Position;
			_target = new Rect2(_heroRect.Position + new Vector2(8, 10), new Vector2(54, 24)); // the dome of the muffin
		}
		else
		{
			SetTexture(_hero, PastryKey(pastry, "golden"));
			_hero.Size = _hero.Size * 4; // Godot note: TextureRect with ExpandMode IgnoreSize stretches to Size; nearest filtering keeps it crisp
			_hero.Position = CentreIn(_heroRect, _hero.Size);
			_target = new Rect2(_hero.Position, _hero.Size);
		}
		_trace.Position = Vector2.Zero; _trace.Size = new Vector2(320, 180);
		_trace.ClearPlayer();
		var ghost = new List<Vector2>();
		foreach (var g in topping.Ghost) ghost.Add(ToScreen(g));
		_overlay.SetGhost(ghost);
		_overlay.SetTarget(_target);
		var spots = new List<Vector2>();
		foreach (var s in topping.Spots) spots.Add(new Vector2((float)s.X, (float)s.Y));
		_overlay.SetSpots(spots, topping.Kind == ToppingKind.Berries ? Palette.Dusk : Palette.Walnut);
		_overlay.SetCoverage(0);
		_meter.Visible = topping.Kind == ToppingKind.Dust;
		ShowDone(true);
		_held.Visible = false;
		Refresh();
		UpdateHud();
	}

	protected override void OnEnter() { Refresh(); UpdateHud(); }
	protected override void OnExit() { _hasPen = false; }

	private int RequiredTool => _topping.Kind switch
	{
		ToppingKind.Drizzle => 0, ToppingKind.Dust => 1, ToppingKind.Berries => 3, _ => 4,
	};

	private bool RightToolHeld => _tool == RequiredTool;

	protected override void OnTick(double dt, bool pressed, bool released)
	{
		_clock += dt;
		if (_topping == null) return;
		if (IsActive && !_finished)
		{
			if (pressed && !TryPickTool()) OnPress();
			if (RightToolHeld) UseTool(dt);
			if (!PointerDown) _hasPen = false;
		}
		Refresh();
	}

	private bool TryPickTool()
	{
		for (int i = 0; i < _tools.Length; i++)
		{
			if (!Part(ToolParts[i]).Grow(1).HasPoint(Pointer)) continue;
			_tool = _tool == i ? -1 : i; // click again to put it back
			_hasPen = false;
			_held.Position = (Pointer - new Vector2(8, 22)).Floor();
			AudioHooks.Instance?.PlaySfx(SfxId.Click);
			UpdateHud();
			return true;
		}
		return false;
	}

	private bool OverPastry => _heroRect.Grow(6).HasPoint(Pointer);

	private Pt Norm(Vector2 p) => new((p.X - _target.Position.X) / _target.Size.X, (p.Y - _target.Position.Y) / _target.Size.Y);

	private void OnPress()
	{
		if (!RightToolHeld || !OverPastry) return;
		if (_topping.Kind is ToppingKind.Streusel or ToppingKind.Berries)
		{
			int before = _topping.SpotsHit;
			var n = Norm(Pointer);
			_topping.Click(n);
			if (_topping.SpotsHit > before) _overlay.MarkHit(_overlay.NearestUnhit(new Vector2((float)n.X, (float)n.Y)));
			AudioHooks.Instance?.PlaySfx(SfxId.Click);
		}
	}

	private void UseTool(double dt)
	{
		if (!OverPastry) { _hasPen = false; return; }
		switch (_topping.Kind)
		{
			case ToppingKind.Dust:
				_topping.DustAdd(dt);
				break;
			case ToppingKind.Drizzle:
				if (!PointerDown) break;
				if (_hasPen)
				{
					var d = Pointer - _lastPen;
					int steps = Math.Max(1, (int)Math.Ceiling(d.Length() / SampleStepPx)); // dense samples so a fast stroke has no gaps
					for (int s = 1; s <= steps; s++) AddPen(_lastPen + d * (s / (float)steps));
				}
				else AddPen(Pointer);
				_lastPen = Pointer; _hasPen = true;
				break;
		}
	}

	private void AddPen(Vector2 p)
	{
		_topping.DrizzleSample(Norm(p));
		_trace.AddPlayerPoint(p);
	}

	private void Refresh()
	{
		if (_topping == null) return;
		for (int i = 0; i < _tools.Length; i++)
		{
			var home = Part(ToolParts[i]).Position;
			_tools[i].Position = (i == _tool ? home + new Vector2(0, -2) : home).Floor(); // the picked tool lifts a little
			_tools[i].Modulate = i == _tool ? Colors.White : (_tool >= 0 ? new Color(Palette.Milk, 0.6f) : Colors.White);
		}
		_toolBar.Visible = _tool >= 0 && !_finished; // Lamplight bar under the selected tool
		if (_tool >= 0)
		{
			var tr = Part(ToolParts[_tool]);
			_toolBar.Position = new Vector2(Mathf.Floor(tr.Position.X + (tr.Size.X - _toolBar.Size.X) / 2), tr.End.Y + 1);
		}
		bool holding = _tool >= 0 && !_finished;
		_held.Visible = holding;
		if (holding)
		{
			SetTexture(_held, ToolKeys[_tool]);
			if (IsActive) _held.Position = (Pointer - new Vector2(8, 22)).Floor();
		}
		if (_topping.Coverage != _shownCoverage)
		{
			_shownCoverage = _topping.Coverage;
			_overlay.SetCoverage(_shownCoverage);
			if (_topping.Kind == ToppingKind.Dust)
				_meter.Set(0, 1, _shownCoverage, _topping.DustBand.Min, _topping.DustBand.Max);
		}
		_overlay.SetHint(_finished || _tool == RequiredTool ? null : Part(ToolParts[RequiredTool]));
		_overlay.Animate(_clock);
	}

	private void UpdateHud()
	{
		if (_topping == null) return;
		if (_finished) { SetHud(2, "Plated! Off to the counter", "Order tab"); return; }
		string tool = _topping.Kind switch
		{
			ToppingKind.Drizzle => "icing", ToppingKind.Dust => "sifter", ToppingKind.Berries => "berries", _ => "streusel",
		};
		if (!RightToolHeld) { SetHud(2, $"Pick up the {tool} from the shelf", "Click"); return; }
		switch (_topping.Kind)
		{
			case ToppingKind.Drizzle: SetHud(2, "Hold and trace the dotted line", "Hold"); break;
			case ToppingKind.Dust: SetHud(2, "Hover over the pastry until dusted, then Done", "Hover"); break;
			default: SetHud(2, "Click the markers to place them, then Done", "Click"); break;
		}
	}

	public override void Done()
	{
		if (_topping == null || _finished || !IsActive) return;
		var r = _topping.Finish();
		_finished = true; _tool = -1; _hasPen = false;
		_hero.Visible = false;
		_plated.Add(_pastry);
		while (_plated.Count > _plates.Length) _plated.RemoveAt(0);
		for (int i = 0; i < _plates.Length; i++)
		{
			_plates[i].Visible = i < _plated.Count;
			if (i < _plated.Count)
			{
				SetTexture(_plates[i], PlateKey(i));
				_plates[i].Position = SitIn(Part("plate_" + i), _plates[i].Size);
			}
		}
		_overlay.SetGhost(null); _trace.ClearPlayer();
		_overlay.SetSpots(null, Palette.Honey); _overlay.SetCoverage(0);
		_meter.Visible = false;
		ShowDone(false);
		Refresh();
		UpdateHud();
		AudioHooks.Instance?.PlaySfx(SfxId.Confirm);
		RaiseFinished(r);
	}
}
