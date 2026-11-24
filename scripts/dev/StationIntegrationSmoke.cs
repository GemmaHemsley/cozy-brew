using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// WP-O: the stations inside the café loop. A scripted day on the real Open.tscn: a perfect latte through the station shell, a sloppy espresso,
/// a walk-in muffin from stock, a special cookie made to order (Mix, Oven, Top), a walkout and a cancel mid-order; then a Prep batch on the real
/// Prep.tscn and the resets on AdvanceDay / NewGame. The run is synchronous, so time is driven by hand (CafeScreen.Tick, StationShell._Process,
/// the screens' scripted-input hooks) and nodes are freed immediately.
/// </summary>
public class StationIntegrationSmoke : ISmokeSuite
{
	private const double Dt = 1.0 / 60;

	public string Name => "StationIntegration (WP-O)";

	public void Run(SmokeCheck t)
	{
		var gs = GameState.Instance;
		float oldLength = gs.DayLengthSeconds;
		bool oldRelaxed = gs.RelaxedMode;
		try
		{
			ScriptedDay(t, gs);
			WalkoutAndCancel(t, gs);
			PrepBatch(t, gs);
			Resets(t, gs);
		}
		finally
		{
			gs.DayLengthSeconds = oldLength;
			gs.RelaxedMode = oldRelaxed;
			gs.NewGame();
		}
	}

	// ---------------------------------------------------------------- the café

	private static CafeScreen NewCafe(SmokeCheck t, GameState gs, ItemId special = ItemId.Latte)
	{
		gs.NewGame();
		gs.DayLengthSeconds = 3600; // the clock is never ticked here, so the real schedule never spawns: arrivals are scripted
		gs.Plan.Special = special;
		var screen = GD.Load<PackedScene>("res://scenes/Open.tscn").Instantiate<CafeScreen>();
		screen.NavigateHook = _ => { };
		t.Root.AddChild(screen);
		return screen;
	}

	private static void StepAnimations(CafeScreen screen)
	{
		foreach (var c in screen.Room.GetChildren().OfType<Customer>().ToList())
		{
			var tween = c.ActiveTween;
			if (tween != null && tween.IsValid() && tween.IsRunning()) { tween.Pause(); tween.CustomStep(5.0); }
		}
	}

	/// <summary>A customer arrives and walks to the counter (about 0.3 s of patience used).</summary>
	private static void Arrive(CafeScreen screen, RegularId who, Mood mood, ItemId item)
	{
		screen.EnqueueArrivalForTests(new Arrival(0, Roster.Get(who), mood, item));
		screen.Tick(0.1);
		StepAnimations(screen);
		screen.Tick(0.1);
	}

	private static bool ClickAny(CafeScreen screen)
	{
		foreach (var c in screen.Room.GetChildren().OfType<Customer>().Where(c => !c.IsQueuedForDeletion()))
			if (screen.ClickAt(c.Position + new Vector2(0, -8))) return true;
		return false;
	}

	private static void StartBrewing(CafeScreen screen) => screen.Dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);

	private static void Leave(CafeScreen screen)
	{
		screen.DismissDialogue();
		StepAnimations(screen);
		screen.Tick(0.1);
	}

	private static void ScriptedDay(SmokeCheck t, GameState gs)
	{
		var screen = NewCafe(t, gs, special: ItemId.Cookie);
		t.That(screen.UseStations, "stations are the default flow");
		t.That(ReferenceEquals(gs.DayOven, gs.DayOven) && gs.DayOven != null && gs.DayOven.SpeedMultiplier == 1, "the café runs the day oven at 1x");
		int coins = gs.Coins;

		// A leftover Prep batch is baking (order id 0): it must keep baking while the player makes coffee.
		gs.DayOven.Insert(0, ItemId.Croissant, 90, 0);

		// ---- 1. a perfect latte -------------------------------------------------------------------------------------
		Arrive(screen, RegularId.Juniper, Mood.Calm, ItemId.Latte);
		t.That(ClickAny(screen) && screen.Dialogue.Visible && screen.Dialogue.BrewEnabled, "latte: clicking Juniper opens the order dialogue");
		StartBrewing(screen);
		var s = screen.ActiveSession;
		t.That(s != null && s.Kind == SessionKind.Drink && s.Item == ItemId.Latte && !screen.Dialogue.Visible, "latte: Start brewing opens the station shell and hides the dialogue");
		if (s == null) { screen.Free(); return; }
		t.That(s.Shell.Current == StationShell.Tab.Espresso, "latte: the shell starts on the Espresso tab");
		t.That(s.Shell.Ticket.Row1Text == "Juniper" && s.Shell.Ticket.Line2 == "Latte" && s.Shell.Ticket.Icon != null, $"latte: ticket shows the customer and the drink ('{s.Shell.Ticket.Row1Text}' / '{s.Shell.Ticket.Line2}')");
		t.That(s.Required.SequenceEqual(new[] { StepId.Grind, StepId.Tamp, StepId.Pull, StepId.Steam, StepId.Pour }), "latte: five steps, Grind to Pour");
		t.That(s.Shell.Instructions.StepName == "Grind" && s.Shell.Steps.Count == 5 && s.Shell.Steps.ActiveIndex == 0, "latte: instruction strip and tracker show Grind");
		var tabs = s.Shell.Tabs;
		t.That(tabs.IsEnabled(StationShell.Tab.Espresso) && tabs.IsEnabled(StationShell.Tab.Milk) && tabs.IsEnabled(StationShell.Tab.Oven) && !tabs.IsEnabled(StationShell.Tab.Mix) && !tabs.IsEnabled(StationShell.Tab.Top),
			"latte: Espresso, Milk and Oven tabs on; Mix and Top off");
		t.That(s.Shell.MouseFilter == Control.MouseFilterEnum.Ignore, "the shell root lets clicks through to the screens");
		t.That(ReferenceEquals(s.OvenScreen.Oven, gs.DayOven), "the Oven tab shows the day oven");
		t.That(ReferenceEquals(s.Espresso.Run, s.Milk.Run) && ReferenceEquals(s.Espresso.Run, s.CoffeeRun), "both coffee screens share one run");

		// A real left-click reaches the Espresso screen (station_hold = left mouse) through the whole GUI path.
		// (Earlier smoke suites leave full-screen Controls under the test root; hide them so only the game's own nodes see the click.)
		var leftovers = t.Root.GetChildren().OfType<Control>().Where(c => c != screen && c.Visible).ToList();
		foreach (var c in leftovers) c.Visible = false;
		var press = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = new Vector2(160, 60), GlobalPosition = new Vector2(160, 60) };
		t.Root.GetViewport().PushInput(press);
		t.That(s.CoffeeRun.Grind.Holding, "a real mouse press on the shell starts the grind (the shell root does not swallow it)");
		var release = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = new Vector2(160, 60), GlobalPosition = new Vector2(160, 60) };
		t.Root.GetViewport().PushInput(release);
		foreach (var c in leftovers) c.Visible = true;
		t.That(!s.CoffeeRun.Grind.Holding, "and the release lets go");

		// The oven keeps baking while we are on the coffee tab, and the Oven tab shows an alert once the batch is nearly done.
		var slot = gs.DayOven.Slots[0];
		double before = slot.Elapsed;
		screen.Tick(1);
		t.That(Math.Abs(slot.Elapsed - (before + 1)) < 1e-6, $"oven advances by the café's Tick while the Espresso tab is open ({before:F1} -> {slot.Elapsed:F1})");
		t.That(!tabs.HasAlert(StationShell.Tab.Oven), "no oven alert while the batch is young");
		gs.DayOven.Tick(0.62 * slot.Seconds - slot.Elapsed);
		screen.Tick(0.05);
		t.That(gs.DayOven.AnyAlmostDone && tabs.HasAlert(StationShell.Tab.Oven), "Oven tab alert once a slot is 60% baked (AnyAlmostDone)");
		gs.RelaxedMode = true;
		before = slot.Elapsed;
		screen.Tick(1);
		t.That(slot.Elapsed == before && gs.DayOven.Paused, "Relaxed mode pauses the oven off the Oven tab");
		s.Shell.SelectTab(StationShell.Tab.Oven);
		screen.Tick(1);
		t.That(Math.Abs(slot.Elapsed - (before + 1)) < 1e-6 && !gs.DayOven.Paused && !tabs.HasAlert(StationShell.Tab.Oven), "...and runs it on the Oven tab (alert clears there)");
		gs.RelaxedMode = false;
		s.Shell.SelectTab(StationShell.Tab.Espresso);

		PerfectCoffee(t, s, "latte");
		s.Tick(0);
		t.That(s.IsComplete && s.Results.Count == 5, "latte: all five steps finished");
		t.That(s.Shell.Current == StationShell.Tab.Order && s.Order.ServeEnabled, "latte: the Order tab opens with Serve enabled");
		t.That(Math.Abs(s.Outcome.Score - s.CoffeeRun.FinalScore) < 1e-9, $"latte: session score equals CoffeeOrderRun.FinalScore ({s.Outcome.Score:F1})");
		t.That(s.Outcome.Stars == Stars.Three && s.Outcome.Accuracy >= 0.9, $"latte: a perfect run earns three stars (score {s.Outcome.Score:F1})");
		t.That(s.Order.TitleText.Contains("3 stars"), $"latte: the Order tab headline shows the stars ('{s.Order.TitleText}')");
		t.That(gs.GetChatPoints(RegularId.Juniper) == 0 && summaryServed(screen) == 0, "latte: nothing is paid before Serve");
		s.Serve();
		t.That(screen.ActiveSession == null && summaryServed(screen) == 1, "latte: Serve closes the shell and records the sale");
		t.That(gs.Coins - coins == 7, $"latte: Calm, three stars = 4 sale + 3 tip (got {gs.Coins - coins})");
		t.That(gs.GetChatPoints(RegularId.Juniper) == 1, "latte: three stars on a regular = +1 chat point");
		t.That(screen.Dialogue.Visible && screen.Dialogue.LineText.Contains("3 stars") && screen.Dialogue.LineText.Contains("+7 coins"), $"latte: the serve dialogue shows stars and coins ('{screen.Dialogue.LineText}')");
		t.That(screen.Dialogue.ChatEnabled, "latte: chat is still available after serving");
		screen.Tick(0.1);
		t.That(!IsInstanceValid(s), "latte: the closed session is freed on the next Tick");
		Leave(screen);
		coins = gs.Coins;

		// ---- 2. a sloppy espresso (and the leftover batch is pulled during an order) --------------------------------
		Arrive(screen, RegularId.Milo, Mood.Calm, ItemId.Espresso);
		t.That(ClickAny(screen), "espresso: Milo's order opens");
		StartBrewing(screen);
		s = screen.ActiveSession;
		t.That(s != null && s.Required.SequenceEqual(new[] { StepId.Grind, StepId.Tamp, StepId.Pull }), "espresso: three steps");
		if (s == null) { screen.Free(); return; }
		t.That(!s.Shell.Tabs.IsEnabled(StationShell.Tab.Milk) && s.Shell.Current == StationShell.Tab.Espresso, "espresso: no Milk tab for an espresso");
		// pull the leftover croissants out first
		s.OvenScreen.ScriptedInput = true;
		gs.DayOven.Tick(0.72 * gs.DayOven.Slots[0].Seconds - gs.DayOven.Slots[0].Elapsed);
		s.Shell.SelectTab(StationShell.Tab.Oven);
		ItemId stockedPastry = default; double stockedQuality = 0; BatchStocking stocking = default; int stockedEvents = 0;
		s.BatchStocked += (p, q, st) => { stockedPastry = p; stockedQuality = q; stocking = st; stockedEvents++; };
		Click(s.OvenScreen, s.OvenScreen.SlotRect(0).GetCenter());
		t.That(stockedEvents == 1 && stockedPastry == ItemId.Croissant && stocking.Replaced == 4 && stocking.Added == 0, "oven: a leftover Prep batch pulled mid-order goes into the (full) case, replacing older stock");
		t.That(Math.Abs(stockedQuality - BatchQuality.Of(90, 100)) < 0.5 && Math.Abs(gs.PastryQuality.QualityOf(ItemId.Croissant) - stockedQuality) < 1e-6, $"oven: batch quality = mix 90 + golden bake ({stockedQuality:F1}) is now the croissant stock quality");
		t.That(gs.Plan.GetStock(ItemId.Croissant) == 4 && gs.Plan.TotalStock == 12 && !s.IsComplete && s.Results.Count == 0, "oven: capacity respected and the open order is unaffected");
		s.Shell.SelectTab(StationShell.Tab.Espresso);
		SloppyEspresso(s);
		s.Tick(0);
		t.That(s.IsComplete && s.Outcome.Stars < Stars.Three && s.Outcome.Score < 70, $"espresso: sloppy run scores low ({s.Outcome.Score:F1}, {s.Outcome.Stars})");
		s.Serve();
		int gained = gs.Coins - coins;
		t.That(gained >= 3 && gained < 3 + 3 && gained < 7, $"espresso: the sale (3) is always paid, the tip is small ({gained} coins)");
		t.That(gs.GetChatPoints(RegularId.Milo) == 0, "espresso: fewer than three stars earn no chat point");
		screen.Tick(0.1);
		Leave(screen);
		coins = gs.Coins;

		// ---- 3. a walk-in muffin from stock -------------------------------------------------------------------------
		int muffins = gs.Plan.GetStock(ItemId.Muffin);
		Arrive(screen, RegularId.Rosie, Mood.Calm, ItemId.Muffin);
		t.That(ClickAny(screen), "muffin: Rosie's order opens");
		StartBrewing(screen);
		t.That(screen.ActiveSession == null && screen.ActiveBrew == null, "muffin: a walk-in pastry opens no minigame");
		t.That(gs.Plan.GetStock(ItemId.Muffin) == muffins - 1 && gs.PastryQuality.CountOf(ItemId.Muffin) == muffins - 1, "muffin: one item left the case (plan and quality record in step)");
		gained = gs.Coins - coins;
		t.That(gained == 5, $"muffin: plain stock (quality 75) pays 3 sale + 2 tip (got {gained})");
		t.That(screen.Dialogue.Visible && !screen.Dialogue.LineText.Contains("star"), "muffin: no stars shown for stock");
		Leave(screen);
		coins = gs.Coins;

		// ---- 4. the special cookie, made to order -------------------------------------------------------------------
		int cookies = gs.Plan.GetStock(ItemId.Cookie);
		Arrive(screen, RegularId.Theo, Mood.Calm, ItemId.Cookie);
		t.That(ClickAny(screen), "cookie: Theo's order opens");
		StartBrewing(screen);
		s = screen.ActiveSession;
		t.That(s != null && s.Kind == SessionKind.PastryToOrder, "cookie: today's special pastry opens the bakery shell");
		if (s == null) { screen.Free(); return; }
		t.That(gs.Plan.GetStock(ItemId.Cookie) == cookies - 1 && gs.PastryQuality.CountOf(ItemId.Cookie) == cookies - 1, "cookie: a special still takes one item out of the case");
		t.That(s.Shell.Current == StationShell.Tab.Mix && s.Shell.ScreenOf(StationShell.Tab.Espresso) == null, "cookie: starts on Mix; no coffee screens");
		t.That(s.Required.SequenceEqual(new[] { StepId.Mix, StepId.Bake, StepId.Top }), "cookie: Mix, Bake, Top");
		t.That(!s.Shell.Tabs.IsEnabled(StationShell.Tab.Top) && s.Shell.Tabs.IsEnabled(StationShell.Tab.Oven), "cookie: Top opens only after the bake");
		foreach (var screenBase in new BakeryStationBase[] { s.Mix, s.OvenScreen, s.Top }) screenBase.ScriptedInput = true;
		AddAll(s.Mix, PastryRecipes.IngredientsFor(ItemId.Cookie));
		Stir(s.Mix, 11.2);
		s.Mix.Done();
		t.That(s.Results.Count == 1 && s.Results[0].Step == StepId.Mix && s.Results[0].Score >= 99, $"cookie: mix scored ({s.Results[0].Score:F0})");
		t.That(gs.DayOven.Waiting.Count == 1 && gs.DayOven.Waiting[0].OrderId == s.OrderId && gs.DayOven.Waiting[0].Pastry == ItemId.Cookie, "cookie: the batter waits at the oven with this order's id (no auto insert)");
		t.That(gs.DayOven.Slots.All(x => x == null), "cookie: nothing was inserted behind the player's back");
		s.Tick(0);
		t.That(s.Shell.Tabs.HasAlert(StationShell.Tab.Oven), "cookie: the Oven tab alerts that a batter is waiting");
		s.Shell.SelectTab(StationShell.Tab.Oven);
		Click(s.OvenScreen, s.OvenScreen.WaitingRect(0).GetCenter());
		var cookieSlot = gs.DayOven.Slots.First(x => x != null);
		t.That(cookieSlot.OrderId == s.OrderId && cookieSlot.Pastry == ItemId.Cookie, "cookie: dragged into a slot with the order id");
		t.That(s.WaitingOnBake, "cookie: waiting on the bake once the batter is mixed");
		screen.Tick(0);
		double patience0 = s.Patience.Value;
		double speedSeen = 0;
		for (int i = 0; i < 400 && cookieSlot.Fraction < 0.72; i++) { screen.Tick(0.25); speedSeen = gs.DayOven.SpeedMultiplier; } // the café loop bakes it
		t.That(speedSeen == Oven.PrepOvenSpeed, "cookie: a special's batter bakes at 4x");
		t.That(Math.Abs(s.Patience.Value - patience0) < 1e-9, "cookie: the customer's patience waits while the special bakes");
		t.That(screen.OvenIconVisible, "oven icon: shown in the café view once the slot is almost done");
		t.That(cookieSlot.Fraction >= 0.72 && cookieSlot.Stage == BakeStage.Golden, $"cookie: baked to golden by the café loop ({cookieSlot.Fraction:F2})");
		int slotIndex = gs.DayOven.Slots.ToList().IndexOf(cookieSlot);
		Click(s.OvenScreen, s.OvenScreen.SlotRect(slotIndex).GetCenter());
		t.That(s.Results.Count == 2 && s.Results[1].Step == StepId.Bake && s.Results[1].Score >= 99, $"cookie: the Bake result comes from oven.Pulled ({s.Results[1].Score:F0})");
		screen.Tick(0.1);
		t.That(!s.WaitingOnBake && gs.DayOven.SpeedMultiplier == 1 && !screen.OvenIconVisible, "cookie: after the pull the oven is back to 1x, patience drains again and the oven icon is hidden");
		t.That(s.Shell.Tabs.IsEnabled(StationShell.Tab.Top), "cookie: Top is available after the bake");
		s.Shell.SelectTab(StationShell.Tab.Top);
		Click(s.Top, s.Top.ToolRect("icing").GetCenter());
		var ghost = s.BakeryRun.Topping.Ghost;
		s.Top.SetPointer(s.Top.ToScreen(ghost[0])); s.Top.Tick(Dt);
		s.Top.SetDown(true); s.Top.Tick(Dt);
		foreach (var g in ghost) { s.Top.SetPointer(s.Top.ToScreen(g)); s.Top.Tick(Dt); }
		s.Top.SetDown(false); s.Top.Tick(Dt);
		s.Top.Done();
		t.That(s.IsComplete && s.Results.Count == 3 && s.BakeryRun.IsDone, "cookie: Mix, Bake and Top are all in");
		t.That(Math.Abs(s.Outcome.Score - s.BakeryRun.FinalScore) < 1e-9 && s.Outcome.Stars == Stars.Three, $"cookie: three stars ({s.Outcome.Score:F1}); session score equals BakeryOrderRun.FinalScore");
		s.Serve();
		gained = gs.Coins - coins;
		t.That(gained >= 2 + TipCalculator.SpecialBonus, $"cookie: sale 2 + special bonus 1 + tip (got {gained})");
		t.That(gs.GetChatPoints(RegularId.Theo) == 1, "cookie: three stars on a regular = +1 chat point");
		t.That(screen.Summary.Served == 4 && screen.WalkedOutCount == 0, $"day so far: four customers served, none walked out (served {screen.Summary.Served})");
		screen.Tick(0.1);
		screen.Free();
		gs.NewGame();
	}

	private static int summaryServed(CafeScreen screen) => screen.Summary.Served;

	private static void WalkoutAndCancel(SmokeCheck t, GameState gs)
	{
		var screen = NewCafe(t, gs, special: ItemId.Cookie);
		Arrive(screen, RegularId.Juniper, Mood.Calm, ItemId.Latte);
		ClickAny(screen);
		StartBrewing(screen);
		var s = screen.ActiveSession;
		t.That(s != null, "cancel: shell open");
		if (s == null) { screen.Free(); return; }
		s.Cancel();
		t.That(screen.ActiveSession == null && !screen.Dialogue.Visible, "cancel: Cancel order closes the shell");
		screen.Tick(0.1);
		t.That(!IsInstanceValid(s), "cancel: the shell is freed on the next Tick");
		t.That(ClickAny(screen) && screen.Dialogue.BrewEnabled, "cancel: the customer is waiting again; the order can be reopened");
		StartBrewing(screen);
		var again = screen.ActiveSession;
		t.That(again != null && again.OrderId != s.OrderId, "cancel: a second try is a fresh order with a new id");

		// Walk out mid-order: patience keeps draining while the player is at the stations.
		int guard = 0;
		bool patienceBarMoved = false;
		for (; guard < 60 && screen.ActiveSession != null; guard++)
		{
			screen.Tick(2);
			if (screen.ActiveSession != null && screen.ActiveSession.Patience.Value < 0.95) patienceBarMoved = true;
		}
		t.That(patienceBarMoved, "walkout: the patience strip on the shell drains");
		t.That(screen.ActiveSession == null && screen.WalkedOutCount == 1 && !screen.Dialogue.Visible, $"walkout: the shell closes cleanly when patience runs out (after {guard * 2} s)");
		screen.Tick(0.1);
		t.That(!IsInstanceValid(again), "walkout: the shell node is freed");
		t.That(gs.Coins == 0, "walkout: no sale, no tip");
		StepAnimations(screen);
		screen.Tick(0.1);

		// A special pastry cancelled: the item goes back in the case.
		int cookies = gs.Plan.GetStock(ItemId.Cookie);
		Arrive(screen, RegularId.Theo, Mood.Calm, ItemId.Cookie);
		ClickAny(screen);
		StartBrewing(screen);
		t.That(screen.ActiveSession != null && gs.Plan.GetStock(ItemId.Cookie) == cookies - 1, "cancel special: the cookie is taken when the order starts");
		screen.ActiveSession?.Cancel();
		t.That(gs.Plan.GetStock(ItemId.Cookie) == cookies && gs.PastryQuality.CountOf(ItemId.Cookie) == cookies, "cancel special: ...and returned when the order is cancelled");
		screen.Tick(0.1);

		// Cancelled special while a leftover batch filled the case meanwhile: the cookie must not vanish.
		StepAnimations(screen);
		screen.Tick(0.1);
		cookies = gs.Plan.GetStock(ItemId.Cookie);
		Arrive(screen, RegularId.Theo, Mood.Calm, ItemId.Cookie);
		ClickAny(screen);
		StartBrewing(screen);
		t.That(screen.ActiveSession != null && gs.Plan.GetStock(ItemId.Cookie) == cookies - 1, "cancel special (full): the cookie is taken");
		StockPlanner.ApplyBatch(gs.Plan, gs.PastryQuality, ItemId.Muffin, 4, 100); // fills the free room and more
		t.That(gs.Plan.TotalStock == DayPlan.PastryCapacity, "cancel special (full): the case is full");
		screen.ActiveSession?.Cancel();
		t.That(gs.Plan.GetStock(ItemId.Cookie) == cookies && gs.Plan.TotalStock <= DayPlan.PastryCapacity, "cancel special (full): the cookie still comes back (a lower-quality unit made room)");
		screen.Tick(0.1);
		screen.Free();
		gs.NewGame();
	}

	// ---------------------------------------------------------------- Prep

	private static void PrepBatch(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		var prep = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		t.Root.AddChild(prep);
		var center = prep.GetNode<Control>("Center");
		t.That(prep.BakePastryName == "Croissant" && !prep.BakingOpen, "prep: the Bake row starts on Croissant");
		prep.CycleBake(1);
		t.That(prep.BakePastryName == "Muffin", "prep: the bake picker cycles");
		prep.CycleBake(-1);

		prep.ToggleRelaxed();
		t.That(gs.RelaxedMode && prep.RelaxedButtonOn, "prep: the Relaxed button turns Relaxed mode on");
		prep.ToggleRelaxed();
		t.That(!gs.RelaxedMode, "prep: ...and off again");

		prep.AdjustPastry(ItemId.Muffin, -4); // make room: 8 of 12
		t.That(gs.Plan.TotalStock == 8 && gs.PastryQuality.CountOf(ItemId.Muffin) == 0, "prep: the +/- buttons keep the quality record in step");
		prep.StartBatch();
		var s = prep.ActiveSession;
		t.That(prep.BakingOpen && s != null && s.Kind == SessionKind.PrepBatch && !center.Visible, "prep: Bake x4 opens the batch shell and hides the Prep panel");
		if (s == null) { prep.Free(); return; }
		prep.Tick(0.25);
		t.That(gs.DayOven.SpeedMultiplier == Oven.PrepOvenSpeed, "prep: the oven runs 4x");
		t.That(s.Required.SequenceEqual(new[] { StepId.Mix, StepId.Bake }) && s.Shell.Current == StationShell.Tab.Mix, "prep: a batch is Mix then Bake (no Top)");
		t.That(!s.Shell.Tabs.IsEnabled(StationShell.Tab.Top) && !s.Shell.Tabs.IsEnabled(StationShell.Tab.Espresso) && s.Shell.Tabs.IsEnabled(StationShell.Tab.Oven), "prep: only Order, Mix and Oven tabs");
		t.That(s.Shell.Ticket.Line1 == "Batch x4" && s.Shell.Ticket.Line2 == "Croiss." && !s.Patience.Visible, "prep: ticket says Batch, no patience bar");
		foreach (var screenBase in new BakeryStationBase[] { s.Mix, s.OvenScreen }) screenBase.ScriptedInput = true;
		AddAll(s.Mix, PastryRecipes.IngredientsFor(ItemId.Croissant));
		Stir(s.Mix, 11.2);
		s.Mix.Done();
		t.That(gs.DayOven.Waiting.Count == 1 && gs.DayOven.Waiting[0].OrderId == 0, "prep: the mixed batter waits at the oven with order id 0 (a batch)");
		s.Shell.SelectTab(StationShell.Tab.Oven);
		Click(s.OvenScreen, s.OvenScreen.WaitingRect(0).GetCenter());
		var slot = gs.DayOven.Slots.First(x => x != null);
		int ticks = 0;
		for (; ticks < 400 && slot.Fraction < 0.72; ticks++) prep.Tick(0.25);
		t.That(slot.Fraction >= 0.72 && ticks * 0.25 <= 11.5, $"prep: a 60 s croissant is golden after about 11 game seconds at 4x ({ticks * 0.25:F1} s)");
		ItemId stockedPastry = default; BatchStocking stocking = default;
		s.BatchStocked += (p, q, st) => { stockedPastry = p; stocking = st; };
		Click(s.OvenScreen, s.OvenScreen.SlotRect(gs.DayOven.Slots.ToList().IndexOf(slot)).GetCenter());
		t.That(stockedPastry == ItemId.Croissant && stocking.Added == 4 && stocking.Replaced == 0, "prep: the pulled batch adds four croissants to the free room");
		t.That(gs.Plan.GetStock(ItemId.Croissant) == 8 && gs.Plan.TotalStock == 12 && gs.PastryQuality.CountOf(ItemId.Croissant) == 8, "prep: the case now holds 8 croissants (12/12)");
		double q = gs.PastryQuality.QualityOf(ItemId.Croissant);
		t.That(q >= 87 && q <= 88, $"prep: stock quality blends four plain (75) and four perfect (about 100) = {q:F1}");
		t.That(s.IsComplete && s.Order.TitleText.StartsWith("Batch quality") && s.Order.ServeText == "Done", $"prep: the Order tab shows the batch quality ('{s.Order.TitleText}')");
		t.That(prep.BakeStatusText.StartsWith("+4 Q"), $"prep: the Bake row reports the batch ('{prep.BakeStatusText}')");
		s.Serve();
		t.That(!prep.BakingOpen && center.Visible, "prep: Done closes the shell and brings the Prep panel back");
		prep.Tick(0.1);
		t.That(!IsInstanceValid(s), "prep: the closed shell is freed");
		t.That(prep.BakeStatusText.Length > 0, "prep: the status row has text");

		// A full case with none of that pastry cannot take a batch.
		prep.AdjustPastry(ItemId.Muffin, 4);
		t.That(gs.Plan.TotalStock == 12, "prep: the case is full again");
		gs.Plan.TrySetStock(ItemId.Muffin, 0);
		gs.Plan.TrySetStock(ItemId.Croissant, 12);
		StockPlanner.Sync(gs.Plan, gs.PastryQuality);
		prep.CycleBake(1); // Muffin: no stock and no room
		prep.Tick(0.1);
		prep.StartBatch();
		t.That(!prep.BakingOpen, "prep: Bake does nothing when the case is full and has none of that pastry");

		// Leaving the shell with a batch in the oven: it keeps baking in Prep and again during the day.
		prep.CycleBake(-1);
		prep.StartBatch();
		s = prep.ActiveSession;
		t.That(s != null, "prep: a second batch can be started");
		if (s != null) { s.Cancel(); }
		t.That(!prep.BakingOpen && center.Visible, "prep: Leave closes the shell");
		prep.Tick(0.1);
		prep.Free();
		gs.NewGame();
	}

	// ---------------------------------------------------------------- resets

	private static void Resets(SmokeCheck t, GameState gs)
	{
		gs.NewGame();
		gs.SetRelaxed(false);
		var day1 = gs.DayOven;
		t.That(day1 != null && gs.PastryQuality != null && gs.OwnedUpgrades.Count == 0, "reset: NewGame gives an oven, a stock record and no upgrades");
		t.That(gs.CurrentDifficulty().Week == 0 && !gs.CurrentDifficulty().Relaxed, "difficulty: day 1 is week 0, not relaxed");
		double baseWidth = gs.DayOven.GoldenBand.Width;
		gs.SetUpgrade(StationUpgrade.OvenLight, true);
		t.That(gs.OwnedUpgrades.Contains(StationUpgrade.OvenLight) && gs.DayOven.GoldenBand.Width > baseWidth, "difficulty: the Oven light upgrade widens the (rebuilt) oven's golden band");
		gs.SetRelaxed(true);
		t.That(gs.CurrentDifficulty().Relaxed && gs.DayOven.GoldenBand.Width > baseWidth * 1.25 + 1e-9, "difficulty: Relaxed widens it further");

		gs.DayOven.Insert(0, ItemId.Muffin, 80);
		gs.PastryQuality.AddBatch(ItemId.Muffin, 4, 100);
		var oven = gs.DayOven; var quality = gs.PastryQuality;
		gs.AdvanceDay();
		t.That(!ReferenceEquals(gs.DayOven, oven) && gs.DayOven.Slots.All(x => x == null) && gs.DayOven.Waiting.Count == 0, "reset: AdvanceDay gives a fresh, empty oven");
		t.That(!ReferenceEquals(gs.PastryQuality, quality) && gs.PastryQuality.QualityOf(ItemId.Muffin) == PastryStock.DefaultStockQuality, "reset: AdvanceDay resets the stock quality record");
		t.That(PastryRecipes.Pastries.All(p => gs.PastryQuality.CountOf(p) == gs.Plan.GetStock(p)), "reset: quality counts match the new day's plan");
		t.That(gs.OwnedUpgrades.Contains(StationUpgrade.OvenLight) && gs.RelaxedMode, "reset: upgrades and Relaxed are kept across days");
		t.That(gs.DayOven.GoldenBand.Width > baseWidth, "reset: the new day's oven follows the upgrade");
		for (int i = 0; i < 6; i++) gs.AdvanceDay();
		t.That(gs.Day == 8 && gs.CurrentDifficulty().Week == 1, "difficulty: day 8 is week 1");
		gs.NewGame();
		t.That(gs.OwnedUpgrades.Count == 0 && gs.RelaxedMode && gs.Day == 1, "reset: NewGame drops upgrades but keeps the Relaxed setting");
		gs.SetRelaxed(false);
		t.That(!gs.RelaxedMode && gs.CurrentDifficulty().Week == 0, "reset: Relaxed can be turned off again");

		// Toggling Relaxed / an upgrade keeps a baking batch and its progress.
		gs.DayOven.Insert(2, ItemId.Cake, 70, 9);
		gs.DayOven.Slots[2].Elapsed = 12;
		gs.DayOven.Enqueue(ItemId.Muffin, 55, 3);
		double bandBefore = gs.DayOven.GoldenBand.Width;
		gs.SetRelaxed(true);
		var kept = gs.DayOven.Slots[2];
		t.That(kept != null && kept.Pastry == ItemId.Cake && kept.OrderId == 9 && Math.Abs(kept.Elapsed - 12) < 1e-9 && gs.DayOven.Waiting.Count == 1, "relaxed: toggling keeps the batter in the oven with its progress");
		t.That(gs.DayOven.GoldenBand.Width > bandBefore, "relaxed: ...and the baking oven's band now follows");
		gs.SetRelaxed(false);
	}

	// ---------------------------------------------------------------- scripted players

	private static bool IsInstanceValid(GodotObject o) => GodotObject.IsInstanceValid(o);

	private static void Step(StationSession s) => s.Shell._Process(Dt);
	private static void Steps(StationSession s, double seconds) { for (double x = 0; x < seconds - 1e-9; x += Dt) Step(s); }

	/// <summary>Plays the coffee steps of the session's drink perfectly (the same scripts as CoffeeStationSmoke).</summary>
	private static void PerfectCoffee(SmokeCheck t, StationSession s, string label)
	{
		var run = s.CoffeeRun;
		var esp = s.Espresso;
		var milk = s.Milk;
		s.Shell.SelectTab(StationShell.Tab.Espresso);
		esp.HoldPressed();
		for (int i = 0; i < 2000 && run.Grind.Grams < 17.95; i++) Step(s);
		esp.HoldReleased();
		Step(s);
		esp.HoldPressed();
		for (int i = 0; i < 600 && run.Tamp.Pressure < 0.71; i++) { esp.SetSteer(-run.Tamp.Bubble.X / 2, -run.Tamp.Bubble.Y / 2); Step(s); }
		esp.HoldReleased();
		Step(s);
		Steps(s, EspressoStation.PullLockSeconds + 0.1);
		esp.HoldPressed();
		Step(s);
		double mid = (run.Shot.Window.Min + run.Shot.Window.Max) / 2;
		while (run.Shot.Elapsed < mid) Step(s);
		esp.HoldPressed();
		Step(s);
		if (!run.Steps.Contains(StepId.Steam)) return;

		s.Tick(0);
		t.That(s.Shell.Tabs.HasAlert(StationShell.Tab.Milk), $"{label}: after the espresso the Milk tab alerts");
		s.Shell.SelectTab(StationShell.Tab.Milk);
		s.Tick(0);
		t.That(!s.Shell.Tabs.HasAlert(StationShell.Tab.Milk), $"{label}: the alert clears once Milk is open");
		milk.HoldPressed();
		for (int i = 0; i < 2000 && run.Steam.FoamCm < 1.0; i++) { milk.SetPointer(new Vector2(60, milk.TipPixelY(0.1))); Step(s); }
		for (int i = 0; i < 2000 && run.Steam.TempC < 60; i++) { milk.SetPointer(new Vector2(60, milk.TipPixelY(0.5))); Step(s); }
		milk.HoldReleased();
		Step(s);
		milk.HoldPressed();
		var ghost = run.Pour.Ghost;
		for (int i = 0; i < 400 && !run.IsDone; i++)
		{
			milk.SetPointer(milk.UnitToPx(ghost[Math.Min(ghost.Count - 1, i * ghost.Count / 300)]));
			Step(s);
		}
	}

	private static void SloppyEspresso(StationSession s)
	{
		var esp = s.Espresso;
		esp.HoldPressed();
		Steps(s, 14);        // over-grind
		esp.HoldReleased();
		esp.HoldPressed();
		Steps(s, 0.2);       // barely tamped
		esp.HoldReleased();
		Steps(s, 0.8);
		esp.HoldPressed();   // start the shot
		Steps(s, 2);
		esp.HoldPressed();   // stop far too early
		Step(s);
	}

	// Bakery helpers (same moves as BakeryStationSmoke).
	private static void Frame(BakeryStationBase s) => s.Tick(Dt);

	private static void Drag(BakeryStationBase s, Vector2 from, Vector2 to)
	{
		s.SetDown(false); s.SetPointer(from); Frame(s);
		s.SetDown(true); Frame(s);
		s.SetPointer(to); Frame(s);
		s.SetDown(false); Frame(s);
	}

	private static void Click(BakeryStationBase s, Vector2 at)
	{
		s.SetDown(false); s.SetPointer(at); Frame(s);
		s.SetDown(true); Frame(s);
		s.SetDown(false); Frame(s);
	}

	private static void AddAll(MixStation m, IEnumerable<Ingredient> list)
	{
		foreach (var i in list) Drag(m, m.ShelfRect(i).GetCenter(), m.BowlRect.GetCenter());
	}

	private static void Stir(MixStation m, double circles, double rx = 28, double ry = 8)
	{
		var c = m.StirCentre;
		m.SetDown(false);
		for (double a = 0; a < circles * Math.PI * 2; a += 0.15)
		{
			m.SetPointer(c + new Vector2((float)(Math.Cos(a) * rx), (float)(Math.Sin(a) * ry)));
			Frame(m);
		}
	}
}
