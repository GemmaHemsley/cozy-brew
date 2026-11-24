using Godot;

/// <summary>Title: "Little Bean Café" and a New day button. Continue/Settings are not in the MVP.</summary>
public partial class TitleScreen : Control
{
	private bool _starting;

	public override void _Ready()
	{
		ScreenKit.InitRoot(this, Palette.DarkRoast);
		var stack = ScreenKit.CenteredPanel(this);
		ScreenKit.AddLabel(stack, "Little Bean", CafeTheme.TitleLabel, "Title");
		ScreenKit.AddLabel(stack, "Café", CafeTheme.HeadingLabel, "Subtitle");
		ScreenKit.AddLabel(stack, "A cozy café sim", CafeTheme.SecondaryLabel, "Tagline");
		var newDay = ScreenKit.AddButton(stack, "New day", () =>
		{
			if (_starting) return; // double activation must reset the game only once
			_starting = true;
			GameState.Instance.NewGame();
			ScreenKit.GoTo(Screen.Prep);
		});
		newDay.GrabFocus(); // focus the first button so arrow keys / Z work without a mouse
	}

	public override void _UnhandledInput(InputEvent @event) => ScreenKit.HandleConfirm(this, @event);
}
