using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Checks for WP-M: the Espresso and Milk screens inside a StationShell, driven with scripted input (HoldPressed / SetSteer / SetPointer + Tick).
/// A perfect latte must score >= 90, a sloppy one < 70; the basket and stream sprites must change with the steps; drinks without a step skip it.
/// The smoke run is synchronous (no frames run), so nodes are freed immediately.
/// </summary>
public class CoffeeStationSmoke : ISmokeSuite
{
	private const double Dt = 1.0 / 60;

	public string Name => "CoffeeStation";

	private sealed class Rig
	{
		public StationShell Shell;
		public EspressoStation Esp;
		public MilkStation Milk;
		public List<StationStepScore> EspFinished, MilkFinished;
		public CoffeeOrderRun Run;

		public void Tick(double dt = Dt) { Esp.Tick(dt); Milk.Tick(dt); }
		public void Ticks(double seconds) { for (double t = 0; t < seconds - 1e-9; t += Dt) Tick(); }
	}

	public void Run(SmokeCheck t)
	{
		LoadChecks(t);
		PerfectLatte(t);
		SloppyLatte(t);
		EspressoSkipsMilk(t);
		MatchaWhisk(t);
		InputRules(t);
		StageVisuals(t);
		KeysOnlySteam(t);
		PullPausesOffTab(t);
		PatternLoop(t);
	}

	private static Rig Build(SmokeCheck t, ItemId drink, int seed = 1, PourPattern pattern = PourPattern.Blob)
	{
		var rig = new Rig();
		rig.Shell = ResourceLoader.Load<PackedScene>("res://scenes/stations/StationShell.tscn").Instantiate<StationShell>();
		t.Root.AddChild(rig.Shell);
		rig.Esp = ResourceLoader.Load<PackedScene>("res://scenes/stations/coffee/EspressoStation.tscn").Instantiate<EspressoStation>();
		rig.Milk = ResourceLoader.Load<PackedScene>("res://scenes/stations/coffee/MilkStation.tscn").Instantiate<MilkStation>();
		rig.Shell.AddScreen(StationShell.Tab.Espresso, rig.Esp);
		rig.Shell.AddScreen(StationShell.Tab.Milk, rig.Milk);
		rig.Run = new CoffeeOrderRun(drink, Difficulty.Default, new Random(seed), false, pattern);
		rig.EspFinished = new(); rig.MilkFinished = new();
		rig.Esp.Finished += r => rig.EspFinished.AddRange(r);
		rig.Milk.Finished += r => rig.MilkFinished.AddRange(r);
		rig.Esp.Setup(rig.Run);
		rig.Milk.Setup(rig.Run);
		return rig;
	}

	private static void Free(Rig rig)
	{
		rig.Shell.GetParent().RemoveChild(rig.Shell);
		rig.Shell.Free();
	}

	private static void LoadChecks(SmokeCheck t)
	{
		var esp = ResourceLoader.Load<PackedScene>("res://scenes/stations/coffee/EspressoStation.tscn")?.Instantiate<EspressoStation>();
		var milk = ResourceLoader.Load<PackedScene>("res://scenes/stations/coffee/MilkStation.tscn")?.Instantiate<MilkStation>();
		t.That(esp != null && milk != null, "both coffee scenes instantiate as their screen classes");
		t.That(esp is IStationScreen && milk is IStationScreen, "both screens implement IStationScreen");
		t.That(esp != null && esp.Size == new Vector2(320, 180), "Espresso screen is 320x180");
		bool throws = false;
		try { esp?.Setup(null); } catch (ArgumentNullException) { throws = true; }
		t.That(throws, "Setup(null) throws ArgumentNullException");
		esp?.Free(); milk?.Free();
	}

	private static void PerfectLatte(SmokeCheck t)
	{
		var r = Build(t, ItemId.Latte);
		var shell = r.Shell;
		shell.SelectTab(StationShell.Tab.Espresso);
		t.That(r.Esp.Stage == StepId.Grind && r.Milk.Stage == null, "latte starts on Grind (Espresso screen); Milk screen waits");
		t.That(shell.Instructions.StepName == "Grind" && shell.Steps.Count == 5 && shell.Steps.ActiveIndex == 0, "HUD shows the Grind step: tracker has 5 steps, index 0");
		t.That(r.Esp.BasketKey == StationArtKeys.PartEspressoBasketR30Empty, "Grind shows the empty basket");

		// Grind to 17.95 g.
		r.Esp.HoldPressed();
		for (int i = 0; i < 2000 && r.Run.Grind.Grams < 17.95; i++) r.Tick();
		t.That(r.Run.Grind.Holding, "holding the button grinds");
		r.Esp.HoldReleased();
		t.That(r.Run.Results.Count == 1 && r.Run.Results[0].Step == StepId.Grind && r.Run.Results[0].Score >= 95, $"grind scored in the green (got {Score(r.Run, StepId.Grind):F1})");
		t.That(r.Esp.Stage == StepId.Tamp && shell.Steps.ActiveIndex == 0, "Tamp follows Grind (tracker updates on the next tick)");
		r.Tick();
		t.That(shell.Instructions.StepName == "Tamp" && shell.Steps.ActiveIndex == 1, "HUD moves to Tamp");
		t.That(r.Esp.BasketKey == StationArtKeys.PartEspressoBasketR30Loose && r.Esp.TamperVisible, "Tamp shows the loose basket and the tamper");

		// Tamp: steer the bubble to the centre every frame, release at 0.71 pressure.
		r.Esp.HoldPressed();
		for (int i = 0; i < 600 && r.Run.Tamp.Pressure < 0.71; i++)
		{
			r.Esp.SetSteer(-r.Run.Tamp.Bubble.X / 2, -r.Run.Tamp.Bubble.Y / 2);
			r.Tick();
		}
		r.Esp.HoldReleased();
		double tamp = Score(r.Run, StepId.Tamp);
		t.That(tamp >= 90, $"centred tamp in the green scores >= 90 (got {tamp:F1})");
		t.That(r.Esp.BasketKey == StationArtKeys.PartEspressoBasketR30Tamped, "basket sprite swaps to __tamped after a good tamp");
		r.Tick();

		// Pull: the start click is ignored during the short lock, then start, stream goes Dark -> Tiger, stop in the window.
		r.Esp.HoldPressed();
		t.That(!r.Run.Shot.Running, "a click right after the tamp does not start the shot (lock)");
		r.Ticks(EspressoStation.PullLockSeconds + 0.1);
		r.Esp.HoldPressed();
		r.Tick();
		t.That(r.Run.Shot.Running && r.Esp.StreamVisible && r.Esp.StreamKey != null && r.Esp.StreamKey.StartsWith("stream__dark"), $"shot starts with the dark stream (key {r.Esp.StreamKey})");
		string firstCup = r.Esp.CupKey;
		while (r.Run.Shot.Elapsed < 10) r.Tick();
		t.That(r.Esp.StreamKey.StartsWith("stream__tiger"), $"stream switches to tiger after 8 s (key {r.Esp.StreamKey})");
		double mid = (r.Run.Shot.Window.Min + r.Run.Shot.Window.Max) / 2;
		while (r.Run.Shot.Elapsed < mid) r.Tick();
		t.That(r.Esp.CupKey != firstCup && r.Esp.CupKey == EspressoStation.CupKeyFor(r.Run.Shot.CupFill), "cup fill frame advances with the shot");
		r.Esp.HoldPressed();
		double pull = Score(r.Run, StepId.Pull);
		t.That(pull >= 95, $"stopping in the window scores >= 95 (got {pull:F1})");
		r.Tick();
		t.That(r.Esp.BasketKey == StationArtKeys.PartEspressoBasketR30Spent && !r.Esp.StreamVisible, "after the shot the basket is spent and the stream is gone");
		t.That(r.EspFinished.Count == 3 && r.EspFinished.Select(s => s.Step).SequenceEqual(new[] { "Grind", "Tamp", "Pull" }), "Espresso raised Finished with Grind, Tamp, Pull");
		t.That(r.Run.Current == StepId.Steam && r.MilkFinished.Count == 0, "the run moved on to Steam");

		// Milk: steam.
		shell.SelectTab(StationShell.Tab.Milk);
		t.That(r.Milk.Stage == StepId.Steam && shell.Instructions.StepName == "Steam" && shell.Steps.ActiveIndex == 3, "Milk screen takes over at Steam; HUD updated");
		r.Milk.HoldPressed();
		bool sawStretch = false;
		for (int i = 0; i < 2000 && r.Run.Steam.FoamCm < 1.0; i++)
		{
			r.Milk.SetPointer(new Vector2(60, r.Milk.TipPixelY(0.1)));
			r.Tick();
			sawStretch |= r.Run.Steam.State == SteamState.Stretch;
		}
		t.That(sawStretch && r.Milk.SteamPuffsActive, "near the surface the model stretches foam and the puffs show");
		for (int i = 0; i < 2000 && r.Run.Steam.TempC < 60; i++)
		{
			r.Milk.SetPointer(new Vector2(60, r.Milk.TipPixelY(0.5)));
			r.Tick();
		}
		r.Milk.HoldReleased();
		double steam = Score(r.Run, StepId.Steam);
		t.That(steam >= 90, $"foam 1 cm and 60 C scores >= 90 (got {steam:F1})");
		r.Tick();
		t.That(shell.Instructions.StepName == "Pour" && !r.Milk.SteamPuffsActive, "HUD moves to Pour; puffs stop");

		// Pour: trace the ghost, milk appears after half full.
		r.Milk.HoldPressed();
		var ghost = r.Run.Pour.Ghost;
		bool hiddenAtStart = true, shownLater = false;
		for (int i = 0; i < 400 && !r.Run.IsDone; i++)
		{
			r.Milk.SetPointer(r.Milk.UnitToPx(ghost[Math.Min(ghost.Count - 1, i * ghost.Count / 300)]));
			r.Tick();
			if (r.Run.Pour != null && r.Run.Pour.Fill < 0.45) hiddenAtStart &= !r.Milk.MilkTrailShown && r.Milk.TrailPointCount == 0;
			if (r.Run.Pour != null && r.Run.Pour.Fill > 0.55) shownLater |= r.Milk.MilkTrailShown && r.Milk.TrailPointCount > 0;
		}
		t.That(hiddenAtStart && shownLater, "pour: no milk drawn before 50% fill, trail shown after");
		t.That(r.Run.IsDone, "a full cup ends the pour");
		double pour = Score(r.Run, StepId.Pour);
		t.That(pour >= 90, $"tracing the ghost scores >= 90 (got {pour:F1})");
		double final = r.Run.FinalScore;
		t.That(final >= 90, $"perfect latte scores >= 90 (got {final:F1})");
		t.That(r.MilkFinished.Count == 2 && r.MilkFinished[0].Step == "Steam" && r.MilkFinished[1].Step == "Pour", "Milk raised Finished with Steam, Pour");
		t.That(r.Milk.CupKey == StationArtKeys.PartMilkCupTopR34Blob, "finished latte pour reveals the pattern art on the cup");
		t.That(r.EspFinished.Count == 3, "Espresso did not raise Finished a second time");
		Free(r);
	}

	private static void SloppyLatte(SmokeCheck t)
	{
		var r = Build(t, ItemId.Latte, 7);
		r.Shell.SelectTab(StationShell.Tab.Espresso);
		r.Esp.HoldPressed();
		r.Ticks(14);
		r.Esp.HoldReleased();
		t.That(Score(r.Run, StepId.Grind) < 40, $"overgrinding scores badly (got {Score(r.Run, StepId.Grind):F1})");
		r.Esp.HoldPressed();
		r.Ticks(0.2);
		r.Esp.HoldReleased();
		t.That(r.Esp.BasketKey == StationArtKeys.PartEspressoBasketR30Channel || r.Esp.BasketKey == StationArtKeys.PartEspressoBasketR30Uneven,
			$"a poor tamp swaps the basket to uneven/channel (key {r.Esp.BasketKey})");
		r.Ticks(0.8);
		r.Esp.HoldPressed();
		r.Ticks(2);
		r.Esp.HoldPressed();   // stop far too early
		t.That(Score(r.Run, StepId.Pull) == 0, "stopping before the tiger stage scores 0");
		r.Milk.HoldPressed();
		r.Ticks(1.5);
		r.Milk.HoldReleased();
		r.Milk.HoldPressed();
		for (int i = 0; i < 40; i++) { r.Milk.SetPointer(r.Milk.CupCentre + new Vector2(30, 30)); r.Tick(); }
		r.Milk.HoldReleased();
		t.That(r.Run.IsDone, "sloppy latte reaches the end through early releases");
		double final = r.Run.FinalScore;
		t.That(final < 70, $"sloppy latte scores < 70 (got {final:F1})");
		t.That(r.MilkFinished.Count == 2 && r.EspFinished.Count == 3, "both screens raised Finished for a sloppy run too");
		Free(r);
	}

	private static void EspressoSkipsMilk(SmokeCheck t)
	{
		var r = Build(t, ItemId.Espresso);
		t.That(r.Esp.HasWork && !r.Milk.HasWork, "Espresso drink: Espresso screen has work, Milk screen has none");
		t.That(!r.Run.Steps.Contains(StepId.Steam) && !r.Run.Steps.Contains(StepId.Pour), "Espresso skips the Steam and Pour steps");
		r.Shell.SelectTab(StationShell.Tab.Milk);
		t.That(r.Milk.Stage == null && r.Shell.Instructions.Sentence.Contains("No milk"), "Milk tab says there is no milk step");
		r.Milk.HoldPressed(); r.Milk.HoldReleased(); r.Tick();
		t.That(r.Run.Results.Count == 0, "input on a screen with no work changes nothing");
		r.Shell.SelectTab(StationShell.Tab.Espresso);
		r.Esp.HoldPressed();
		for (int i = 0; i < 2000 && r.Run.Grind.Grams < 17.95; i++) r.Tick();
		r.Esp.HoldReleased();
		r.Esp.HoldPressed();
		for (int i = 0; i < 600 && r.Run.Tamp.Pressure < 0.71; i++) { r.Esp.SetSteer(-r.Run.Tamp.Bubble.X / 2, -r.Run.Tamp.Bubble.Y / 2); r.Tick(); }
		r.Esp.HoldReleased();
		r.Ticks(0.8);
		r.Esp.HoldPressed();
		while (r.Run.Shot.Elapsed < 27.4) r.Tick();
		r.Esp.HoldPressed();
		t.That(r.Run.IsDone && r.EspFinished.Count == 3 && r.MilkFinished.Count == 0, "espresso finishes after Pull; Milk never finishes");
		t.That(r.Run.FinalScore >= 90, $"perfect espresso scores >= 90 (got {r.Run.FinalScore:F1})");
		r.Tick();
		t.That(r.Shell.Instructions.Sentence.Contains("Serve"), "Espresso screen tells the player to serve");
		Free(r);

		var cocoa = Build(t, ItemId.Cocoa);
		t.That(!cocoa.Esp.HasWork && cocoa.Milk.Stage == StepId.Steam, "Cocoa: no espresso work, Milk starts at Steam");
		cocoa.Shell.SelectTab(StationShell.Tab.Espresso);
		t.That(cocoa.Shell.Instructions.Sentence.Contains("No espresso"), "Espresso tab says there is no espresso step for cocoa");
		Free(cocoa);
	}

	private static void MatchaWhisk(SmokeCheck t)
	{
		var r = Build(t, ItemId.Matcha);
		r.Shell.SelectTab(StationShell.Tab.Milk);
		t.That(r.Milk.Stage == StepId.Whisk && r.Shell.Instructions.StepName == "Whisk", "Matcha starts at Whisk on the Milk screen");
		r.Milk.HoldPressed();
		double angle = 0;
		for (int i = 0; i < 4000 && r.Run.Whisk.Value < 0.62; i++)
		{
			angle += 0.2;
			r.Milk.SetPointer(r.Milk.CupCentre + new Vector2(Mathf.Cos((float)angle), Mathf.Sin((float)angle)) * MilkStation.WhiskRingRadiusPx);
			r.Tick();
		}
		t.That(r.Run.Whisk.FullCircles >= 7, $"stirring round the ring counts circles (got {r.Run.Whisk.FullCircles})");
		r.Milk.HoldPressed();
		double whisk = Score(r.Run, StepId.Whisk);
		t.That(whisk >= 90, $"whisk in the green scores >= 90 (got {whisk:F1})");
		t.That(r.Run.Current == StepId.Steam, "after the whisk the run goes on to Steam");
		Free(r);
	}

	private static void InputRules(SmokeCheck t)
	{
		var r = Build(t, ItemId.Latte);
		var press = new InputEventAction { Action = "station_hold", Pressed = true };
		var release = new InputEventAction { Action = "station_hold", Pressed = false };
		r.Esp._UnhandledInput(press);
		t.That(!r.Run.Grind.Holding, "hold events are ignored while the tab is not current");
		r.Shell.SelectTab(StationShell.Tab.Espresso);
		r.Esp._UnhandledInput(press);
		t.That(r.Run.Grind.Holding, "station_hold press starts the grind while the tab is current");
		r.Ticks(0.5);
		r.Shell.SelectTab(StationShell.Tab.Milk);
		t.That(!r.Run.Grind.Holding && r.Run.Results.Count == 0, "leaving the tab mid-grind lets go without finishing the step");
		r.Esp._UnhandledInput(release);
		t.That(r.Run.Results.Count == 0, "a release after leaving does nothing");
		r.Shell.SelectTab(StationShell.Tab.Espresso);
		r.Esp._UnhandledInput(release);
		t.That(r.Run.Results.Count == 0, "a release with no hold of ours (e.g. the tab click) does not finish a step");
		r.Esp._UnhandledInput(press);
		r.Ticks(1);
		r.Esp._UnhandledInput(release);
		t.That(r.Run.Results.Count == 1 && r.Run.Current == StepId.Tamp, "press then release through events finishes the Grind");
		// Leaving mid-tamp counts as letting go.
		r.Esp.HoldPressed();
		r.Ticks(0.5);
		r.Shell.SelectTab(StationShell.Tab.Milk);
		t.That(r.Run.Results.Count == 2 && r.Run.Current == StepId.Pull, "leaving mid-tamp ends the tamp");
		Free(r);
	}

	private static void StageVisuals(SmokeCheck t)
	{
		// Steam states on the pitcher: depth 0 is bubbly; the thermometer reads the model; mouse-less steering by arrows.
		var r = Build(t, ItemId.Cocoa);
		r.Shell.SelectTab(StationShell.Tab.Milk);
		r.Milk.HoldPressed();
		for (int i = 0; i < 30; i++) { r.Milk.SetPointer(new Vector2(60, r.Milk.TipPixelY(0))); r.Tick(); }
		t.That(r.Run.Steam.State == SteamState.Bubbly && r.Run.Steam.Depth < 0.05, "wand at the surface is bubbly");
		t.That(r.Shell.Instructions.Sentence.Contains("bubbles"), "HUD text follows the steam state");
		double before = r.Run.Steam.Depth;
		for (int i = 0; i < 30; i++) { r.Milk.SetSteer(0, 1); r.Tick(); }
		t.That(r.Run.Steam.Depth > before + 0.2, "the down arrow lowers the wand");
		r.Milk.HoldReleased();
		Free(r);

		// Pattern art keys.
		t.That(MilkStation.PatternKey(PourPattern.Heart) == StationArtKeys.PartMilkCupTopR34Heart && MilkStation.PatternKey(PourPattern.Rosetta) == StationArtKeys.PartMilkCupTopR34Rosetta, "pattern keys map to the cup art");
		t.That(EspressoStation.StreamKeyFor(StreamStage.Blonde, 2) == StationArtKeys.StreamBlonde2 && EspressoStation.BasketFor(TampQuality.Uneven) == StationArtKeys.PartEspressoBasketR30Uneven, "stream and basket key helpers");
	}

	/// <summary>Keys-only steaming through the real PollInput (Input.ActionPress), not the scripted hooks.</summary>
	private static void KeysOnlySteam(SmokeCheck t)
	{
		var r = Build(t, ItemId.Cocoa);
		r.Shell.SelectTab(StationShell.Tab.Milk);
		r.Milk.HoldPressed();
		Input.ActionPress("station_down");
		for (int i = 0; i < 20; i++) r.Tick();
		Input.ActionRelease("station_down");
		double parked = r.Run.Steam.Depth;
		t.That(parked > SteamModel.SteamStartDepth + 0.1, $"real down-arrow polling lowers the wand (depth {parked:F2})");
		for (int i = 0; i < 30; i++) r.Tick();
		t.That(Math.Abs(r.Run.Steam.Depth - parked) < 1e-9, "releasing the arrow keeps the wand depth (no jump to a stale pointer)");
		Input.ActionPress("station_up");
		for (int i = 0; i < 10; i++) r.Tick();
		Input.ActionRelease("station_up");
		double up = r.Run.Steam.Depth;
		for (int i = 0; i < 10; i++) r.Tick();
		t.That(up < parked && Math.Abs(r.Run.Steam.Depth - up) < 1e-9, "the up arrow raises the wand and it stays put on release");
		r.Milk.HoldReleased();
		Free(r);
	}

	private static void PullPausesOffTab(SmokeCheck t)
	{
		var r = Build(t, ItemId.Espresso);
		r.Shell.SelectTab(StationShell.Tab.Espresso);
		r.Esp.HoldPressed();
		r.Ticks(1);
		r.Esp.HoldReleased();                       // grind
		r.Esp.HoldPressed(); r.Ticks(0.5); r.Esp.HoldReleased();   // tamp
		r.Ticks(1);                                 // pull lock
		r.Esp.HoldPressed();
		t.That(r.Run.Shot != null && r.Run.Shot.Running, "the shot is running");
		r.Ticks(1);
		r.Shell.SelectTab(StationShell.Tab.Milk);
		double at = r.Run.Shot.Elapsed;
		r.Ticks(15);
		t.That(r.Run.Shot.Running && r.Run.Shot.Elapsed == at && !r.Run.Results.Has(StepId.Pull), "the shot pauses while the Espresso tab is not current (no auto-stop either)");
		r.Shell.SelectTab(StationShell.Tab.Espresso);
		r.Ticks(0.5);
		t.That(r.Run.Shot.Elapsed > at, "the shot carries on when you come back");
		Free(r);
	}

	/// <summary>Every pour pattern shows its own art on the cup after a good pour; a sloppy pour shows the blob.</summary>
	private static void PatternLoop(SmokeCheck t)
	{
		foreach (PourPattern p in Enum.GetValues(typeof(PourPattern)))
		{
			foreach (bool good in new[] { true, false })
			{
				var r = Build(t, ItemId.Latte, 3, p);
				r.Shell.SelectTab(StationShell.Tab.Milk);
				foreach (var step in new[] { StepId.Grind, StepId.Tamp, StepId.Pull, StepId.Steam }) r.Run.Submit(new StepResult(step, 95));
				r.Tick();
				var ghost = r.Run.Pour.Ghost;
				r.Milk.HoldPressed();
				for (int i = 0; i < 600 && !r.Run.IsDone; i++)
				{
					r.Milk.SetPointer(good ? r.Milk.UnitToPx(ghost[Math.Min(ghost.Count - 1, i * ghost.Count / 300)]) : r.Milk.CupCentre + new Vector2(25, 25));
					r.Tick();
				}
				double score = Score(r.Run, StepId.Pour);
				string want = good ? MilkStation.PatternKey(p) : StationArtKeys.PartMilkCupTopR34Blob;
				t.That(r.Run.IsDone && (good ? score >= 70 : score < 70) && r.Milk.CupKey == want, $"{p} {(good ? "good" : "sloppy")} pour (score {score:F0}) shows {want}");
				Free(r);
			}
		}
	}

	private static double Score(CoffeeOrderRun run, StepId step) => run.Results.FirstOrDefault(x => x.Step == step).Score;
}
