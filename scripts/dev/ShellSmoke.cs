using Godot;

/// <summary>Checks for WP-B: SceneRouter autoload, the four screen scenes, and the HUD.</summary>
public class ShellSmoke : ISmokeSuite
{
	public string Name => "Shell";

	public void Run(SmokeCheck t)
	{
		t.That(t.Root.GetNodeOrNull("/root/SceneRouter") is SceneRouter && SceneRouter.Instance != null, "SceneRouter autoload at /root/SceneRouter");

		// Instantiate without adding to the tree so screen _Ready code (StartDay, GrabFocus) doesn't run here.
		foreach (var screen in System.Enum.GetValues<Screen>())
		{
			string path = SceneRouter.PathOf(screen);
			var scene = ResourceLoader.Load<PackedScene>(path);
			var node = scene?.Instantiate();
			t.That(node is Control, $"{path} loads and instantiates");
			node?.Free();
		}

		// HUD: shows coins and reacts to GameState.
		var gs = GameState.Instance;
		gs.NewGame();
		var hud = ResourceLoader.Load<PackedScene>("res://scenes/ui/Hud.tscn").Instantiate<Hud>();
		t.Root.AddChild(hud);
		t.That(hud.CoinText == "0", $"HUD shows starting coins (got '{hud.CoinText}')");
		t.That(hud.ClockText == "Day 1 · 8:00 AM", $"HUD shows day and clock (got '{hud.ClockText}')");
		gs.AddCoins(7);
		t.That(hud.CoinText == "7", $"HUD updates after AddCoins (got '{hud.CoinText}')");
		gs.AdvanceDay();
		t.That(hud.ClockText.StartsWith("Day 2"), $"HUD updates after AdvanceDay (got '{hud.ClockText}')");
		hud.Free();
		gs.NewGame();

		// Router: GoTo starts a transition, and a second call during it is ignored.
		var router = SceneRouter.Instance;
		t.That(!router.IsTransitioning, "router idle at start");
		router.GoTo(Screen.Title);
		t.That(router.IsTransitioning, "GoTo(Title) starts a transition");
		router.GoTo(Screen.Prep); // must be ignored, no error
		t.That(router.IsTransitioning, "second GoTo during transition is ignored");
	}
}
