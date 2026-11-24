using Godot;

/// <summary>WP-F: double activation, focus while overlays are open, and no leaked GameState subscriptions.</summary>
public class RobustnessSmoke : ISmokeSuite
{
	public string Name => "Robustness (WP-F)";

	public void Run(SmokeCheck t)
	{
		var gs = GameState.Instance;
		var router = SceneRouter.Instance;

		// Close: double "Next day" advances the day exactly once.
		gs.NewGame();
		gs.LastSummary = new DaySummary();
		var close = GD.Load<PackedScene>("res://scenes/Close.tscn").Instantiate<CloseScreen>();
		t.Root.AddChild(close);
		int before = gs.Day;
		close.NextDay();
		router.ResetTransition(); // simulate the fade being over so only the screen's own guard can stop the 2nd call
		close.NextDay();
		router.ResetTransition();
		t.That(gs.Day == before + 1, $"Close: NextDay twice advances one day (day {before} -> {gs.Day})");
		close.Free();

		// Prep: a double Open shop is a single transition; the grind overlay is only opened once.
		gs.NewGame();
		var prep = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep);
		prep.StartGrind();
		prep.StartGrind();
		t.That(prep.GrindOpen, "Prep: double Grind opens one overlay");
		t.That(t.Root.GetViewport().GuiGetFocusOwner() == null, "Prep: no control holds focus while the grind overlay is open (keys go to the bar: Z/Enter stop, X skips)");
		prep.OpenShop();
		t.That(!router.IsTransitioning, "Prep: Open shop is ignored while the grind overlay is open");
		prep.SkipGrind();
		prep.SkipGrind();
		t.That(t.Root.GetViewport().GuiGetFocusOwner() is Button { Text: "Open shop" }, "Prep: closing the overlay returns focus to Open shop");
		prep.OpenShop();
		prep.OpenShop();
		t.That(router.IsTransitioning, "Prep: Open shop starts a transition (second call ignored by the router)");
		router.ResetTransition();
		prep.Free();

		// Title: double New day resets once (coins set after the first press survive the second).
		gs.NewGame();
		var title = GD.Load<PackedScene>("res://scenes/Title.tscn").Instantiate<TitleScreen>();
		t.Root.AddChild(title);
		var button = title.GetNode<Button>("Center/Panel/Stack/NewdayButton");
		button.EmitSignal(BaseButton.SignalName.Pressed);
		router.ResetTransition();
		gs.AddCoins(5);
		button.EmitSignal(BaseButton.SignalName.Pressed);
		router.ResetTransition();
		t.That(gs.Coins == 5, "Title: second New day press does not reset the game again");
		title.Free();
		gs.NewGame();

		// HUD unsubscribes from GameState when it leaves the tree: a later coin change must not touch the freed label.
		var hud = GD.Load<PackedScene>("res://scenes/ui/Hud.tscn").Instantiate<Hud>();
		t.Root.AddChild(hud);
		string shown = hud.CoinText;
		t.Root.RemoveChild(hud);
		gs.AddCoins(7);
		t.That(hud.CoinText == shown, $"Hud: coin label no longer updates after leaving the tree ('{shown}' stays)");
		hud.Free();
		gs.AddCoins(1); // a freed HUD must not be called back
		gs.NewGame();
	}
}
