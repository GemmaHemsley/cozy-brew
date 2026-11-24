using Godot;

/// <summary>Close stub: end-of-day placeholder with a Next day button (advances the day, back to Prep).</summary>
public partial class CloseScreen : Control
{
	public override void _Ready()
	{
		GameState.Instance.SetClockRunning(false);
		ScreenKit.InitRoot(this, Palette.DarkRoast);
		var stack = ScreenKit.CenteredPanel(this);
		ScreenKit.AddLabel(stack, "Close", CafeTheme.HeadingLabel, "Heading");
		ScreenKit.AddLabel(stack, "Count the coins, buy recipes, then sleep.", CafeTheme.SecondaryLabel, "Description");
		ScreenKit.AddButton(stack, "Next day", () =>
		{
			GameState.Instance.AdvanceDay();
			ScreenKit.GoTo(Screen.Prep);
		}).GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event) => ScreenKit.HandleConfirm(this, @event);
}
