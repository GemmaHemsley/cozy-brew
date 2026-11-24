using Godot;

/// <summary>
/// Heads-up display: coins top-left, "Day N · time" top-right. A CanvasLayer draws in its own layer above the
/// scene, unaffected by any Camera, which is what you want for UI. Built in code; Hud.tscn is just the root + script.
/// </summary>
public partial class Hud : CanvasLayer
{
	internal const int Margin = 2;
	private HBoxContainer _bar;
	private Label _coins;
	private Label _clock;
	private Timer _clockTimer;

	public string CoinText => _coins?.Text ?? "";
	public string ClockText => _clock?.Text ?? "";

	public override void _Ready()
	{
		// One full-width row pinned to the top edge (anchors: the row stretches across the screen, with 2 px margins):
		// coins on the left, an expanding spacer, the clock on the right. Containers do the measuring, so 12 px text can't overlap.
		_bar = new HBoxContainer { Name = "Bar", MouseFilter = Control.MouseFilterEnum.Ignore };
		_bar.SetAnchorsPreset(Control.LayoutPreset.TopWide);
		_bar.OffsetLeft = Margin;
		_bar.OffsetRight = -Margin;
		_bar.OffsetTop = Margin;
		AddChild(_bar);
		MakePanel("CoinPanel", ArtKeys.IconCoin, out _coins);
		_bar.AddChild(new Control { Name = "Spacer", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
		MakePanel("ClockPanel", ArtKeys.IconClock, out _clock);

		Refresh();

		// A Timer node fires its Timeout signal on an interval, so no per-frame counting is needed.
		_clockTimer = new Timer { WaitTime = 1.0, OneShot = false, Autostart = true };
		_clockTimer.Timeout += RefreshClock;
		AddChild(_clockTimer);

		// Signals: events a node emits; += subscribes (C# event syntax), -= must be done in _ExitTree.
		var gs = GameState.Instance;
		if (gs == null) return;
		gs.CoinsChanged += OnCoinsChanged;
		gs.DayChanged += OnDayChanged;
		gs.GameReset += Refresh;
	}

	public override void _ExitTree()
	{
		var gs = GameState.Instance;
		if (gs == null) return;
		gs.CoinsChanged -= OnCoinsChanged;
		gs.DayChanged -= OnDayChanged;
		gs.GameReset -= Refresh;
	}

	public void Refresh()
	{
		if (GameState.Instance == null) return;
		_coins.Text = GameState.Instance.Coins.ToString();
		RefreshClock();
	}

	private void OnCoinsChanged(int coins) => _coins.Text = coins.ToString();
	private void OnDayChanged(int day) => RefreshClock();

	private void RefreshClock()
	{
		if (GameState.Instance == null) return;
		_clock.Text = $"Day {GameState.Instance.Day} · {GameState.Instance.GetClockText()}";
	}

	private PanelContainer MakePanel(string name, string iconKey, out Label label)
	{
		var panel = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
		_bar.AddChild(panel);
		ScreenKit.TightenPanel(panel, 6, 2); // needs the theme, so this panel must be in the tree first (it is, just above)
		var row = new HBoxContainer { Name = "Row" };
		row.AddThemeConstantOverride("separation", 3);
		panel.AddChild(row);
		row.AddChild(new TextureRect
		{
			Name = "Icon",
			Texture = ArtCatalog.Get(iconKey),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			CustomMinimumSize = new Vector2(10, 10),
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
		});
		label = new Label { Name = "Value" };
		row.AddChild(label);
		return panel;
	}
}
