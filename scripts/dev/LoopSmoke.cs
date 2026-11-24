using System.Linq;
using Godot;

/// <summary>
/// WP-E: plays a whole (short) day through the real Open.tscn with a scripted driver, then checks Prep and Close.
/// The suite is synchronous, so time is driven by calling the same methods the scene uses each frame
/// (GameState.TickClock + CafeScreen.Tick) and by stepping customer Tweens by hand (CustomStep).
/// </summary>
public class LoopSmoke : ISmokeSuite
{
	public string Name => "Loop (WP-E)";

	public void Run(SmokeCheck t)
	{
		var gs = GameState.Instance;
		float oldLength = gs.DayLengthSeconds;
		try
		{
			PlayDay(t, gs);
			CheckPrep(t, gs);
			CheckClose(t, gs);
		}
		finally
		{
			gs.DayLengthSeconds = oldLength;
			gs.NewGame();
		}
	}

	private static void PlayDay(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		gs.DayLengthSeconds = 12;
		int coinsBefore = gs.Coins;
		int chatBefore = ChatTotal(gs);

		var screen = GD.Load<PackedScene>("res://scenes/Open.tscn").Instantiate<CafeScreen>();
		Screen? went = null;
		screen.NavigateHook = s => went = s; // do not really change scene in a smoke run
		t.Root.AddChild(screen);               // runs _Ready: StartDay, builds the room, builds the schedule

		t.That(screen.ScheduleCount == CustomerSpawner.CustomerCount(1), $"day-1 schedule has {CustomerSpawner.CustomerCount(1)} customers (got {screen.ScheduleCount})");
		t.That(gs.ClockRunning, "Open screen starts the day clock");

		ulong ignoredId = 0;
		bool testedCancel = false, chatted = false;
		int guard = 0;
		for (; guard < 8000 && !screen.Finished; guard++)
		{
			gs.TickClock(0.1);
			screen.Tick(0.1);
			StepAnimations(screen);
			Drive(screen, ref ignoredId, ref testedCancel, ref chatted, t);
		}

		t.That(screen.Finished && went == Screen.Close, $"day ends by navigating to Close (steps used: {guard})");
		var s = screen.Summary;
		t.That(s.Served + s.WalkedOut == screen.ScheduleCount, $"every customer was served or walked out ({s.Served} + {s.WalkedOut} of {screen.ScheduleCount})");
		t.That(s.Served >= 1, "at least one customer was served");
		t.That(s.WalkedOut >= 1, "the ignored customer walked out when patience ran out");
		t.That(gs.Coins - coinsBefore == s.TotalCoins, $"coins gained ({gs.Coins - coinsBefore}) equal summary total ({s.TotalCoins})");
		t.That(s.TotalCoins == s.SalesCoins + s.TipCoins && s.SalesCoins > 0, "summary sales + tips add up");
		t.That(ReferenceEquals(gs.LastSummary, s), "GameState.LastSummary holds the day's summary");
		t.That(s.NewUnlocksTomorrow.Contains(ItemId.Matcha), "day 1 summary lists Matcha as new tomorrow");
		t.That(screen.VisitCount == 0 && screen.TicketCount == 0, "no customers or tickets left over");
		t.That(!gs.ClockRunning, "clock stopped at the end of the day");
		t.That(ChatTotal(gs) - chatBefore == 1, "one chat added exactly one chat point");
		t.That(gs.Plan.TotalStock <= DayPlan.PastryCapacity, "pastry stock is consistent");
		screen.Free();
		gs.NewGame();
	}

	/// <summary>One scripted "player" action per step. Serves everyone except the first customer it sees.</summary>
	private static void Drive(CafeScreen screen, ref ulong ignoredId, ref bool testedCancel, ref bool chatted, SmokeCheck t)
	{
		var brew = screen.ActiveBrew;
		if (brew != null)
		{
			// Finish the brew exactly as a player would: stop each bar, let the feedback pause pass.
			if (brew.StepCount == 0) { brew.RunPendingForTests(); return; }
			for (int i = 0; i < 10 && brew.Active; i++)
			{
				brew.Bar.StopNow();
				brew.SkipPauseForTests();
			}
			return;
		}

		var dialogue = screen.Dialogue;
		if (dialogue.Visible)
		{
			if (dialogue.BrewEnabled)
			{
				if (!testedCancel)
				{
					testedCancel = true;
					screen.DismissDialogue(); // X on an order: back to waiting, ticket stays
					t.That(!dialogue.Visible && screen.TicketCount == 1, "cancelling an order hides the dialogue and keeps the ticket");
					return;
				}
				dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);
			}
			else if (dialogue.ChatEnabled)
			{
				if (!chatted)
				{
					chatted = true;
					dialogue.EmitSignal(DialogueBox.SignalName.ChatPressed);
					t.That(!dialogue.ChatEnabled, "chat is once per visit (button disabled after use)");
				}
				else screen.DismissDialogue();
			}
			else screen.DismissDialogue(); // chat line is up: say goodbye
			return;
		}

		foreach (var c in screen.Room.GetChildren().OfType<Customer>())
		{
			if (ignoredId == 0 && c.Position.X > 0) ignoredId = c.GetInstanceId(); // first one seen is never served
			if (c.GetInstanceId() == ignoredId) continue;
			if (screen.ClickAt(c.Position + new Vector2(0, -8))) return;
		}
	}

	/// <summary>Runs every customer Tween to completion by hand (a synchronous suite cannot wait for frames).</summary>
	private static void StepAnimations(CafeScreen screen)
	{
		foreach (var c in screen.Room.GetChildren().OfType<Customer>().ToList())
		{
			var tween = c.ActiveTween;
			if (tween != null && tween.IsValid() && tween.IsRunning())
			{
				tween.Pause();
				tween.CustomStep(5.0);
			}
		}
	}

	private static int ChatTotal(GameState gs) =>
		System.Enum.GetValues<RegularId>().Sum(r => gs.GetHearts(r) * GameState.ChatPointsPerHeart + gs.GetChatPoints(r));

	private static void CheckPrep(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		var prep = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep);
		t.That(t.Root.GetViewport().GuiGetFocusOwner() is Button { Text: "Open shop" }, "Prep: Open shop has focus");
		t.That(prep.CaseLeftText.StartsWith("12/12"), $"Prep: case starts full (got '{prep.CaseLeftText}')");
		t.That(prep.AdjustPastry(ItemId.Croissant, -1) && prep.Plan.GetStock(ItemId.Croissant) == 3, "Prep: minus removes one croissant");
		t.That(!prep.AdjustPastry(ItemId.Croissant, 2), "Prep: cannot exceed capacity 12");
		t.That(prep.AdjustPastry(ItemId.Croissant, 1) && prep.Plan.TotalStock == 12, "Prep: plus refills to capacity");
		t.That(!prep.AdjustPastry(ItemId.Cake, 1), "Prep: locked pastry cannot be stocked");
		prep.CycleSpecial(1);
		t.That(prep.Plan.Special == ItemId.Espresso && prep.SpecialText == "Espresso", "Prep: special picker cycles to the next item");
		prep.CycleSpecial(-1);
		t.That(prep.Plan.Special == ItemId.Latte, "Prep: special picker cycles back");

		prep.StartGrind();
		t.That(prep.GrindOpen && prep.GrindBar.Running, "Prep: grind opens the timing bar");
		prep.GrindBar.StopNow(); // emits Stopped -> FinishGrind
		t.That(prep.Plan.GrindQuality >= 0.5 && prep.Plan.GrindQuality <= 1.0 && prep.GrindText.StartsWith("Ground"), $"Prep: grind sets quality 0.5..1 ({prep.Plan.GrindQuality:0.00})");
		prep.CloseOverlay();
		t.That(!prep.GrindOpen && t.Root.GetViewport().GuiGetFocusOwner() is Button { Text: "Open shop" }, "Prep: overlay closed, focus back on Open shop");
		prep.StartGrind();
		t.That(!prep.GrindOpen, "Prep: only one grind per day");
		prep.Free();

		var prep2 = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep2);
		prep2.StartGrind();
		prep2.SkipGrind();
		t.That(!prep2.GrindOpen && prep2.Plan.GrindQuality == 0.75 && prep2.GrindText.StartsWith("Skipped"), "Prep: skipping the grind keeps 0.75");
		prep2.Free();
	}

	private static void CheckClose(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		var summary = new DaySummary();
		summary.RecordServed(new TipResult(4, 2));
		summary.RecordWalkout();
		summary.NewUnlocksTomorrow.Add(ItemId.Matcha);
		gs.LastSummary = summary;
		gs.AddCoins(6);
		var close = GD.Load<PackedScene>("res://scenes/Close.tscn").Instantiate<CloseScreen>();
		t.Root.AddChild(close);
		t.That(close.TotalText == "6 coins", $"Close: shows the day's total (got '{close.TotalText}')");
		t.That(close.NewTomorrowText == "New tomorrow: Matcha", $"Close: shows new unlocks (got '{close.NewTomorrowText}')");
		t.That(t.Root.GetViewport().GuiGetFocusOwner() is Button { Text: "Next day" }, "Close: Next day has focus");
		close.Free();
		gs.NewGame();
	}
}
