using Godot;

/// <summary>Open-shop stub (scene Open.tscn): starts the day clock, shows the HUD, button to close the shop.</summary>
public partial class CafeScreen : Control
{
	public override void _Ready()
	{
		GameState.Instance.StartDay();

		ScreenKit.InitRoot(this, Palette.Cream);

		// PackedScene: a loaded .tscn; Instantiate() makes a fresh copy of its node tree.
		var hud = GD.Load<PackedScene>("res://scenes/ui/Hud.tscn").Instantiate();
		AddChild(hud);

		var stack = ScreenKit.CenteredPanel(this);
		ScreenKit.AddLabel(stack, "Open", CafeTheme.HeadingLabel, "Heading");
		ScreenKit.AddLabel(stack, "The café is open. Customers will arrive here.", CafeTheme.SecondaryLabel, "Description");
		ScreenKit.AddButton(stack, "Close shop", () => ScreenKit.GoTo(Screen.Close)).GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event) => ScreenKit.HandleConfirm(this, @event);
}
