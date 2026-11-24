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
		var stack = ScreenKit.CenteredPanel(this, 3);
		ScreenKit.AddLabel(stack, $"Day {_gs.Day} prep", CafeTheme.HeadingLabel, "Heading");

		// Grind
		var grindRow = Row(stack);
		grindRow.AddChild(new Label { Text = "Grind beans", CustomMinimumSize = new Vector2(68, 0) });
		_grindButton = Track(ScreenKit.AddButton(grindRow, "Grind", StartGrind, 40));
		_grindStatus = new Label { Text = $"Default {Percent(_plan.GrindQuality)}", ThemeTypeVariation = CafeTheme.SecondaryLabel };
		grindRow.AddChild(_grindStatus);

		// Pastry case
		var caseHead = Row(stack);
		caseHead.AddChild(new Label { Text = "Pastry case", CustomMinimumSize = new Vector2(68, 0) });
		_caseLeft = new Label { ThemeTypeVariation = CafeTheme.SecondaryLabel };
		caseHead.AddChild(_caseLeft);
		foreach (var pastry in _gs.UnlockedItems.Where(i => i.Kind == ItemKind.Pastry))
			AddPastryRow(stack, pastry);

		// Special
		var specialRow = Row(stack);
		specialRow.AddChild(new Label { Text = "Special", CustomMinimumSize = new Vector2(68, 0) });
		Track(ScreenKit.AddButton(specialRow, "<", () => CycleSpecial(-1), 14));
		_specialIcon = new TextureRect { CustomMinimumSize = new Vector2(16, 16), StretchMode = TextureRect.StretchModeEnum.KeepCentered };
		specialRow.AddChild(_specialIcon);
		_specialName = new Label { CustomMinimumSize = new Vector2(52, 0) };
		specialRow.AddChild(_specialName);
		Track(ScreenKit.AddButton(specialRow, ">", () => CycleSpecial(1), 14));

		_openButton = Track(ScreenKit.AddButton(stack, "Open shop", OpenShop, 88));

		BuildOverlay();
		RefreshCase();
		RefreshSpecial();
		_openButton.GrabFocus(); // keyboard players can open at once; arrows move to the other controls
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (GrindOpen)
		{
			if (@event.IsActionPressed("cancel") && !@event.IsEcho())
			{
				SkipGrind();
				GetViewport().SetInputAsHandled();
			}
			return; // 'confirm' is handled by the TimingBar itself
		}
		ScreenKit.HandleConfirm(this, @event);
	}

	public override void _ExitTree() => _overlayToken++; // a pending result timer becomes a no-op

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
		_grindBar.Begin("Grind the beans", TimingBarMath.ConfigFor(BrewStep.Shot, GrindBarQuality), new Random());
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
		var row = Row(parent);
		row.AddChild(new TextureRect
		{
			Texture = ArtCatalog.Get(pastry.ArtKey),
			CustomMinimumSize = new Vector2(16, 16),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
		});
		row.AddChild(new Label { Text = pastry.Name, CustomMinimumSize = new Vector2(48, 0) });
		var minus = Track(ScreenKit.AddButton(row, "-", () => AdjustPastry(pastry.Id, -1), 14));
		var count = new Label { CustomMinimumSize = new Vector2(14, 0), HorizontalAlignment = HorizontalAlignment.Center };
		row.AddChild(count);
		var plus = Track(ScreenKit.AddButton(row, "+", () => AdjustPastry(pastry.Id, 1), 14));
		_pastryRows[pastry.Id] = (minus, plus, count);
	}

	/// <summary>+/- on a pastry: ignored (returns false) if it would go below 0 or above the 12-pastry capacity.</summary>
	public bool AdjustPastry(ItemId pastry, int delta)
	{
		bool ok = _plan.TrySetStock(pastry, _plan.GetStock(pastry) + delta);
		RefreshCase();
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
		if (GrindOpen) return;
		ScreenKit.GoTo(Screen.Open);
	}
}
