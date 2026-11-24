using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>Checks for WP-L: station shell, tabs, HUD panels, widgets, layout and art registration.</summary>
public class StationShellSmoke : ISmokeSuite
{
	public string Name => "StationShell";

	public void Run(SmokeCheck t)
	{
		StationArt.RegisterAll();
		ShellChecks(t);
		HudChecks(t);
		LayoutChecks(t);
		ArtChecks(t);
		WidgetChecks(t);
		InputChecks(t);
	}

	private static void ShellChecks(SmokeCheck t)
	{
		var scene = ResourceLoader.Load<PackedScene>("res://scenes/stations/StationShell.tscn");
		var shell = scene?.Instantiate<StationShell>();
		t.That(shell != null, "StationShell.tscn instantiates as StationShell");
		if (shell == null) return;
		t.Root.AddChild(shell);
		t.That(shell.Size == new Vector2(320, 180), $"shell is 320x180 (got {shell.Size})");
		t.That(shell.Current == StationShell.Tab.Order, "shell starts on the Order tab");

		var log = new List<string>();
		var espresso = new DummyStationScreen("espresso", log);
		var milk = new DummyStationScreen("milk", log);
		shell.AddScreen(StationShell.Tab.Espresso, espresso);
		shell.AddScreen(StationShell.Tab.Milk, milk);
		t.That(espresso.BindCount == 1 && milk.BindCount == 1, "Bind runs exactly once per AddScreen");
		bool nullThrown = false;
		try { shell.AddScreen(StationShell.Tab.Order, null); } catch (System.ArgumentNullException) { nullThrown = true; }
		t.That(nullThrown, "AddScreen(tab, null) throws ArgumentNullException");
		t.That(espresso.GetParent().GetParent() == shell.ScreenSlot, "screens live in the shell's screen slot");
		var bad = false;
		var notAScreen = new Control();
		try { shell.AddScreen(StationShell.Tab.Mix, notAScreen); } catch (System.ArgumentException) { bad = true; }
		notAScreen.Free(); // it was rejected, so nothing owns it
		t.That(bad, "AddScreen rejects a station tab Control that is not an IStationScreen");
		var order = new Control();
		shell.AddScreen(StationShell.Tab.Order, order);
		t.That(order.GetParent<Control>().Visible, "the Order slot accepts a plain Control and is visible at start");

		log.Clear();
		shell.SelectTab(StationShell.Tab.Espresso);
		shell.SelectTab(StationShell.Tab.Milk);
		t.That(string.Join(",", log) == "Enter:espresso,Exit:espresso,Enter:milk", $"tab switch runs Exit before Enter (log {string.Join(",", log)})");
		t.That(milk.GetParent<Control>().Visible && !espresso.GetParent<Control>().Visible, "only the current tab's screen is visible");
		t.That(shell.Background.Texture != null && shell.Background.Visible, "a station tab shows its background");
		log.Clear();
		shell.SelectTab(StationShell.Tab.Milk);
		shell.SelectTab((StationShell.Tab)99);
		t.That(log.Count == 0 && shell.Current == StationShell.Tab.Milk, "selecting the current or an invalid tab is a no-op");

		t.That(espresso.BindCount == 1 && milk.BindCount == 1, "Bind still ran exactly once after tab switches");
		int e0 = espresso.Ticks, m0 = milk.Ticks;
		shell._Process(0.016);
		t.That(espresso.Ticks == e0 + 1 && milk.Ticks == m0 + 1, "every screen is ticked, active or not");

		shell.Tabs.SetAlert(StationShell.Tab.Oven, true);
		t.That(shell.Tabs.HasAlert(StationShell.Tab.Oven), "SetAlert on shows the alert");
		shell.Tabs.SetAlert(StationShell.Tab.Oven, false);
		t.That(!shell.Tabs.HasAlert(StationShell.Tab.Oven), "SetAlert off hides the alert");
		shell.Tabs.SetEnabled(StationShell.Tab.Top, false);
		t.That(!shell.Tabs.IsEnabled(StationShell.Tab.Top) && shell.Tabs.IsEnabled(StationShell.Tab.Mix), "SetEnabled greys one tab only");
		shell.Tabs.SetAlert((StationShell.Tab)42, true); // out of range: ignored, must not throw

		log.Clear();
		shell.Tabs.Press(StationShell.Tab.Espresso);
		t.That(shell.Current == StationShell.Tab.Espresso && shell.Tabs.IsSelected(StationShell.Tab.Espresso) && !shell.Tabs.IsSelected(StationShell.Tab.Milk),
			"clicking a tab selects it and marks it pressed");
		shell.CycleTab(1);
		t.That(shell.Current == StationShell.Tab.Milk, "CycleTab(+1) goes to the next tab");
		shell.CycleTab(-1);
		shell.CycleTab(-1);
		t.That(shell.Current == StationShell.Tab.Order, "CycleTab(-1) goes back, wrapping at the ends");
		shell.SelectTab(StationShell.Tab.Oven);
		shell.CycleTab(1); // Top is disabled, so it wraps to Order
		t.That(shell.Current == StationShell.Tab.Order, "CycleTab skips disabled tabs");

		IReadOnlyList<StationStepScore> got = null;
		espresso.Finished += s => got = s;
		espresso.RaiseFinished();
		t.That(got is { Count: 1 } && got[0].Step == "Tamp" && got[0].Score == 80, "IStationScreen.Finished carries StationStepScore");

		t.That(StationShell.IntegerScaleFor(new Vector2(1280, 720)) == 4 && StationShell.IntegerScaleFor(new Vector2(1000, 700)) == 3
			&& StationShell.IntegerScaleFor(new Vector2(100, 50)) == 1, "IntegerScaleFor picks a whole-number scale (min 1)");
		// Removing and re-adding the shell keeps tab clicks working (TabPressed connects in _EnterTree).
		t.Root.RemoveChild(shell);
		t.Root.AddChild(shell);
		shell.SelectTab(StationShell.Tab.Order);
		shell.Tabs.Press(StationShell.Tab.Milk);
		t.That(shell.Current == StationShell.Tab.Milk, "tab clicks still work after the shell is removed and re-added");
		shell.Free();
	}

	private static void HudChecks(SmokeCheck t)
	{
		var shell = new StationShell();
		t.Root.AddChild(shell);
		shell.Ticket.Set("Juniper", ArtKeys.Latte, "Latte", "extra hot");
		t.That(shell.Ticket.Who == "Juniper" && shell.Ticket.Line1 == "Latte" && shell.Ticket.Line2 == "extra hot" && shell.Ticket.Icon != null
			&& shell.Ticket.Row1Text == "Juniper: Latte", "TicketPanel.Set fills who, icon and lines; row 1 reads 'Who: Line1'");
		shell.Ticket.Set("Milo", null, "", "");
		t.That(shell.Ticket.Icon == null, "TicketPanel accepts an empty icon key");
		shell.Steps.Set(new[] { "Grind", "Tamp", "Pull" }, 1);
		t.That(shell.Steps.Count == 3 && shell.Steps.ActiveIndex == 1 && shell.Steps.Visible, "StepTracker.Set shows three steps with the second active");
		shell.Steps.Set(new string[0], 0);
		t.That(!shell.Steps.Visible, "StepTracker hides when there are no steps");
		shell.Instructions.Set("Tamp", "Hold Space until the level is flat.", new[] { "Space", "Arrows" });
		t.That(shell.Instructions.StepName == "Tamp" && shell.Instructions.ChipCount == 2, "InstructionPanel.Set fills name, sentence and chips");
		shell.Instructions.Set("", "", null);

		// Compact instruction strip on Mix; normal elsewhere.
		shell.SelectTab(StationShell.Tab.Mix);
		t.That(shell.Instructions.Compact && shell.Instructions.Position == new Vector2(2, 146) && shell.Instructions.Size == new Vector2(316, 18),
			$"Mix tab uses the compact strip at y146, 316x18 (got {shell.Instructions.Position} {shell.Instructions.Size})");
		shell.SelectTab(StationShell.Tab.Milk);
		t.That(!shell.Instructions.Compact && shell.Instructions.Position == new Vector2(2, 119) && shell.Instructions.Size == new Vector2(316, 45), "other tabs use the full strip at y119, 316x45");
		shell.Free();
	}

	private static void LayoutChecks(SmokeCheck t)
	{
		var layout = StationLayout.Load();
		t.That(layout.CounterLine == 118, $"layout counter line is 118 (got {layout.CounterLine})");
		var screens = new[] { "espresso", "milk", "mix", "oven", "top" };
		t.That(screens.All(s => layout.Screens.Contains(s)) && layout.Screens.Count == 5, "layout has the five screens");

		using var file = Godot.FileAccess.Open("res://art/stations/stations/layout.json", Godot.FileAccess.ModeFlags.Read);
		var json = Json.ParseString(file.GetAsText()).AsGodotDictionary();
		var jsonScreens = json["screens"].AsGodotDictionary();
		int parts = 0;
		bool all = true;
		foreach (var screen in jsonScreens)
		{
			var dict = screen.Value.AsGodotDictionary();
			var names = layout.PartsOf(screen.Key.AsString());
			foreach (var part in dict)
			{
				parts++;
				var a = part.Value.AsGodotArray();
				var rect = layout.Part(screen.Key.AsString(), part.Key.AsString());
				all &= names.Contains(part.Key.AsString()) && rect == new Rect2I((int)a[0], (int)a[1], (int)a[2], (int)a[3]) && rect.Size.X > 0 && rect.Size.Y > 0;
			}
		}
		t.That(all && parts > 40, $"every part of layout.json resolves to its rectangle ({parts} parts)");
		t.That(layout.Part("espresso", "basket_r30") == new Rect2I(109, 39, 62, 62), "Part(espresso, basket_r30) = 109,39 62x62");
		t.That(layout.DrizzlePathMuffin.Count == 9 && layout.DrizzlePathMuffin[0] == new Vector2(12, 18), "drizzle path has 9 points");

		HudClearanceChecks(t, layout);
		ParseErrorChecks(t);

		string message = "";
		try { layout.Part("espresso", "nope"); } catch (KeyNotFoundException e) { message = e.Message; }
		t.That(message.Contains("espresso") && message.Contains("nope"), "unknown part throws KeyNotFoundException naming screen and part");
		message = "";
		try { layout.Part("garden", "x"); } catch (KeyNotFoundException e) { message = e.Message; }
		t.That(message.Contains("garden"), "unknown screen throws KeyNotFoundException naming the screen");
		message = "";
		try { layout.PartsOf("garden"); } catch (KeyNotFoundException e) { message = e.Message; }
		t.That(message.Contains("garden"), "PartsOf on an unknown screen throws");
	}

	/// <summary>Parts the HUD is allowed to cover, as "screen.part" with the reason. Empty: nothing needs to be covered.</summary>
	private static readonly Dictionary<string, string> HudOverlapAllowList = new();

	private static Rect2I Rect(Control c, Vector2 size) => new((int)c.Position.X, (int)c.Position.Y, Mathf.CeilToInt(size.X), Mathf.CeilToInt(size.Y));

	private static void HudClearanceChecks(SmokeCheck t, StationLayout layout)
	{
		var shell = new StationShell();
		t.Root.AddChild(shell);
		// Worst-case content: long ticket text and a five step tracker.
		shell.Ticket.Set("Juniper", ArtKeys.Latte, "Iced matcha latte", "oat milk, extra shot, heart art");
		shell.Steps.Set(new[] { "Grind", "Tamp", "Pull", "Steam", "Pour" }, 2);
		var ticketSize = shell.Ticket.GetCombinedMinimumSize();
		var stepsSize = shell.Steps.GetCombinedMinimumSize();
		t.That(ticketSize.X <= StationShell.TicketMaxWidth && ticketSize.Y <= StationShell.TicketMaxHeight, $"ticket is at most 84x32 (got {ticketSize})");
		t.That(stepsSize.Y <= StationShell.TrackerMaxHeight, $"step tracker is at most 12 px high (got {stepsSize})");

		var ticket = new Rect2I(2, 2, (int)ticketSize.X, (int)ticketSize.Y);
		var tracker = new Rect2I(StationShell.BaseWidth - 2 - (int)stepsSize.X, 2, (int)stepsSize.X, (int)stepsSize.Y);
		var hits = new List<string>();
		foreach (string screen in layout.Screens)
			foreach (string part in layout.PartsOf(screen))
			{
				var r = layout.Part(screen, part);
				string id = screen + "." + part;
				if (HudOverlapAllowList.ContainsKey(id)) continue;
				if (ticket.Intersects(r)) hits.Add("ticket/" + id);
				if (tracker.Intersects(r)) hits.Add("tracker/" + id);
			}
		t.That(hits.Count == 0, $"ticket and step tracker overlap no layout part on any screen ({string.Join(",", hits)})");

		// Mix: the compact instruction strip clears stir_meter (and, like every other tab's strip, the tab bar).
		var strip = StationShell.InstructionsRectFor(StationShell.Tab.Mix);
		t.That(!strip.Intersects(layout.Part("mix", "stir_meter")), "Mix instruction strip does not intersect stir_meter");
		shell.SelectTab(StationShell.Tab.Mix);
		var actual = new Rect2I((int)shell.Instructions.Position.X, (int)shell.Instructions.Position.Y, (int)shell.Instructions.Size.X, (int)shell.Instructions.Size.Y);
		t.That(!actual.Intersects(layout.Part("mix", "stir_meter")) && actual.End.Y <= 164, "the shell's actual Mix strip clears stir_meter and the tab bar");
		shell.Free();
	}

	private static void ParseErrorChecks(SmokeCheck t)
	{
		string Err(string json)
		{
			try { StationLayout.Parse(json, "test.json"); return ""; }
			catch (System.FormatException e) { return e.Message; }
		}
		t.That(Err("{\"screens\":{}}").Contains("counter_y"), "Parse: missing counter_y gives a clear error");
		t.That(Err("{\"counter_y\":118}").Contains("screens"), "Parse: missing screens gives a clear error");
		t.That(Err("{\"counter_y\":1,\"screens\":{\"top\":{\"hero_pastry\":[1,2,3,4]}},\"drizzle_path_muffin\":{\"points\":[]}}").Contains("relative_to"), "Parse: missing relative_to gives a clear error");
		t.That(Err("{\"counter_y\":1,\"screens\":{},\"drizzle_path_muffin\":{\"relative_to\":\"top.nope\",\"points\":[]}}").Contains("top.nope"), "Parse: unknown relative_to names the value");
		t.That(Err("{\"counter_y\":1,\"screens\":{\"top\":{\"hero_pastry\":[1,2,3,4]}},\"drizzle_path_muffin\":{\"relative_to\":\"top.hero_pastry\",\"points\":[[1,2]]}}") == "", "Parse: a valid layout with relative_to parses");
	}

	private static void ArtChecks(SmokeCheck t)
	{
		int ok = 0, bad = 0;
		var missing = new List<string>();
		foreach (var (key, asset) in StationArtKeys.Assets)
		{
			string path = ArtCatalog.ArtDir + asset.Path;
			var tex = ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
			var viaCatalog = ArtCatalog.Get(key);
			bool good = tex != null && tex.GetWidth() == asset.Width && tex.GetHeight() == asset.Height
				&& ArtCatalog.HasArt(key) && viaCatalog.GetSize() == new Vector2(asset.Width, asset.Height);
			if (good) ok++; else { bad++; missing.Add(key); }
		}
		t.That(bad == 0 && ok == StationArtKeys.Assets.Count, $"all {StationArtKeys.Assets.Count} station assets load as Texture2D at their listed size via ArtCatalog ({string.Join(",", missing.Take(5))})");
	}

	private static void WidgetChecks(SmokeCheck t)
	{
		var host = new Control { Size = new Vector2(100, 100) };
		t.Root.AddChild(host);

		var meter = new MeterView { Size = new Vector2(12, 46) };
		host.AddChild(meter);
		foreach (bool vertical in new[] { false, true })
		{
			meter.Vertical = vertical;
			meter.Set(0, 1, 0, 0, 0.1);
			meter.Set(0, 1, 1, 0.9, 1);
			meter.Set(0, 1, 0.5, 0.4, 0.6, 0.8);
			meter.Set(0, 1, 2, -1, 5);
			meter.Set(0, 0, 0, 0, 0);
			meter.Set(5, 1, 3, 3, 3);
			meter.Set(0, 100, double.NaN, double.NaN, double.NaN);
			meter.Set(0, 1, 1, 0, 1, 0);
		}
		meter.Size = new Vector2(1, 1);
		meter.Set(0, 1, 0.5, 0.1, 0.2);
		meter.Set(0, 100, double.NaN, double.NaN, double.NaN);
		t.That(meter.Max == 100 && meter.Fraction(meter.Value) == 0 && meter.Fraction(meter.BandMin) == 0, "MeterView survives NaN values (fraction 0) after edge-case calls");
		meter.Set(0, 10, 5, 4, 6);
		t.That(meter.Fraction(5) == 0.5 && meter.Fraction(-3) == 0 && meter.Fraction(99) == 1, "MeterView.Fraction clamps to 0..1");
		meter.Set(0, 0, 0, 0, 0);
		t.That(meter.Fraction(1) == 0, "MeterView with an empty range has fraction 0");

		var ring = new RingTimerView { Size = new Vector2(26, 26) };
		host.AddChild(ring);
		ring.Set(0, 0.5, 0.7, 0.9);
		ring.Set(1, 0, 1, 0);
		ring.Set(2, -1, 9, 5);
		ring.Set(double.NaN, double.NaN, double.NaN, double.NaN);
		ring.Set(0.5, 0.7, 0.3, 1);
		ring.Size = new Vector2(2, 2);
		ring.Set(1, 0.9, 1, 1);
		ring.Set(double.NaN, double.NaN, double.NaN, double.NaN);
		t.That(ring.Progress == 0 && ring.GreenFrom == 0 && ring.GreenTo == 0 && ring.BurntFrom == 0, "RingTimerView turns NaN inputs into 0");
		ring.Set(5, -2, 9, 5);
		t.That(ring.Progress == 1 && ring.GreenFrom == 0 && ring.GreenTo == 1 && ring.BurntFrom == 1, "RingTimerView clamps inputs to 0..1");

		var trace = new TraceView { Size = new Vector2(60, 60) };
		host.AddChild(trace);
		trace.SetGhost(null);
		trace.SetGhost(new[] { new Vector2(0, 0) });
		trace.SetGhost(new[] { new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 30), new Vector2(60, 0) });
		trace.AddPlayerPoint(new Vector2(1, 1));
		trace.AddPlayerPoint(new Vector2(20.5f, 9.5f));
		t.That(trace.GhostCount == 4 && trace.PlayerCount == 2, "TraceView holds ghost and player points");
		for (int i = 0; i < TraceView.MaxPlayerPoints + 50; i++) trace.AddPlayerPoint(new Vector2(i % 60, 5));
		t.That(trace.PlayerCount == TraceView.MaxPlayerPoints, "TraceView caps the player path");
		trace.ClearPlayer();
		t.That(trace.PlayerCount == 0, "ClearPlayer empties the player path");

		var chip = new KeyChip();
		host.AddChild(chip);
		float empty = chip.CustomMinimumSize.X;
		chip.Text = "Space";
		t.That(chip.Text == "Space" && chip.CustomMinimumSize.X > empty && chip.CustomMinimumSize.Y == KeyChip.ChipHeight, "KeyChip sizes itself to its text");
		chip.Text = null;
		t.That(chip.Text == "", "KeyChip tolerates null text");
		host.Free();

		// Let the queued redraws run once synchronously is not possible here; the screenshot run covers real drawing.
	}

	private static void InputChecks(SmokeCheck t)
	{
		foreach (string action in new[] { "station_hold", "station_left", "station_right", "station_up", "station_down", "station_tab_next", "station_tab_prev" })
			t.That(InputMap.HasAction(action) && InputMap.ActionGetEvents(action).Count > 0, $"input action {action} exists with a binding");
		t.That(InputMap.ActionGetEvents("station_hold").Any(e => e is InputEventMouseButton { ButtonIndex: MouseButton.Left })
			&& InputMap.ActionGetEvents("station_hold").Any(e => e is InputEventKey { PhysicalKeycode: Key.Space }), "station_hold is Space and left mouse");

		var shell = new StationShell();
		t.Root.AddChild(shell);
		shell._UnhandledInput(new InputEventAction { Action = "station_tab_next", Pressed = true });
		t.That(shell.Current == StationShell.Tab.Espresso, "E (station_tab_next) selects the next tab");
		shell._UnhandledInput(new InputEventAction { Action = "station_tab_prev", Pressed = true });
		t.That(shell.Current == StationShell.Tab.Order, "Q (station_tab_prev) selects the previous tab");
		shell.Free();
	}
}
