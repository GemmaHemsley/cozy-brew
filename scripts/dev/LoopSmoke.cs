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
			CheckPaths(t, gs);
			CheckPrep(t, gs);
			CheckPrepDay5(t, gs);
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
		screen.UseStations = false; // this suite checks the old BrewPanel flow (WP-O keeps it as the fallback)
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

	// ---------------------------------------------------------------- risky paths

	private static CafeScreen NewScreen(SmokeCheck t, GameState gs, out int[] navigations)
	{
		gs.NewGame();
		gs.DayLengthSeconds = 12;
		var screen = GD.Load<PackedScene>("res://scenes/Open.tscn").Instantiate<CafeScreen>();
		screen.UseStations = false; // this suite checks the old BrewPanel flow (WP-O keeps it as the fallback)
		var count = new int[1];
		navigations = count;
		screen.NavigateHook = _ => count[0]++;
		t.Root.AddChild(screen);
		return screen;
	}

	/// <summary>Runs 4 simulated seconds so arrivals have walked to their slots (patience is still nearly full).</summary>
	private static void Warm(CafeScreen screen, GameState gs)
	{
		for (int i = 0; i < 40; i++)
		{
			gs.TickClock(0.1);
			screen.Tick(0.1);
			StepAnimations(screen);
		}
	}

	private static System.Collections.Generic.List<Customer> Customers(CafeScreen screen) =>
		screen.Room.GetChildren().OfType<Customer>().Where(c => !c.IsQueuedForDeletion()).OrderBy(c => c.Position.X).ToList();

	private static bool Click(CafeScreen screen, Customer c) => screen.ClickAt(c.Position + new Vector2(0, -8));

	private static void FinishBrew(BrewPanel brew)
	{
		if (brew.StepCount == 0) { brew.RunPendingForTests(); return; }
		for (int i = 0; i < 10 && brew.Active; i++) { brew.Bar.StopNow(); brew.SkipPauseForTests(); }
	}

	private static void CheckPaths(SmokeCheck t, GameState gs)
	{
		// --- click conversion: the room offset and scaled must not matter
		var screen = NewScreen(t, gs, out _);
		Warm(screen, gs);
		var custs = Customers(screen);
		t.That(custs.Count == 3, $"paths: three customers at the counter (got {custs.Count})");
		screen.Room.Position = new Vector2(20, 10);
		screen.Room.Scale = new Vector2(2, 2);
		t.That(screen.ClickAtGlobal(custs[0].GlobalPosition + new Vector2(0, -8) * 2), "click: global position converts into the offset/scaled room");
		t.That(!screen.ClickAtGlobal(new Vector2(1, 1)), "click: empty space hits nothing");
		screen.Room.Position = Vector2.Zero;
		screen.Room.Scale = Vector2.One;
		screen.DismissDialogue();

		// --- switching customer mid-order: the first goes back to waiting, both keep their tickets
		string first = null;
		t.That(Click(screen, custs[0]), "switch: first order opened");
		first = screen.Dialogue.NameText;
		t.That(Click(screen, custs[1]) && screen.Dialogue.NameText != first, "switch: second customer takes over the dialogue");
		t.That(screen.TicketCount == 2 && screen.Dialogue.BrewEnabled, "switch: two tickets, brew enabled for the new owner");
		t.That(Click(screen, custs[0]) && screen.Dialogue.NameText == first, "switch: the first customer can be opened again");

		// --- serve the first, then switch to a third while the served one is still lingering
		screen.Dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);
		t.That(screen.ActiveBrew != null && !screen.Dialogue.Visible, "switch: brewing hides the dialogue and shows the brew panel");
		FinishBrew(screen.ActiveBrew);
		t.That(screen.ActiveBrew == null && screen.Summary.Served == 1, "served: brew panel is released and the sale recorded");
		t.That(screen.Dialogue.Visible && screen.Dialogue.ChatEnabled && !screen.Dialogue.BrewEnabled, "served: thank-you shown with Chat only");
		int visitsBefore = screen.VisitCount;
		t.That(Click(screen, custs[2]), "served: clicking another customer works while one lingers");
		StepAnimations(screen);
		t.That(screen.VisitCount == visitsBefore - 1, "served: the lingering customer left when another conversation began");
		t.That(screen.Dialogue.BrewEnabled, "served: dialogue now belongs to the new order");

		// --- X on a served customer
		screen.Dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);
		FinishBrew(screen.ActiveBrew);
		int visits2 = screen.VisitCount;
		screen.DismissDialogue();
		StepAnimations(screen);
		t.That(!screen.Dialogue.Visible && screen.VisitCount == visits2 - 1 && screen.Summary.Served == 2, "X on a served customer: dialogue closes and they leave");
		screen.Free();

		// --- walkout in the middle of a brew
		screen = NewScreen(t, gs, out _);
		Warm(screen, gs);
		custs = Customers(screen);
		BrewPanel stuck = null;
		foreach (var c in custs)
		{
			Click(screen, c);
			screen.Dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);
			if (screen.ActiveBrew != null && screen.ActiveBrew.StepCount > 0) { stuck = screen.ActiveBrew; break; }
			if (screen.ActiveBrew != null) FinishBrew(screen.ActiveBrew); // a pastry: serve it and try the next customer
			screen.DismissDialogue();
		}
		t.That(stuck != null && stuck.Active, "mid-brew: a drink brew is running");
		if (stuck != null)
		{
			int walkedBefore = screen.WalkedOutCount;
			screen.Tick(1000); // patience runs out for everyone present
			t.That(screen.ActiveBrew == null && stuck.IsQueuedForDeletion(), "mid-brew walkout: brew panel is freed, nothing modal left");
			t.That(screen.WalkedOutCount > walkedBefore && screen.TicketCount == 0 && !screen.Dialogue.Visible, "mid-brew walkout: counted, ticket removed, dialogue hidden");
			StepAnimations(screen);
			t.That(screen.VisitCount == 0, "mid-brew walkout: customers left and their slots were released");
			gs.TickClock(20); // WP-G: arrivals are no longer all bunched at t<=0 on a 12 s day, so let the rest of the schedule come due
			screen.Tick(0.1);
			StepAnimations(screen);
			t.That(screen.VisitCount > 0, "mid-brew walkout: a queued customer can take a freed slot");
		}
		screen.Free();

		// --- out-of-stock pastry: the safety net turns the customer into a walkout instead of serving from nothing
		screen = NewScreen(t, gs, out _);
		foreach (var p in Menu.All.Where(i => i.Kind == ItemKind.Pastry)) gs.Plan.TrySetStock(p.Id, 0); // after the schedule was built
		Warm(screen, gs);
		int served = 0;
		for (int round = 0; round < 8 && screen.WalkedOutCount == 0; round++)
		{
			foreach (var c in Customers(screen))
			{
				if (!Click(screen, c)) continue;
				screen.Dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);
				if (screen.ActiveBrew != null) { FinishBrew(screen.ActiveBrew); served++; screen.DismissDialogue(); }
				break;
			}
			StepAnimations(screen);
			gs.TickClock(0.1);
			screen.Tick(0.1);
			StepAnimations(screen);
		}
		t.That(screen.WalkedOutCount >= 1 && screen.ActiveBrew == null && !screen.Dialogue.Visible, $"out of stock: a pastry order with no stock walks out (served {served} drinks first)");
		t.That(gs.Plan.TotalStock == 0, "out of stock: stock never goes negative");
		screen.Free();

		// --- day end with customers still present: Close is requested exactly once, and only after they are gone
		screen = NewScreen(t, gs, out var nav);
		Warm(screen, gs);
		for (int i = 0; i < 90; i++) { gs.TickClock(0.1); screen.Tick(0.1); StepAnimations(screen); } // 13 s total > 12 s day
		t.That(gs.ClockSeconds >= gs.DayLengthSeconds && screen.VisitCount > 0 && !screen.Finished && nav[0] == 0, "day end: time is up but customers remain, so the day stays open");
		for (int i = 0; i < 30 && !screen.Finished; i++) { screen.Tick(1000); StepAnimations(screen); }
		for (int i = 0; i < 5; i++) { screen.Tick(1000); StepAnimations(screen); }
		t.That(screen.Finished && nav[0] == 1, $"day end: Close requested exactly once (got {nav[0]})");
		t.That(screen.Summary.Served + screen.Summary.WalkedOut == screen.ScheduleCount, "day end: everyone accounted for");
		screen.Free();
		gs.NewGame();
	}

	private static void CheckPrepDay5(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		for (int i = 0; i < 4; i++) gs.AdvanceDay(); // day 5: Matcha and Cake unlocked
		var prep = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep);
		var size = prep.PanelMinimumSize;
		GD.Print($"  info Prep day 5 panel minimum size: {size}");
		t.That(gs.IsUnlocked(ItemId.Cake) && gs.UnlockedItems.Count(i => i.Kind == ItemKind.Pastry) == 4, "prep day 5: four pastry rows");
		t.That(size.X <= 320 && size.Y <= 180, $"prep day 5: whole panel (incl. Open shop) fits 320x180 (min size {size})");
		t.That(size == size.Floor(), "prep day 5: whole-pixel panel size");
		// Every control row must itself fit inside the panel's height (rows are stacked, none positioned outside it).
		t.That(AllControls(prep.GetNode("Center/Panel")).All(c => c.GetCombinedMinimumSize().X <= 320 && c.GetCombinedMinimumSize().Y <= 180), "prep day 5: every control's minimum size fits the screen");
		prep.Free();
		gs.NewGame();
	}

	private static System.Collections.Generic.IEnumerable<Control> AllControls(Node n)
	{
		foreach (var child in n.GetChildren())
		{
			if (child is Control c) yield return c;
			foreach (var d in AllControls(child)) yield return d;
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
