using System.Linq;
using Godot;

/// <summary>Close screen: the day's results from GameState.LastSummary, what unlocks tomorrow, and "Next day".</summary>
public partial class CloseScreen : Control
{
	public string NewTomorrowText { get; private set; } = "";
	public string TotalText { get; private set; } = "";
	private bool _leaving;

	public override void _Ready()
	{
		var gs = GameState.Instance;
		gs.SetClockRunning(false);
		var summary = gs.LastSummary ?? new DaySummary();

		ScreenKit.InitRoot(this, Palette.DarkRoast);
		var stack = ScreenKit.CenteredPanel(this, 3);
		ScreenKit.TightenPanel(GetNode<PanelContainer>("Center/Panel"), 6, 3);
		ScreenKit.AddLabel(stack, $"Day {gs.Day} complete", CafeTheme.HeadingLabel, "Heading");

		// GridContainer lays children out in columns: label on the left, value on the right.
		var grid = new GridContainer { Columns = 2, Name = "Results" };
		grid.AddThemeConstantOverride("h_separation", 12);
		grid.AddThemeConstantOverride("v_separation", 0);
		stack.AddChild(grid);
		Line(grid, "Customers served", summary.Served.ToString());
		Line(grid, "Walked out", summary.WalkedOut.ToString());
		Line(grid, "Sales", $"{summary.SalesCoins} coins");
		Line(grid, "Tips", $"{summary.TipCoins} coins");
		Line(grid, "Total today", $"{summary.TotalCoins} coins");
		TotalText = $"{summary.TotalCoins} coins";
		Line(grid, "Coins now", gs.Coins.ToString());

		if (summary.NewUnlocksTomorrow.Count > 0)
		{
			NewTomorrowText = "New tomorrow: " + string.Join(", ", summary.NewUnlocksTomorrow.Select(id => Menu.Get(id).Name));
			ScreenKit.AddLabel(stack, NewTomorrowText, CafeTheme.HeadingLabel, "NewTomorrow");
		}

		ScreenKit.AddButton(stack, "Next day", NextDay).GrabFocus();
	}

	/// <summary>Advances the day (this resets LastSummary, already shown) and returns to Prep.</summary>
	public void NextDay()
	{
		if (_leaving || SceneRouter.Instance?.IsTransitioning == true) return; // double activation must advance only once
		_leaving = true;
		GameState.Instance.AdvanceDay();
		ScreenKit.GoTo(Screen.Prep);
	}

	private static void Line(Control grid, string label, string value)
	{
		grid.AddChild(new Label { Text = label, ThemeTypeVariation = CafeTheme.SecondaryLabel });
		grid.AddChild(new Label { Text = value, HorizontalAlignment = HorizontalAlignment.Right });
	}

	public override void _UnhandledInput(InputEvent @event) => ScreenKit.HandleConfirm(this, @event);
}
