using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>Checks for WP-N: Mix, Oven and Top screens, scripted perfect and sloppy muffin runs through all three.</summary>
public class BakeryStationSmoke : ISmokeSuite
{
	public string Name => "BakeryStation";

	private const double Dt = 0.016;

	public void Run(SmokeCheck t)
	{
		StationArt.RegisterAll();
		ArtChecks(t);
		MixChecks(t);
		OvenChecks(t);
		TopChecks(t);
		HudChecks(t);
		double perfect = OrderRun(t, true);
		double sloppy = OrderRun(t, false);
		t.That(perfect >= 90, $"perfect muffin run (Mix -> Oven -> Top) scores >= 90 (got {perfect:F1})");
		t.That(sloppy < 70, $"sloppy muffin run scores < 70 (got {sloppy:F1})");
	}

	// --- scene and shell helpers -----------------------------------------------------------------------------------------
	private sealed class Rig
	{
		public StationShell Shell; public MixStation Mix; public OvenStation OvenScreen; public TopStation Top; public Oven Oven;
		public void Free() => Shell.Free(); // immediate free: the synchronous smoke never reaches QueueFree
	}

	private static Rig NewRig(SmokeCheck t, Difficulty d = null)
	{
		var rig = new Rig
		{
			Shell = ResourceLoader.Load<PackedScene>("res://scenes/stations/StationShell.tscn").Instantiate<StationShell>(),
			Mix = ResourceLoader.Load<PackedScene>("res://scenes/stations/bakery/MixStation.tscn").Instantiate<MixStation>(),
			OvenScreen = ResourceLoader.Load<PackedScene>("res://scenes/stations/bakery/OvenStation.tscn").Instantiate<OvenStation>(),
			Top = ResourceLoader.Load<PackedScene>("res://scenes/stations/bakery/TopStation.tscn").Instantiate<TopStation>(),
			Oven = new Oven(d ?? Difficulty.Default),
		};
		t.Root.AddChild(rig.Shell);
		rig.Shell.AddScreen(StationShell.Tab.Mix, rig.Mix);
		rig.Shell.AddScreen(StationShell.Tab.Oven, rig.OvenScreen);
		rig.Shell.AddScreen(StationShell.Tab.Top, rig.Top);
		rig.OvenScreen.Setup(rig.Oven);
		foreach (var s in new BakeryStationBase[] { rig.Mix, rig.OvenScreen, rig.Top }) s.ScriptedInput = true;
		return rig;
	}

	/// <summary>What the host (WP-O) does every frame: tick the shared oven, then every screen (shell._Process does the second part).</summary>
	private static void Host(Rig r, double seconds)
	{
		for (double s = 0; s < seconds; s += 0.25)
		{
			r.Oven.Tick(0.25);
			r.Mix.Tick(0.25); r.OvenScreen.Tick(0.25); r.Top.Tick(0.25);
		}
	}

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

	private static Vector2 Mid(Rect2 r) => r.GetCenter();

	private static void AddAll(MixStation m, IEnumerable<Ingredient> list)
	{
		foreach (var i in list) Drag(m, Mid(m.ShelfRect(i)), Mid(m.BowlRect));
	}

	private static void Stir(MixStation m, double circles, double rx = 28, double ry = 8)
	{
		var c = m.StirCentre;
		double step = 0.15;
		m.SetDown(false);
		for (double a = 0; a < circles * Math.PI * 2; a += step)
		{
			m.SetPointer(c + new Vector2((float)(Math.Cos(a) * rx), (float)(Math.Sin(a) * ry)));
			Frame(m);
		}
	}

	private static string ExpectedBowlKey(MixModel m) => m.Added.Count == 0 ? StationArtKeys.PartMixBowlW104Empty : m.Bowl switch
	{
		BowlState.Dry => StationArtKeys.PartMixBowlW104Dry,
		BowlState.Streaky => StationArtKeys.PartMixBowlW104Streaky,
		BowlState.Smooth => StationArtKeys.PartMixBowlW104Smooth,
		_ => StationArtKeys.PartMixBowlW104Tough,
	};

	// --- checks ----------------------------------------------------------------------------------------------------------
	private static void ArtChecks(SmokeCheck t)
	{
		bool all = true;
		foreach (var p in PastryRecipes.Pastries)
			foreach (var st in new[] { "raw", "under", "golden", "burnt", "topped" })
				all &= ArtCatalog.HasArt(BakeryStationBase.PastryKey(p, st));
		t.That(all, "every pastry stage sprite key used by the bakery screens has real art");
		bool ing = Enum.GetValues<Ingredient>().All(i => ArtCatalog.HasArt(BakeryStationBase.IngredientKey(i)));
		t.That(ing, "all nine ingredient sprite keys have real art");
	}

	private static void MixChecks(SmokeCheck t)
	{
		var rig = NewRig(t);
		var mix = new MixModel(Difficulty.Default, ItemId.Muffin);
		var mixed = new List<(ItemId, double)>();
		var finished = new List<IReadOnlyList<StationStepScore>>();
		rig.Mix.Mixed += (p, s) => mixed.Add((p, s));
		rig.Mix.Finished += f => finished.Add(f);
		rig.Mix.Setup(mix);

		// Inactive screens ignore input (station_hold includes the left mouse button).
		Drag(rig.Mix, Mid(rig.Mix.ShelfRect(Ingredient.Flour)), Mid(rig.Mix.BowlRect));
		t.That(mix.Added.Count == 0 && !rig.Mix.IsActive, "an inactive Mix screen does not react to pointer input");
		rig.Shell.SelectTab(StationShell.Tab.Mix);
		t.That(rig.Mix.IsActive, "Mix is active after SelectTab(Mix)");
		// Dropping a refused ingredient starts a bounce; grabbing another one must cancel that bounce tween.
		var offBowl = new Vector2(150, 20);
		rig.Mix.SetDown(false); rig.Mix.SetPointer(Mid(rig.Mix.ShelfRect(Ingredient.Flour))); Frame(rig.Mix);
		rig.Mix.SetDown(true); Frame(rig.Mix);
		rig.Mix.SetPointer(offBowl); Frame(rig.Mix);
		rig.Mix.SetDown(false); Frame(rig.Mix);
		t.That(rig.Mix.BounceRunning, "a refused drop starts the bounce tween");
		rig.Mix.SetPointer(Mid(rig.Mix.ShelfRect(Ingredient.Egg))); Frame(rig.Mix);
		rig.Mix.SetDown(true); Frame(rig.Mix);
		t.That(rig.Mix.IsDragging && !rig.Mix.BounceRunning, "starting a new drag kills the running bounce tween");
		rig.Mix.SetDown(false); Frame(rig.Mix);
		rig.Mix.SetPointer(offBowl); Frame(rig.Mix);
		rig.Mix.Setup(new MixModel(Difficulty.Default, ItemId.Muffin)); // reset after the experiment
		mix = rig.Mix.Model;
		t.That(rig.Mix.BowlKey == StationArtKeys.PartMixBowlW104Empty, "empty bowl at the start");
		t.That(rig.Mix.Meter.Visible == false, "stir meter hidden until every ingredient is in");

		// Wrong and duplicate ingredients bounce home; no penalty; the drag ends.
		Drag(rig.Mix, Mid(rig.Mix.ShelfRect(Ingredient.Cinnamon)), Mid(rig.Mix.BowlRect));
		t.That(mix.Added.Count == 0 && !rig.Mix.IsDragging && rig.Mix.AddedSpriteCount == 0, "a wrong ingredient bounces home (nothing added)");
		Drag(rig.Mix, Mid(rig.Mix.ShelfRect(Ingredient.Flour)), new Vector2(20, 150)); // released outside the bowl
		t.That(mix.Added.Count == 0 && !rig.Mix.IsDragging, "dropping an ingredient outside the bowl bounces it home");
		t.That(rig.Mix.PipShown(Ingredient.Flour) && !rig.Mix.PipShown(Ingredient.Cinnamon), "hint pips mark needed ingredients only");
		Drag(rig.Mix, Mid(rig.Mix.ShelfRect(Ingredient.Flour)), Mid(rig.Mix.BowlRect));
		t.That(mix.Added.Count == 1 && rig.Mix.AddedSpriteCount == 1, "a correct ingredient is added and lined up on the counter");
		t.That(!rig.Mix.PipShown(Ingredient.Flour), "an added ingredient loses its pip");
		Drag(rig.Mix, Mid(rig.Mix.ShelfRect(Ingredient.Flour)), Mid(rig.Mix.BowlRect));
		t.That(mix.Added.Count == 1, "a duplicate ingredient bounces home");
		t.That(rig.Mix.BowlKey == ExpectedBowlKey(mix), "bowl sprite shows a started (dry) bowl once something is in");
		t.That(rig.Mix.ShellInstruction() == "Drag the lit ingredients in", "instruction while adding ingredients");

		AddAll(rig.Mix, new[] { Ingredient.Egg, Ingredient.Butter, Ingredient.Sugar, Ingredient.Milk });
		t.That(!mix.IsReady && rig.Mix.AddedSpriteCount == 5, "five of six muffin ingredients: not ready");
		t.That(!rig.Mix.DoneButtonVisible(), "Done is hidden until ready");
		AddAll(rig.Mix, new[] { Ingredient.Berries });
		t.That(mix.IsReady && rig.Mix.AddedSpriteCount == 6, "all six muffin ingredients in: ready");
		t.That(rig.Mix.Meter.Visible && rig.Mix.DoneButtonVisible(), "meter and Done appear when ready");
		t.That(rig.Mix.ShellInstruction() == "Stir round the ring, then Done", "instruction while stirring");
		rig.Mix.Done();
		t.That(mixed.Count == 0 && finished.Count == 0, "Done before any stirring does nothing");

		// Stir: the bowl sprite follows the meter through Dry -> Streaky -> Smooth -> Tough.
		var seen = new List<string>();
		bool follows = true;
		var c = rig.Mix.StirCentre;
		for (int circle = 0; circle < 20; circle++)
		{
			for (double a = 0; a < Math.PI * 2; a += 0.15)
			{
				rig.Mix.SetPointer(c + new Vector2((float)(Math.Cos(a) * 28), (float)(Math.Sin(a) * 8)));
				Frame(rig.Mix);
				follows &= rig.Mix.BowlKey == ExpectedBowlKey(mix);
				if (seen.Count == 0 || seen[^1] != rig.Mix.BowlKey) seen.Add(rig.Mix.BowlKey);
			}
		}
		t.That(follows, "bowl sprite state equals the model's bowl state after every frame of stirring");
		t.That(seen.Contains(StationArtKeys.PartMixBowlW104Streaky) && seen.Contains(StationArtKeys.PartMixBowlW104Smooth) && seen.Contains(StationArtKeys.PartMixBowlW104Tough),
			$"stirring walks through streaky, smooth and tough bowls (saw {seen.Count} states)");
		t.That(mix.Bowl == BowlState.Tough && mix.FullCircles >= 15, $"20 laps round the ring end tough (circles {mix.FullCircles}, value {mix.Value:F2})");
		t.That(Math.Abs(rig.Mix.Meter.Value - mix.Value) < 1e-9, "stir meter value equals the model value");
		rig.Mix.Done();
		t.That(rig.Mix.IsFinished && mixed.Count == 1 && finished.Count == 1, "Done raises Mixed and Finished once");
		t.That(mixed[0].Item1 == ItemId.Muffin && mixed[0].Item2 <= MixModel.ToughMaxScore, $"Mixed carries the pastry and the (tough, capped) score {mixed[0].Item2:F0}");
		t.That(finished[0].Count == 1 && finished[0][0].Step == "Mix" && Math.Abs(finished[0][0].Score - mixed[0].Item2) < 1e-9, "Finished carries one StationStepScore for Mix");
		rig.Mix.Done();
		t.That(mixed.Count == 1, "a second Done is ignored");

		// A cookie bowl: Setup resets everything.
		rig.Mix.Setup(new MixModel(Difficulty.Default, ItemId.Cookie));
		t.That(!rig.Mix.IsFinished && rig.Mix.AddedSpriteCount == 0 && rig.Mix.BowlKey == StationArtKeys.PartMixBowlW104Empty, "Setup with a new model resets the screen");
		t.That(rig.Mix.PipShown(Ingredient.Choc) && !rig.Mix.PipShown(Ingredient.Berries), "pips follow the new recipe");
		rig.Free();
	}

	private static void OvenChecks(SmokeCheck t)
	{
		var rig = NewRig(t);
		var oven = rig.Oven;
		var os = rig.OvenScreen;
		var pulled = new List<StepResult>();
		var finished = new List<IReadOnlyList<StationStepScore>>();
		oven.Pulled += (s, r) => pulled.Add(r);
		os.Finished += f => finished.Add(f);
		rig.Shell.SelectTab(StationShell.Tab.Oven);
		t.That(os.WaitingKey(0) == null && !os.SlotShown(0) && !os.MoreShown, "empty oven shows nothing in slots or waiting");

		oven.Enqueue(ItemId.Muffin, 80);
		oven.Enqueue(ItemId.Croissant, 90);
		oven.Enqueue(ItemId.Cookie, 70);
		oven.Enqueue(ItemId.Cake, 60);
		Frame(os);
		t.That(os.WaitingKey(0) == "pastries__muffin_raw" && os.WaitingKey(1) == "pastries__croissant_raw", "waiting batters appear as raw sprites at the waiting anchors");
		t.That(os.MoreShown && os.MoreText == "+2", "more than two waiting shows a +N counter");

		// Drag the muffin to slot 1.
		Drag(os, Mid(os.WaitingRect(0)), Mid(os.SlotRect(1)));
		t.That(oven.Slots[1] != null && oven.Slots[1].Pastry == ItemId.Muffin && oven.Waiting.Count == 3, "dragging a waiting batter into a slot starts baking it");
		t.That(os.SlotShown(1) && os.SlotKey(1) == "pastries__muffin_raw", "the slot sprite shows the raw muffin");
		// Dropping on an occupied slot is refused.
		Drag(os, Mid(os.WaitingRect(0)), Mid(os.SlotRect(1)));
		t.That(oven.Waiting.Count == 3 && !os.IsDragging, "dropping on an occupied slot is refused and the batter stays waiting");
		// A plain click inserts into the first free slot.
		Click(os, Mid(os.WaitingRect(0)));
		t.That(oven.Slots[0] != null && oven.Slots[0].Pastry == ItemId.Croissant, "clicking a waiting batter uses the first free slot");
		Click(os, Mid(os.WaitingRect(0)));
		Click(os, Mid(os.WaitingRect(0)));
		t.That(oven.Waiting.Count == 1 && oven.Slots.All(s => s != null), "all three slots can be filled from the queue");
		Click(os, Mid(os.WaitingRect(0)));
		t.That(oven.Waiting.Count == 1, "no free slot: the click leaves the batter waiting");

		// The host ticks the oven while the Mix tab is current; the Oven screen is hidden and animates anyway.
		double f0 = oven.Slots[1].Fraction;
		string key0 = os.SlotKey(1);
		rig.Shell.SelectTab(StationShell.Tab.Mix);
		Host(rig, 40);
		t.That(oven.Slots[1].Fraction > f0 + 0.3, $"the oven advanced while the Mix tab was active ({f0:F2} -> {oven.Slots[1].Fraction:F2})");
		t.That(os.SlotKey(1) != key0, $"the hidden Oven screen's sprite followed the stage ({key0} -> {os.SlotKey(1)})");
		t.That(Math.Abs(os.TimerOf(1).Progress - oven.Slots[1].Fraction) < 1e-9, "ring timer shows the slot fraction");
		t.That(Math.Abs(os.TimerOf(1).GreenFrom - oven.GoldenBand.Min) < 1e-9 && Math.Abs(os.TimerOf(1).BurntFrom - Oven.BurntFrom) < 1e-9, "ring timer green and burnt marks come from the oven");
		// Pointer input while inactive does nothing.
		Click(os, Mid(os.SlotRect(1)));
		t.That(oven.Slots[1] != null && pulled.Count == 0, "a click while the Oven tab is hidden does not pull");

		rig.Shell.SelectTab(StationShell.Tab.Oven);
		Click(os, Mid(os.SlotRect(1)));
		t.That(oven.Slots[1] == null && pulled.Count == 1, "clicking a slot pulls it (Pulled raised)");
		t.That(finished.Count == 0, "OvenStation never raises Finished (results come from oven.Pulled only)");
		t.That(os.RackCount == 1 && os.RackShown(0) && os.RackKey(0).StartsWith("pastries__muffin_"), "the pulled muffin lands on the cooling rack");
		Click(os, Mid(os.SlotRect(1)));
		t.That(pulled.Count == 1, "clicking an empty slot is harmless");
		for (int i = 0; i < 6; i++) { Click(os, Mid(os.SlotRect(i % 3))); oven.Insert(i % 3, ItemId.Cookie, 50); Click(os, Mid(os.SlotRect(i % 3))); }
		t.That(os.RackCount == 4, "the rack keeps the last four pulled items");

		// The screen drops its oven subscription when freed.
		rig.Free();
		bool ok = true;
		try { oven.Insert(0, ItemId.Cookie, 50); oven.Pull(0, out _); } catch (Exception) { ok = false; }
		t.That(ok, "freeing the screen unsubscribes it from the shared oven (no callbacks into freed nodes)");
	}

	private static void TopChecks(SmokeCheck t)
	{
		// Muffin drizzle: perfect trace of the model's own ghost.
		var rig = NewRig(t);
		var topping = new ToppingModel(Difficulty.Default, ItemId.Muffin, ToppingKind.Drizzle, new Random(3));
		var finished = new List<IReadOnlyList<StationStepScore>>();
		rig.Top.Finished += f => finished.Add(f);
		rig.Top.Setup(topping, ItemId.Muffin);
		rig.Shell.SelectTab(StationShell.Tab.Top);
		t.That(rig.Top.HeroIsMuffinArt && rig.Top.HeroSize == new Vector2(70, 66), "muffin uses the 70x66 hero art");
		t.That(rig.Top.Overlay.HintShown, "a hint arrow points at the needed tool");
		t.That(rig.Top.GhostCount == topping.Ghost.Count, "the dotted guide is the model's ghost path");
		// Without the icing, holding and moving does nothing.
		var ghost = topping.Ghost;
		rig.Top.SetPointer(rig.Top.ToScreen(ghost[0])); rig.Top.SetDown(true);
		foreach (var g in ghost) { rig.Top.SetPointer(rig.Top.ToScreen(g)); Frame(rig.Top); }
		rig.Top.SetDown(false); Frame(rig.Top);
		t.That(rig.Top.Trace.PlayerCount == 0, "drizzling without picking the icing draws nothing");
		Click(rig.Top, Mid(rig.Top.ToolRect("icing")));
		t.That(rig.Top.SelectedTool == 0 && rig.Top.HeldShown && !rig.Top.Overlay.HintShown, "clicking the icing picks it up (held tool shown, hint gone)");
		rig.Top.SetPointer(new Vector2(150, 90)); Frame(rig.Top);
		t.That(rig.Top.HeldPosition == new Vector2(142, 68), $"the held tool follows the cursor (at {rig.Top.HeldPosition})");
		rig.Top.SetPointer(rig.Top.ToScreen(ghost[0])); Frame(rig.Top);
		rig.Top.SetDown(true); Frame(rig.Top);
		foreach (var g in ghost) { rig.Top.SetPointer(rig.Top.ToScreen(g)); Frame(rig.Top); }
		rig.Top.SetDown(false); Frame(rig.Top);
		t.That(rig.Top.Trace.PlayerCount > ghost.Count, "the player's line is drawn");
		rig.Top.Done();
		t.That(finished.Count == 1 && finished[0][0].Step == "Top" && finished[0][0].Score >= 95, $"tracing the ghost scores about 100 (got {finished.ElementAtOrDefault(0)?[0].Score:F1})");
		t.That(rig.Top.IsFinished && !rig.Top.HeroShown && rig.Top.PlatedCount == 1 && rig.Top.PlateKey(0) == "pastries__muffin_topped", "the finished muffin moves to the plate");
		rig.Free();

		// Croissant dust: hover.
		rig = NewRig(t);
		var dust = new ToppingModel(Difficulty.Default, ItemId.Croissant, ToppingKind.Dust, new Random(1));
		finished.Clear();
		rig.Top.Finished += f => finished.Add(f);
		rig.Top.Setup(dust, ItemId.Croissant);
		rig.Shell.SelectTab(StationShell.Tab.Top);
		t.That(!rig.Top.HeroIsMuffinArt && rig.Top.HeroSize == new Vector2(72, 56), $"croissant hero is the 18x14 sprite scaled x4 (got {rig.Top.HeroSize})");
		t.That(rig.Top.Meter.Visible, "the dust coverage meter is shown for dusting");
		rig.Top.SetPointer(Mid(rig.Top.HeroRect));
		for (int i = 0; i < 100; i++) Frame(rig.Top);
		t.That(dust.Coverage == 0, "hovering without the sifter adds no dust");
		Click(rig.Top, Mid(rig.Top.ToolRect("sifter")));
		rig.Top.SetPointer(new Vector2(20, 150));
		for (int i = 0; i < 100; i++) rig.Top.Tick(0.03);
		t.That(dust.Coverage == 0, "the sifter off the pastry adds no dust");
		rig.Top.SetPointer(Mid(rig.Top.HeroRect));
		for (int i = 0; i < 100; i++) rig.Top.Tick(0.03); // 3 s at 0.25/s = 0.75, inside the 0.60..0.85 band
		t.That(Math.Abs(dust.Coverage - 0.75) < 0.01 && Math.Abs(rig.Top.Meter.Value - dust.Coverage) < 1e-9, $"hovering the sifter adds dust ({dust.Coverage:F2}) and the meter follows");
		t.That(rig.Top.Overlay.DustDotsShown > 30, "sugar dots are drawn in proportion to coverage");
		rig.Top.Done();
		t.That(finished.Count == 1 && finished[0][0].Score >= 99, "dust inside the band scores 100");
		rig.Free();

		// Berries on a cake and streusel on a muffin: place markers.
		foreach (var (pastry, kind, tool) in new[] { (ItemId.Cake, ToppingKind.Berries, "berries"), (ItemId.Muffin, ToppingKind.Streusel, "streusel") })
		{
			rig = NewRig(t);
			var place = new ToppingModel(Difficulty.Default, pastry, kind, new Random(5));
			finished.Clear();
			rig.Top.Finished += f => finished.Add(f);
			rig.Top.Setup(place, pastry);
			rig.Shell.SelectTab(StationShell.Tab.Top);
			t.That(rig.Top.Overlay.SpotCount == place.Spots.Count, $"{kind}: a faint marker per spot");
			Click(rig.Top, rig.Top.ToScreen(place.Spots[0]));
			t.That(place.SpotsHit == 0 && place.ExtraClicks == 0, $"{kind}: clicking without the {tool} tool does nothing");
			Click(rig.Top, Mid(rig.Top.ToolRect(tool)));
			foreach (var s in place.Spots) Click(rig.Top, rig.Top.ToScreen(s));
			t.That(place.SpotsHit == place.Spots.Count && rig.Top.Overlay.HitCount == place.Spots.Count, $"{kind}: every marker hit is filled in");
			rig.Top.Done();
			t.That(finished.Count == 1 && finished[0][0].Score >= 99, $"{kind}: placing every spot scores 100");
			rig.Free();
		}
	}

	private static void HudChecks(SmokeCheck t)
	{
		var rig = NewRig(t);
		var mix = new MixModel(Difficulty.Default, ItemId.Cookie);
		rig.Mix.Setup(mix);
		rig.Shell.SelectTab(StationShell.Tab.Mix);
		t.That(rig.Shell.Steps.Count == 3 && rig.Shell.Steps.ActiveIndex == 0 && rig.Shell.Instructions.StepName == "Mix", "Mix sets a 3-step tracker with Mix active");
		var strip = StationShell.InstructionsRectFor(StationShell.Tab.Mix);
		string[] mixSentences = { "Drag the lit ingredients in", "Stir round the ring, then Done", "Mixed! Off to the oven" };
		t.That(mixSentences.All(s => s.Length <= 40), "every Mix sentence fits the compact 40-character strip");
		var done = new Rect2(rig.Mix.DoneButtonPosition(), new Vector2(52, 16));
		var meter = rig.Mix.Meter;
		t.That(!done.Intersects(new Rect2(meter.Position, meter.Size)) && done.End.Y <= strip.Position.Y, "Mix Done button clears the stir meter and the instruction strip");
		rig.Shell.SelectTab(StationShell.Tab.Oven);
		t.That(rig.Shell.Steps.ActiveIndex == 1 && rig.Shell.Instructions.StepName == "Bake", "Oven sets the Bake step");
		var topping = new ToppingModel(Difficulty.Default, ItemId.Cookie, ToppingKind.Drizzle, new Random(2));
		rig.Top.Setup(topping, ItemId.Cookie);
		rig.Shell.SelectTab(StationShell.Tab.Top);
		t.That(rig.Shell.Steps.ActiveIndex == 2 && rig.Shell.Instructions.StepName == "Top" && rig.Shell.Instructions.Sentence.Contains("icing"), "Top names the tool to pick");
		Click(rig.Top, Mid(rig.Top.ToolRect("icing")));
		t.That(rig.Shell.Instructions.Sentence.Contains("trace"), "Top explains the drizzle once the icing is held");
		var doneTop = new Rect2(rig.Top.DoneButtonPosition(), new Vector2(52, 16));
		var shellRects = new[] { new Rect2(2, 2, 84, 32), new Rect2(234, 2, 84, 12) };
		t.That(shellRects.All(r => !r.Intersects(doneTop)), "Top Done button clears the ticket and the step tracker");
		// Hero and held-tool parts are not covered by the HUD strip.
		var hero = new Rect2(rig.Top.HeroRect.Position, rig.Top.HeroRect.Size);
		t.That(hero.End.Y <= StationShell.InstructionsRectFor(StationShell.Tab.Top).Position.Y, "the hero pastry sits above the instruction strip");
		rig.Free();
	}

	/// <summary>One scripted muffin order through all three screens. Returns the OrderScore.</summary>
	private static double OrderRun(SmokeCheck t, bool perfect)
	{
		string label = perfect ? "perfect" : "sloppy";
		var rig = NewRig(t);
		var d = Difficulty.Default;
		var run = new BakeryOrderRun(ItemId.Muffin, d, new Random(11), ToppingKind.Drizzle);
		var results = new List<StepResult>();
		var finishedSteps = new List<string>();
		foreach (var s in new BakeryStationBase[] { rig.Mix, rig.OvenScreen, rig.Top }) s.Finished += f => finishedSteps.AddRange(f.Select(x => x.Step));
		double mixScore = -1;
		rig.Mix.Mixed += (p, s) => { mixScore = s; rig.Oven.Enqueue(p, s, orderId: 1); };
		rig.Oven.Pulled += (slot, r) => results.Add(r);
		rig.Mix.Setup(run.Mix);
		rig.Top.Setup(run.Topping, ItemId.Muffin);

		// Mix
		rig.Shell.SelectTab(StationShell.Tab.Mix);
		if (!perfect) AddAll(rig.Mix, new[] { Ingredient.Honey, Ingredient.Cinnamon }); // wrong ones first
		AddAll(rig.Mix, PastryRecipes.IngredientsFor(ItemId.Muffin));
		Stir(rig.Mix, perfect ? 11.2 : 2);
		if (!perfect) Stir(rig.Mix, 2); // tough luck: a couple more laps cannot rescue a barely stirred batter
		rig.Mix.Done();
		t.That(rig.Mix.IsFinished && mixScore >= 0, $"{label}: the mix finished (score {mixScore:F0})");
		if (perfect) t.That(mixScore >= 99, $"perfect: eleven even laps put the stir meter in the green (score {mixScore:F0})");
		results.Insert(0, StepResult.Of(StepId.Mix, mixScore));

		// Oven
		rig.Shell.SelectTab(StationShell.Tab.Oven);
		t.That(rig.Oven.Waiting.Count == 1 && rig.OvenScreen.WaitingKey(0) == "pastries__muffin_raw", $"{label}: the mixed batter waits at the oven");
		Click(rig.OvenScreen, Mid(rig.OvenScreen.WaitingRect(0)));
		t.That(rig.Oven.Slots[0] != null && rig.Oven.Slots[0].OrderId == 1 && Math.Abs(rig.Oven.Slots[0].Quality - mixScore) < 1e-9, $"{label}: the oven slot carries the order id and mix quality");
		rig.Shell.SelectTab(StationShell.Tab.Top); // look away while it bakes: the host keeps ticking the shared oven
		var slot = rig.Oven.Slots[0];
		double bakeTo = perfect ? 0.72 : 0.99; // golden vs burnt
		double tickFrom = slot.Elapsed;
		Host(rig, bakeTo * slot.Seconds - tickFrom);
		rig.Shell.SelectTab(StationShell.Tab.Oven);
		t.That(rig.OvenScreen.SlotKey(0) == (perfect ? "pastries__muffin_golden" : "pastries__muffin_burnt"), $"{label}: the slot shows a {(perfect ? "golden" : "burnt")} muffin");
		Click(rig.OvenScreen, Mid(rig.OvenScreen.SlotRect(0)));
		t.That(results.Count == 2, $"{label}: pulling the muffin reported a Bake result");
		double bake = results[1].Score;
		t.That(perfect ? bake >= 99 : bake <= 15, $"{label}: bake score {bake:F0}");

		// Top
		rig.Shell.SelectTab(StationShell.Tab.Top);
		var ghost = run.Topping.Ghost;
		if (perfect)
		{
			Click(rig.Top, Mid(rig.Top.ToolRect("icing")));
			rig.Top.SetPointer(rig.Top.ToScreen(ghost[0])); Frame(rig.Top);
			rig.Top.SetDown(true); Frame(rig.Top);
			foreach (var g in ghost) { rig.Top.SetPointer(rig.Top.ToScreen(g)); Frame(rig.Top); }
			rig.Top.SetDown(false); Frame(rig.Top);
		}
		else
		{
			Click(rig.Top, Mid(rig.Top.ToolRect("icing")));
			rig.Top.SetPointer(rig.Top.Target.Position + new Vector2(2, rig.Top.Target.Size.Y + 2)); Frame(rig.Top); // a wobbly straight line along the edge
			rig.Top.SetDown(true); Frame(rig.Top);
			for (int i = 0; i < 30; i++) { rig.Top.SetPointer(rig.Top.Target.Position + new Vector2(2 + i * 1.5f, rig.Top.Target.Size.Y + 2)); Frame(rig.Top); }
			rig.Top.SetDown(false); Frame(rig.Top);
		}
		rig.Top.Done();
		t.That(rig.Top.IsFinished, $"{label}: the topping finished");
		double top = run.Topping.Finish().Score;
		results.Add(StepResult.Of(StepId.Top, top));
		t.That(perfect ? top >= 95 : top < 50, $"{label}: top score {top:F0}");
		t.That(finishedSteps.SequenceEqual(new[] { "Mix", "Top" }), $"{label}: Finished events arrived Mix, Top; Bake comes from Pulled (got {string.Join(",", finishedSteps)})");

		double score = OrderScore.Compute(run.Steps, results);
		rig.Free();
		return score;
	}
}
