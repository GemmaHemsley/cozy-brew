using Godot;

/// <summary>Prep stub: heading, one line, and a button to open the shop. WP-F replaces the body.</summary>
public partial class PrepScreen : Control
{
	public override void _Ready()
	{
		ScreenKit.InitRoot(this, Palette.Latte);
		var stack = ScreenKit.CenteredPanel(this);
		ScreenKit.AddLabel(stack, "Prep", CafeTheme.HeadingLabel, "Heading");
		ScreenKit.AddLabel(stack, "Grind beans, fill the case, pick a special.", CafeTheme.SecondaryLabel, "Description");
		ScreenKit.AddButton(stack, "Open shop", () => ScreenKit.GoTo(Screen.Open)).GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event) => ScreenKit.HandleConfirm(this, @event);
}
