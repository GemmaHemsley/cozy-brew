using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Prep screen: grind beans (one TimingBar, skippable), fill the pastry case with +/- buttons, pick today's special,
/// then "Open shop". Everything is written straight into <c>GameState.Plan</c>, so there is nothing to "save".
/// Rules: GAME_RULES.md "Prep". Built in code like the other screens.
/// </summary>
public partial class PrepScreen : Control
{
	public const double GrindBarQuality = 0.75;  // quality fed to ConfigFor for the grind bar itself (Shot speed 0.7)
	public const double ResultSeconds = 0.9;     // how long the grind result stays on screen
	internal const int LabelWidth = 72;           // width of the row captions ("Grind beans", "Pastry case", "Special")
	internal const int HintHeight = 37, HintMargin = 2; // bottom hint strip: two 12 px text lines (35 px) + 1 px margins

	private GameState _gs;
	private DayPlan _plan;
	private List<MenuItem> _specials;
	private readonly Dictionary<ItemId, (Button Minus, Button Plus, Label Count)> _pastryRows = new();
	private readonly List<Button> _mainButtons = new();
	private Label _caseLeft;
	private Label _grindStatus;
	private Button _grindButton;
	private Button _openButton;
	private Label _specialName;
	private TextureRect _specialIcon;
	private Control _overlay;
	private TimingBar _grindBar;
	private bool _grindDone;
	private int _overlayToken;
	private HintBar _hint;
	public HintBar Hint => _hint;

	// ---- Prep baking (WP-O): batches of 4 are mixed and baked in the station shell (oven at 4x) and fill the pastry case ----
	private List<MenuItem> _bakeable;
	private int _bakeIndex;
	private TextureRect _bakeIcon;
	private Label _bakeName, _bakeStatus;
	private Button _bakeButton, _relaxedButton;
	private StationSession _session;
	private StationSession _sessionToFree;
	private Random _bakeRng = new();

	/// <summary>True while the Prep batch shell is open (the rest of the screen is hidden).</summary>
	public bool BakingOpen => _session != null;
	public StationSession ActiveSession => _session;
	public string BakeStatusText => _bakeStatus?.Text ?? "";
	public string BakePastryName => _bakeName?.Text ?? "";
	public bool RelaxedButtonOn => _gs.RelaxedMode;

	/// <summary>True while the grind overlay is up (the rest of the screen is locked).</summary>
	public bool GrindOpen => _overlay != null && _overlay.Visible;
	public DayPlan Plan => _plan;
	public string GrindText => _grindStatus?.Text ?? "";
	public string SpecialText => _specialName?.Text ?? "";
	public string CaseLeftText => _caseLeft?.Text ?? "";
	public TimingBar GrindBar => _grindBar;

	/// <summary>Minimum size of the whole centred panel; the panel is centred, so it fits the 320x180 screen if this does.</summary>
	public Vector2 PanelMinimumSize => GetNode<Control>("Center/Panel").GetCombinedMinimumSize();

	public override void _Ready()
	{
		_gs = GameState.Instance;
		_plan = _gs.Plan;
		_specials = _gs.UnlockedItems.ToList();

		ScreenKit.InitRoot(this, Palette.Latte);
		var stack = ScreenKit.CenteredPanel(this, 1);
		ScreenKit.TightenPanel(GetNode<PanelContainer>("Center/Panel"), 6, 4);
		ScreenKit.AddLabel(stack, $"Day {_gs.Day} prep", CafeTheme.HeadingLabel, "Heading");

		// Grind
		var grindRow = Row(stack);
		grindRow.AddChild(new Label { Text = "Grind beans", CustomMinimumSize = new Vector2(LabelWidth, 0) });
		_grindButton = Track(ScreenKit.AddButton(grindRow, "Grind", StartGrind, 48));
		_grindStatus = new Label { Text = $"Default {Percent(_plan.GrindQuality)}", ThemeTypeVariation = CafeTheme.SecondaryLabel };
		grindRow.AddChild(_grindStatus);
		// Relaxed mode (wider bands, ovens pause off the Oven tab): a setting that stays across new games.
		_relaxedButton = Track(ScreenKit.AddButton(grindRow, RelaxedText(), ToggleRelaxed, 72));

		// Pastry case: a two-column grid so day 5's four pastries still fit under the 12 px text.
		var caseHead = Row(stack);
		caseHead.AddChild(new Label { Text = "Pastry case", CustomMinimumSize = new Vector2(LabelWidth, 0) });
		_caseLeft = new Label { ThemeTypeVariation = CafeTheme.SecondaryLabel };
		caseHead.AddChild(_caseLeft);
		var grid = new GridContainer { Columns = 2, Name = "Pastries" };
		grid.AddThemeConstantOverride("h_separation", 6);
		grid.AddThemeConstantOverride("v_separation", 2);
		stack.AddChild(grid);
		foreach (var pastry in _gs.UnlockedItems.Where(i => i.Kind == ItemKind.Pastry))
			AddPastryRow(grid, pastry);

		// Bake a batch of 4 in the station shell: Mix, then Bake in the Oven tab (the prep oven runs 4x). Optional: the +/- buttons still work.
		_bakeable = _gs.UnlockedItems.Where(i => i.Kind == ItemKind.Pastry).ToList();
		var bakeRow = Row(stack);
		bakeRow.AddChild(new Label { Text = "Bake batch", CustomMinimumSize = new Vector2(LabelWidth, 0) });
		Track(ScreenKit.AddButton(bakeRow, "<", () => CycleBake(-1), 18));
		_bakeIcon = new TextureRect { CustomMinimumSize = new Vector2(16, 16), StretchMode = TextureRect.StretchModeEnum.KeepCentered };
		bakeRow.AddChild(_bakeIcon);
		_bakeName = new Label { CustomMinimumSize = new Vector2(52, 0) };
		bakeRow.AddChild(_bakeName);
		Track(ScreenKit.AddButton(bakeRow, ">", () => CycleBake(1), 18));
		_bakeButton = Track(ScreenKit.AddButton(bakeRow, "Bake x4", StartBatch, 52));
		_bakeStatus = new Label { ThemeTypeVariation = CafeTheme.SecondaryLabel };
		bakeRow.AddChild(_bakeStatus);

		// Special
		var specialRow = Row(stack);
		specialRow.AddChild(new Label { Text = "Special", CustomMinimumSize = new Vector2(LabelWidth, 0) });
		Track(ScreenKit.AddButton(specialRow, "<", () => CycleSpecial(-1), 18));
		_specialIcon = new TextureRect { CustomMinimumSize = new Vector2(16, 16), StretchMode = TextureRect.StretchModeEnum.KeepCentered };
		specialRow.AddChild(_specialIcon);
		_specialName = new Label { CustomMinimumSize = new Vector2(70, 0) };
		specialRow.AddChild(_specialName);
		Track(ScreenKit.AddButton(specialRow, ">", () => CycleSpecial(1), 18));

		// "Open shop" shares the Special row: with the Bake row added, a row of its own would not fit 320x180 on day 1 (hint strip below).
		_openButton = Track(ScreenKit.AddButton(specialRow, "Open shop", OpenShop, 76));

		// Day-1 hint strip along the bottom edge; the centred panel gets the space above it.
		var hintText = Hints.PrepText(_gs.Day);
		if (hintText != null)
		{
			GetNode<Control>("Center").OffsetBottom = -HintHeight;
			_hint = new HintBar { Name = "Hint", Position = new Vector2(HintMargin, 180 - HintHeight), CustomMinimumSize = new Vector2(320 - 2 * HintMargin, 0) };
			AddChild(_hint);
			_hint.SetText(hintText);
		}

		BuildOverlay();
		RefreshCase();
		RefreshSpecial();
		RefreshBake();
		_openButton.GrabFocus(); // keyboard players can open at once; arrows move to the other controls
	}

	// _Process runs every frame. The shared day oven is ticked here in Prep (at 4x) so a batch bakes while you look at the Prep screen too.
	public override void _Process(double delta) => Tick(delta);

	/// <summary>Advances the prep oven and the batch shell. Public so the synchronous smoke suite can drive time.</summary>
	public void Tick(double delta)
	{
		FreeClosedSession();
		StationSession.TickDayOven(_gs, _session, delta, true);
		_session?.Tick(delta);
		// Event-driven refresh: only when the oven's busy state flips (everything else calls RefreshBake itself).
		if (_bakeStatus != null && _session == null && OvenPolicy.IsBusy(_gs.DayOven) != _ovenBusy) RefreshBake();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (BakingOpen) return; // the shell owns the keyboard and mouse while it is open
		if (GrindOpen)
		{
			if (@event.IsActionPressed("cancel") && !@event.IsEcho())
			{
				SkipGrind();
				GetViewport().SetInputAsHandled();
			}
			return; // 'confirm' is handled by the TimingBar itself
		}
		if (TryDismissHint(@event))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		ScreenKit.HandleConfirm(this, @event);
	}

	/// <summary>X / Esc hides the first-day hint, but only while it is actually showing (a dismissed hint must not eat the key).</summary>
	public bool TryDismissHint(InputEvent @event)
	{
		if (_hint is not { Showing: true } || !@event.IsActionPressed("cancel") || @event.IsEcho()) return false;
		_hint.Dismiss();
		return true;
	}

	public override void _ExitTree()
	{
		_overlayToken++; // a pending result timer becomes a no-op
		CloseBatch(false);
		FreeClosedSession();
	}

	// ---------------------------------------------------------------- layout helpers

	private static HBoxContainer Row(Control parent)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 3);
		parent.AddChild(row);
		return row;
	}

	private Button Track(Button b)
	{
		_mainButtons.Add(b);
		return b;
	}

	private static string Percent(double q) => $"{(int)Math.Round(q * 100)}%";

	// ---------------------------------------------------------------- grind

	private void BuildOverlay()
	{
		// Full-screen dimmer that swallows mouse clicks (MouseFilter.Stop) while the grind bar is up.
		_overlay = new Control { Name = "GrindOverlay", Visible = false, MouseFilter = MouseFilterEnum.Stop };
		_overlay.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_overlay);
		var dim = new ColorRect { Color = new Color(Palette.Espresso, 0.6f), MouseFilter = MouseFilterEnum.Ignore };
		dim.SetAnchorsPreset(LayoutPreset.FullRect);
		_overlay.AddChild(dim);
		var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
		center.SetAnchorsPreset(LayoutPreset.FullRect);
		_overlay.AddChild(center);
		var panel = new PanelContainer();
		center.AddChild(panel);
		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 3);
		panel.AddChild(box);
		_grindBar = new TimingBar { CustomMinimumSize = new Vector2(TimingBar.BarWidth, 0) };
		box.AddChild(_grindBar);
		_grindBar.Stopped += FinishGrind;
		box.AddChild(new Label { Text = BrewRecipes.KeysText, ThemeTypeVariation = CafeTheme.SecondaryLabel, HorizontalAlignment = HorizontalAlignment.Center });
		// Mouse-only skip button: no keyboard focus, because Enter on a focused button would fire it as well as
		// stopping the bar. Keyboard players press X (cancel) to skip.
		var skip = ScreenKit.AddButton(box, "Skip (X)", SkipGrind, 56);
		skip.FocusMode = FocusModeEnum.None;
		skip.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
	}

	/// <summary>Opens the grind overlay and starts the timing bar (same speed as the Shot step).</summary>
	public void StartGrind()
	{
		if (_grindDone || GrindOpen) return;
		SetMainLocked(true);
		_overlay.Visible = true;
		_grindBar.Begin("Grind: stop in the green", TimingBarMath.ConfigFor(BrewStep.Shot, GrindBarQuality, _gs.Day), new Random());
	}

	/// <summary>Bar stopped: GrindQuality = 0.5 + 0.5 * accuracy. The overlay lingers briefly to show the bar's feedback.</summary>
	public void FinishGrind(double accuracy)
	{
		if (!GrindOpen || _grindDone) return;
		_grindDone = true;
		_plan.GrindQuality = 0.5 + 0.5 * accuracy;
		_grindStatus.Text = $"Ground! {Percent(_plan.GrindQuality)}";
		int token = ++_overlayToken;
		GetTree().CreateTimer(ResultSeconds).Timeout += () =>
		{
			if (token == _overlayToken && IsInstanceValid(this) && IsInsideTree()) CloseOverlay();
		};
	}

	/// <summary>Skip: keep the default quality (0.75).</summary>
	public void SkipGrind()
	{
		if (!GrindOpen || _grindDone) return;
		_grindDone = true;
		_grindBar.Cancel();
		_plan.GrindQuality = DayPlan.DefaultGrindQuality;
		_grindStatus.Text = $"Skipped {Percent(_plan.GrindQuality)}";
		_overlayToken++;
		CloseOverlay();
	}

	/// <summary>Closes the grind overlay immediately (also used by tests instead of waiting for the result timer).</summary>
	public void CloseOverlay()
	{
		_overlay.Visible = false;
		SetMainLocked(false);
		_grindButton.Disabled = true; // one grind per day
		_openButton.GrabFocus();
	}

	private void SetMainLocked(bool locked)
	{
		foreach (var b in _mainButtons) b.FocusMode = locked ? FocusModeEnum.None : FocusModeEnum.All;
		if (locked) GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
	}

	// ---------------------------------------------------------------- pastry case

	private void AddPastryRow(Control parent, MenuItem pastry)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 3);
		parent.AddChild(row);
		row.AddChild(new TextureRect
		{
			Texture = ArtCatalog.Get(pastry.ArtKey),
			CustomMinimumSize = new Vector2(16, 16),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
		});
		row.AddChild(new Label { Text = pastry.Name, CustomMinimumSize = new Vector2(64, 0) });
		var minus = Track(ScreenKit.AddButton(row, "-", () => AdjustPastry(pastry.Id, -1), 18));
		var count = new Label { CustomMinimumSize = new Vector2(12, 0), HorizontalAlignment = HorizontalAlignment.Center };
		row.AddChild(count);
		var plus = Track(ScreenKit.AddButton(row, "+", () => AdjustPastry(pastry.Id, 1), 18));
		_pastryRows[pastry.Id] = (minus, plus, count);
	}

	/// <summary>+/- on a pastry: ignored (returns false) if it would go below 0 or above the 12-pastry capacity.</summary>
	public bool AdjustPastry(ItemId pastry, int delta)
	{
		bool ok = _plan.TrySetStock(pastry, _plan.GetStock(pastry) + delta);
		StockPlanner.Sync(_plan, _gs.PastryQuality); // +/- stock is plain (quality 75); baked quality stays on the units that remain
		RefreshCase();
		RefreshBake(); // the Bake button depends on free room in the case
		// A disabled button cannot be used from the keyboard: hand focus to its partner so arrows/Z keep working.
		if (_pastryRows.TryGetValue(pastry, out var r))
		{
			var focused = GetViewport().GuiGetFocusOwner();
			if (focused == r.Plus && r.Plus.Disabled && !r.Minus.Disabled) r.Minus.GrabFocus();
			else if (focused == r.Minus && r.Minus.Disabled && !r.Plus.Disabled) r.Plus.GrabFocus();
		}
		return ok;
	}

	private void RefreshCase()
	{
		int left = DayPlan.PastryCapacity - _plan.TotalStock;
		_caseLeft.Text = $"{_plan.TotalStock}/{DayPlan.PastryCapacity} ({left} left)";
		foreach (var (id, row) in _pastryRows)
		{
			int stock = _plan.GetStock(id);
			row.Count.Text = stock.ToString();
			row.Minus.Disabled = stock <= 0;
			row.Plus.Disabled = left <= 0;
		}
	}

	// ---------------------------------------------------------------- relaxed + baking

	private string RelaxedText() => _gs.RelaxedMode ? "Relaxed: on" : "Relaxed: off";

	public void ToggleRelaxed()
	{
		_gs.SetRelaxed(!_gs.RelaxedMode);
		_relaxedButton.Text = RelaxedText();
		RefreshBake();
	}

	private ItemId BakePastry => _bakeable.Count == 0 ? ItemId.Croissant : _bakeable[_bakeIndex].Id;

	public void CycleBake(int direction)
	{
		if (_bakeable.Count == 0) return;
		_lastBakeNote = null;
		_bakeIndex = ((_bakeIndex + direction) % _bakeable.Count + _bakeable.Count) % _bakeable.Count;
		RefreshBake();
	}

	/// <summary>Shows the chosen pastry, its case quality, and enables Bake only when the case can take (or upgrade) it.</summary>
	private void RefreshBake()
	{
		if (_bakeable.Count == 0) return;
		var item = Menu.Get(BakePastry);
		_bakeName.Text = item.Name;
		_bakeIcon.Texture = ArtCatalog.Get(item.ArtKey);
		bool oven = _ovenBusy = OvenPolicy.IsBusy(_gs.DayOven);
		_bakeButton.Disabled = BakingOpen || !StockPlanner.CanStock(_plan, item.Id);
		if (_lastBakeNote != null) _bakeStatus.Text = _lastBakeNote;
		else _bakeStatus.Text = oven ? "Oven busy" : $"Q{(int)Math.Round(_gs.PastryQuality.QualityOf(item.Id))}";
	}

	private string _lastBakeNote;
	private bool _ovenBusy;

	/// <summary>Opens the batch shell for the chosen pastry: Mix, Oven (and Order tab). No-op while another is open.</summary>
	public void StartBatch()
	{
		if (BakingOpen || GrindOpen || _bakeable.Count == 0 || !StockPlanner.CanStock(_plan, BakePastry)) return;
		FreeClosedSession();
		_gs.DayOven.SpeedMultiplier = Oven.PrepOvenSpeed;
		_session = StationSession.ForBatch(_gs, BakePastry, _bakeRng);
		_session.OrderFinished += _ => CloseBatch(true);
		_session.Cancelled += () => CloseBatch(true);
		_session.BatchStocked += OnBatchStocked;
		GetNode<Control>("Center").Visible = false; // hidden controls get no clicks: nothing under the shell can be pressed
		if (_hint != null) _hint.Visible = false;
		AddChild(_session);
	}

	private void OnBatchStocked(ItemId pastry, double quality, BatchStocking stocking)
	{
		_lastBakeNote = stocking.Added + stocking.Replaced == 0 ? "Case full" : $"+{stocking.Added + stocking.Replaced} Q{(int)Math.Round(quality)}";
		_bakeStatus.Text = _lastBakeNote;
		RefreshCase();
		RefreshBake();
	}

	/// <summary>Hides the shell now and frees it on the next Tick; brings the Prep panel back.</summary>
	private void CloseBatch(bool restore)
	{
		if (_session == null) return;
		FreeClosedSession();
		_session.Close();
		_sessionToFree = _session;
		_session = null;
		if (!restore || !IsInsideTree()) return;
		GetNode<Control>("Center").Visible = true;
		if (_hint != null) _hint.Visible = true;
		RefreshCase();
		RefreshBake();
		_openButton.GrabFocus();
	}

	private void FreeClosedSession()
	{
		if (_sessionToFree == null) return;
		if (IsInstanceValid(_sessionToFree))
		{
			_sessionToFree.GetParent()?.RemoveChild(_sessionToFree);
			_sessionToFree.Free();
		}
		_sessionToFree = null;
	}

	// ---------------------------------------------------------------- special

	public void CycleSpecial(int direction)
	{
		int i = Math.Max(0, _specials.FindIndex(m => m.Id == _plan.Special));
		_plan.Special = _specials[((i + direction) % _specials.Count + _specials.Count) % _specials.Count].Id;
		RefreshSpecial();
	}

	private void RefreshSpecial()
	{
		var item = Menu.Get(_plan.Special);
		_specialName.Text = item.Name;
		_specialIcon.Texture = ArtCatalog.Get(item.ArtKey);
	}

	// ---------------------------------------------------------------- open

	/// <summary>The plan is already live in GameState.Plan; this just moves on to the Open screen.</summary>
	public void OpenShop()
	{
		if (GrindOpen || BakingOpen) return;
		ScreenKit.GoTo(Screen.Open);
	}
}
