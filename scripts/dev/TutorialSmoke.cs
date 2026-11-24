using System.Linq;
using Godot;

/// <summary>
/// WP-G: onboarding and clarity. Title help panel, the day-1 hint bars (Prep and Open) driven by the state machine,
/// dismissal by X and click, the brew panel's instruction/keys/feedback, day-1 easing, and the fixed first arrival.
/// Synchronous like the other suites: time is driven by calling GameState.TickClock + CafeScreen.Tick directly.
/// </summary>
public class TutorialSmoke : ISmokeSuite
{
	public string Name => "Tutorial and clarity (WP-G)";

	public void Run(SmokeCheck t)
	{
		var gs = GameState.Instance;
		float oldLength = gs.DayLengthSeconds;
		try
		{
			CheckTitle(t, gs);
			CheckPrep(t, gs);
			CheckOpenWalkthrough(t, gs);
			CheckHintsOffAfterDayOne(t, gs);
			CheckBrewPanel(t, gs);
		}
		finally
		{
			gs.DayLengthSeconds = oldLength;
			gs.NewGame();
		}
	}

	private static InputEventAction Press(string action) => new() { Action = action, Pressed = true };

	private static void CheckTitle(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		var title = GD.Load<PackedScene>("res://scenes/Title.tscn").Instantiate<TitleScreen>();
		t.Root.AddChild(title);
		var vp = t.Root.GetViewport();
		t.That(!title.HelpOpen && vp.GuiGetFocusOwner() == title.NewDayButton, "title: New day is focused, help closed");
		t.That(title.GetNodeOrNull<Button>("Center/Panel/Stack/HowtoplayButton") != null, "title: there is a 'How to play' button");
		title.ShowHelp();
		t.That(title.HelpOpen && vp.GuiGetFocusOwner() == title.BackButton, "title: help opens with Back focused (never a screen without focus)");
		t.That(!title.GetNode<Control>("Center").Visible, "title: the menu is hidden while help is open");
		var lines = title.GetNode("HelpCenter/Panel").GetChild(0).GetChildren().OfType<Label>().Count(l => Hints.HowToPlay.Contains(l.Text));
		t.That(lines == Hints.HowToPlay.Count, $"title: help shows all {Hints.HowToPlay.Count} how-to-play lines");
		title._UnhandledInput(Press("cancel")); // X / Esc
		t.That(!title.HelpOpen && title.GetNode<Control>("Center").Visible, "title: X closes the help");
		t.That(vp.GuiGetFocusOwner() is Button { Text: "How to play" }, "title: focus returns to 'How to play'");
		title.ShowHelp();
		title.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
		t.That(!title.HelpOpen, "title: Back closes the help");
		title.Free();
	}

	private static void CheckPrep(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		var prep = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep);
		var vp = t.Root.GetViewport();
		t.That(prep.Hint != null && prep.Hint.Showing && prep.Hint.Text == Hints.PrepText(1), "prep day 1: hint bar shows the prep hint");
		t.That(vp.GuiGetFocusOwner() is Button { Text: "Open shop" }, "prep day 1: Open shop focused with the hint showing");
		prep._UnhandledInput(Press("cancel"));
		t.That(prep.Hint.Dismissed && !prep.Hint.Visible, "prep: X hides the hint");
		t.That(vp.GuiGetFocusOwner() is Button { Text: "Open shop" }, "prep: still focused after dismissing the hint");
		t.That(!prep.TryDismissHint(Press("cancel")), "prep: X is NOT consumed once the hint is dismissed");
		prep.Free();

		gs.NewGame();
		prep = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep);
		prep.Hint._GuiInput(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left });
		t.That(prep.Hint.Dismissed, "prep: a click on the hint hides it");
		prep.StartGrind();
		t.That(prep.GrindBar.Config.CyclesPerSecond < TimingBarMath.ConfigFor(BrewStep.Shot, PrepScreen.GrindBarQuality).CyclesPerSecond,
			"prep: day-1 grind bar is slower than the normal Shot speed");
		prep.SkipGrind();
		prep.Free();

		gs.NewGame();
		gs.AdvanceDay();
		prep = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep);
		t.That(prep.Hint == null, "prep day 2: no hint bar");
		prep.Free();
		gs.NewGame();
	}

	private static void Step(CafeScreen screen, GameState gs, int tenths)
	{
		for (int i = 0; i < tenths; i++)
		{
			gs.TickClock(0.1);
			screen.Tick(0.1);
			foreach (var c in screen.Room.GetChildren().OfType<Customer>())
			{
				var tween = c.ActiveTween;
				if (tween != null && tween.IsValid() && tween.IsRunning()) { tween.Pause(); tween.CustomStep(5.0); }
			}
		}
	}

	private static void CheckOpenWalkthrough(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		var screen = GD.Load<PackedScene>("res://scenes/Open.tscn").Instantiate<CafeScreen>();
		screen.UseStations = false; // this suite checks the old BrewPanel flow (WP-O keeps it as the fallback)
		screen.NavigateHook = _ => { };
		t.Root.AddChild(screen);

		Step(screen, gs, 1);
		t.That(screen.HintStep == OpenHintStep.WaitingForCustomer && screen.Hint.Showing, "open: starts with 'first customer coming'");
		t.That(screen.VisitCount == 0, "open: nobody before the first arrival");
		int arrivalTenths = (int)(CustomerSpawner.FirstArrivalSeconds * 10);
		Step(screen, gs, arrivalTenths - 1 - 3); // just before the fixed first arrival
		t.That(screen.VisitCount == 0, $"open: still empty just before {CustomerSpawner.FirstArrivalSeconds} s");
		Step(screen, gs, 6);
		t.That(screen.VisitCount >= 1, $"open: first customer arrives at {CustomerSpawner.FirstArrivalSeconds} s of game time");

		Step(screen, gs, 15); // the walk-in finishes
		t.That(screen.HintStep == OpenHintStep.ClickCustomer, "open: hint 'a customer is waiting: click them'");
		var customer = screen.Room.GetChildren().OfType<Customer>().First();
		t.That(screen.ClickAt(customer.Position + new Vector2(0, -8)), "open: clicking the customer opens the order");
		Step(screen, gs, 1);
		t.That(screen.HintStep == OpenHintStep.StartBrewing && screen.Hint.Text.Contains("Start brewing"), "open: hint 'Click Start brewing'");
		t.That(t.Root.GetViewport().GuiGetFocusOwner() is Button { Text: "Start brewing" }, "open: Start brewing has keyboard focus");

		screen.Dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);
		Step(screen, gs, 1);
		t.That(screen.HintStep == OpenHintStep.Brewing, "open: hint while brewing");
		var brew = screen.ActiveBrew;
		for (int i = 0; i < 10 && brew != null && brew.Active; i++) { brew.Bar.StopNow(); brew.SkipPauseForTests(); }
		if (brew != null && brew.StepCount == 0) brew.RunPendingForTests();
		Step(screen, gs, 1);
		t.That(screen.HintStep == OpenHintStep.Served, "open: hint after serving ('chat for friendship')");

		screen._UnhandledInput(Press("cancel")); // with a dialogue open, X must send the customer off, not eat the hint
		t.That(!screen.Hint.Dismissed, "open: X with a dialogue open is the dialogue's, not the hint's");
		Step(screen, gs, 1);
		t.That(screen.HintStep == OpenHintStep.None && !screen.Hint.Showing, "open: walkthrough ends after the first customer is served");
		screen.Free();

		// Dismiss with X while no dialogue is open, and by click.
		gs.NewGame();
		screen = GD.Load<PackedScene>("res://scenes/Open.tscn").Instantiate<CafeScreen>();
		screen.UseStations = false; // this suite checks the old BrewPanel flow (WP-O keeps it as the fallback)
		screen.NavigateHook = _ => { };
		t.Root.AddChild(screen);
		Step(screen, gs, 1);
		screen._UnhandledInput(Press("cancel"));
		t.That(screen.Hint.Dismissed, "open: X hides the hint when nothing else uses it");
		Step(screen, gs, 80);
		t.That(!screen.Hint.Showing, "open: a dismissed hint stays hidden as the steps change");
		t.That(screen.Room.GetChildren().OfType<Customer>().Any(), "open: hint dismissal does not block the game (customers still arrive)");
		screen.Free();
	}

	private static void CheckHintsOffAfterDayOne(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		gs.AdvanceDay();
		var screen = GD.Load<PackedScene>("res://scenes/Open.tscn").Instantiate<CafeScreen>();
		screen.UseStations = false; // this suite checks the old BrewPanel flow (WP-O keeps it as the fallback)
		screen.NavigateHook = _ => { };
		t.Root.AddChild(screen);
		Step(screen, gs, 80);
		t.That(screen.HintStep == OpenHintStep.None && !screen.Hint.Showing, "open day 2: no hints");
		screen.Free();
		gs.NewGame();
	}

	private static void CheckBrewPanel(SmokeCheck t, GameState gs)
	{
		var panel = GD.Load<PackedScene>("res://scenes/brew/BrewPanel.tscn").Instantiate<BrewPanel>();
		t.Root.AddChild(panel);
		panel.Begin(Menu.Get(ItemId.Latte), 0.75, 1);
		string all = AllText(panel);
		t.That(all.Contains("pull the shot") && all.Contains(BrewRecipes.InstructionFor(BrewStep.Shot)), "brew: shows the step name and the plain-language instruction");
		t.That(all.Contains(BrewRecipes.KeysText), "brew: states which keys work");
		var d1 = panel.Bar.Config;
		panel.Free();

		panel = GD.Load<PackedScene>("res://scenes/brew/BrewPanel.tscn").Instantiate<BrewPanel>();
		t.Root.AddChild(panel);
		panel.Begin(Menu.Get(ItemId.Latte), 0.75, 5);
		var d5 = panel.Bar.Config;
		t.That(d1.CyclesPerSecond < d5.CyclesPerSecond && d1.PerfectHalfWidth > d5.PerfectHalfWidth, $"brew: day 1 is slower and has a wider green zone than day 5 ({d1.CyclesPerSecond:0.00}/s, +-{d1.PerfectHalfWidth:0.000} vs {d5.CyclesPerSecond:0.00}/s, +-{d5.PerfectHalfWidth:0.000})");

		panel.Bar.StopNow();
		t.That(panel.Bar.LastFeedback is "Perfect!" or "Good" or "Miss", $"brew: feedback word after a stop is Perfect/Good/Miss (got '{panel.Bar.LastFeedback}')");
		t.That(AllText(panel).Contains(panel.Bar.LastFeedback), "brew: the feedback word is visible on the panel");
		panel.SkipPauseForTests();
		t.That(panel.StepText == "Step 2/2" && AllText(panel).Contains(BrewRecipes.InstructionFor(BrewStep.Milk)), "brew: step 2 shows its own instruction");
		panel.Free();
	}

	/// <summary>Concatenated text of every Label under the node (what the player can read).</summary>
	private static string AllText(Node root)
	{
		var sb = new System.Text.StringBuilder();
		void Walk(Node n)
		{
			if (n is Label l) sb.Append(l.Text).Append('|');
			foreach (var c in n.GetChildren()) Walk(c);
		}
		Walk(root);
		return sb.ToString();
	}
}
