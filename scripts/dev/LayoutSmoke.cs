using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// WP-F/WP-G: legibility checks at 320x180 (WP-G: 12 px body text, so panels were re-laid out). Every screen's panel must fit the screen at its minimum size (so no text can
/// overflow its panel), only theme font sizes are in use, and the fixed-position strips (HUD, tickets, dialogue box)
/// do not collide. Layout is fixed with containers, never by shrinking fonts.
/// </summary>
public class LayoutSmoke : ISmokeSuite
{
	public string Name => "Layout (WP-G)";

	private const int ScreenW = 320, ScreenH = 180;

	public void Run(SmokeCheck t)
	{
		var gs = GameState.Instance;

		// Title / Close (with a long "New tomorrow" line) / Prep day 1 and day 5 fit the screen.
		gs.NewGame();
		var titleScene = GD.Load<PackedScene>("res://scenes/Title.tscn").Instantiate<TitleScreen>();
		t.Root.AddChild(titleScene);
		var helpMin = titleScene.HelpPanelMinimumSize;
		GD.Print($"  info Title help panel minimum size {helpMin}");
		t.That(helpMin.X <= ScreenW && helpMin.Y <= ScreenH, $"Title help panel fits 320x180 (min {helpMin})");
		titleScene.Free();
		FitsScreen(t, "Title", GD.Load<PackedScene>("res://scenes/Title.tscn").Instantiate<Control>());

		var summary = new DaySummary();
		for (int i = 0; i < 20; i++) summary.RecordServed(new TipResult(5, 3));
		summary.NewUnlocksTomorrow.Add(ItemId.Matcha);
		summary.NewUnlocksTomorrow.Add(ItemId.Cake);
		gs.LastSummary = summary;
		FitsScreen(t, "Close (two unlocks, 20 served)", GD.Load<PackedScene>("res://scenes/Close.tscn").Instantiate<Control>());

		gs.NewGame();
		var prep1 = GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<PrepScreen>();
		FitsScreen(t, "Prep day 1", prep1, extraBottom: PrepScreen.HintHeight); // the day-1 hint strip takes the bottom of the screen
		for (int i = 0; i < 4; i++) gs.AdvanceDay();
		FitsScreen(t, "Prep day 5 (four pastry rows)", GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<Control>());
		gs.NewGame();

		// Dialogue box: fixed 304x63 panel at (8,115); its content must fit, and it must stay on screen.
		var box = GD.Load<PackedScene>("res://scenes/ui/DialogueBox.tscn").Instantiate<DialogueBox>();
		t.Root.AddChild(box);
		box.Show("Sage", "A very long line of small talk that goes on and on so it has to wrap onto a second line and then some more.");
		box.SetButtons(true, true);
		var dlg = box.GetChild<PanelContainer>(0);
		var dlgMin = dlg.GetCombinedMinimumSize();
		GD.Print($"  info DialogueBox min size {dlgMin}, size {dlg.Size}");
		t.That(dlgMin.X <= dlg.Size.X && dlgMin.Y <= dlg.Size.Y - 1, $"DialogueBox: content fits its 304x63 panel with slack (min height {dlgMin.Y})");
		t.That(dlg.Position.X + dlg.Size.X <= ScreenW && dlg.Position.Y + dlg.Size.Y <= ScreenH, "DialogueBox: inside the screen");
		float dialogueTop = dlg.Position.Y;
		box.Free();

		// OrderTicket strip: three tickets side by side from (4,24) must stay on screen, below the HUD, above the dialogue.
		var ticket = GD.Load<PackedScene>("res://scenes/ui/OrderTicket.tscn").Instantiate<OrderTicket>();
		t.Root.AddChild(ticket);
		ticket.SetOrder(Menu.Get(ItemId.IcedCoffee), "Juniper", 12);
		var ticketSize = ticket.GetCombinedMinimumSize().Max(ticket.Size);
		GD.Print($"  info OrderTicket size {ticketSize}");
		int stripX = 4, stripY = CafeScreen.TicketTop, width = CafeScreen.TicketWidth, gap = CafeScreen.TicketGap, count = CafeScreen.MaxTickets;
		const int customerBarTop = 86; // patience bars float above customers' heads (feet 114 - sprite 24 - bar 4)
		t.That(System.Math.Abs(ticketSize.X - width) <= 1, $"Tickets: measured width {ticketSize.X} matches CafeScreen.TicketWidth {width} (+-1)");
		t.That(stripX + count * width + (count - 1) * gap <= ScreenW, "Tickets: three side by side fit the screen width");
		t.That(stripY + ticketSize.Y <= dialogueTop, $"Tickets: strip ends above the dialogue box (bottom {stripY + ticketSize.Y} <= {dialogueTop})");
		t.That(stripY + ticketSize.Y <= customerBarTop, $"Tickets: strip ends above the customers' patience bars (bottom {stripY + ticketSize.Y} <= {customerBarTop})");
		t.That(CafeScreen.HintTop + CafeScreen.HintHeight <= stripY, "Hint strip ends above the tickets");
		ticket.Free();

		// Every actor's feet (customer slots and the door) must be above the dialogue box top, or it would cover them.
		var room = GD.Load<PackedScene>("res://scenes/actors/CafeRoom.tscn").Instantiate<CafeRoom>();
		t.Root.AddChild(room);
		for (int s = 0; s < CafeRoom.SlotCount; s++)
			t.That(room.GetSlotPosition(s).Y < dialogueTop, $"Slot {s} feet y {room.GetSlotPosition(s).Y} is above the dialogue box top {dialogueTop}");
		t.That(room.DoorPosition.Y < dialogueTop && room.BaristaPosition.Y < dialogueTop, "Door and barista feet are above the dialogue box top");
		room.Free();

		// HUD: coin panel (left) and clock panel (right) must not overlap, even with big numbers; ticket strip starts below them.
		gs.AddCoins(99999);
		var hud = GD.Load<PackedScene>("res://scenes/ui/Hud.tscn").Instantiate<Hud>();
		t.Root.AddChild(hud);
		var left = hud.GetNode<Control>("Bar/CoinPanel");
		var right = hud.GetNode<Control>("Bar/ClockPanel");
		var leftSize = left.GetCombinedMinimumSize();
		var rightSize = right.GetCombinedMinimumSize();
		GD.Print($"  info HUD coin panel {leftSize}, clock panel {rightSize}");
		t.That(Hud.Margin + leftSize.X < ScreenW - Hud.Margin - rightSize.X, "HUD: coin and clock panels do not overlap");
		t.That(Hud.Margin + leftSize.Y <= CafeScreen.HintTop && Hud.Margin + rightSize.Y <= CafeScreen.HintTop, "HUD: panels end above the hint strip");
		hud.Free();
		gs.NewGame();

		// Brew panel: instantiate a three-step brew and check it fits and every text line fits its width.
		var brew = GD.Load<PackedScene>("res://scenes/brew/BrewPanel.tscn").Instantiate<BrewPanel>();
		t.Root.AddChild(brew);
		brew.Begin(Menu.Get(ItemId.IcedCoffee), 0.75, 1);
		var brewMin = brew.GetChild<Control>(0).GetCombinedMinimumSize();
		GD.Print($"  info BrewPanel minimum size {brewMin}");
		t.That(brewMin.X <= ScreenW && brewMin.Y <= ScreenH, $"BrewPanel fits 320x180 (min {brewMin})");
		brew.Free();

		// Text widths at the real font: nothing may wrap or clip where a single line is assumed.
		var probe = new Label();
		t.Root.AddChild(probe);
		var font = probe.GetThemeFont("font");
		float W(string text) => font.GetStringSize(text, HorizontalAlignment.Left, -1, CafeTheme.BodySize).X;
		int hintLine = 320 - 2 * CafeScreen.HintMargin - 10 - 14; // bar width - panel margins - the "x" label
		foreach (var step in System.Enum.GetValues<OpenHintStep>())
			if (Hints.OpenText(step) is { } text)
				t.That(W(text) <= hintLine, $"Open hint '{text}' fits one line ({W(text):0} <= {hintLine})");
		foreach (var line in Hints.HowToPlay)
			t.That(W(line) <= 272, $"How-to-play line '{line}' fits its 272 px label ({W(line):0})");
		foreach (var step in System.Enum.GetValues<BrewStep>())
		{
			t.That(W(BrewRecipes.InstructionFor(step)) <= TimingBar.BarWidth, $"Brew instruction '{BrewRecipes.InstructionFor(step)}' fits the bar width ({W(BrewRecipes.InstructionFor(step)):0})");
			string drink = step switch { BrewStep.Matcha => "Matcha", BrewStep.Cocoa => "Cocoa", _ => "Iced coffee" }; // the longest real item name for that step
			t.That(W($"{drink}: {BrewRecipes.NameFor(step).ToLowerInvariant()}") + W("Step 1/3") + 8 <= TimingBar.BarWidth, $"Brew heading for {step} plus 'Step 1/3' fits the bar width");
		}
		t.That(W(BrewRecipes.KeysText) <= TimingBar.BarWidth, "Brew keys line fits the bar width");
		t.That(W("Little Bean") > 0 && CafeTheme.TitleSize * 11 <= ScreenW, "Title text fits the screen width");
		probe.Free();

		// Only theme font sizes in use: no Label/Button in the screens overrides the size.
		t.That(CafeTheme.BodySize == 12, "CafeTheme body font is 12 px (smaller was unreadable in the WP-G playtest)");
		t.That(CafeTheme.TitleSize == 24, "CafeTheme title font is 24 px");
	}

	private static void FitsScreen(SmokeCheck t, string name, Control screen, int extraBottom = 0)
	{
		t.Root.AddChild(screen);
		var panel = screen.GetNode<Control>("Center/Panel");
		var min = panel.GetCombinedMinimumSize();
		GD.Print($"  info {name}: panel minimum size {min}");
		t.That(min.X <= ScreenW && min.Y + extraBottom <= ScreenH, $"{name}: panel fits 320x180 (min {min}, reserved bottom {extraBottom})");
		if (name.StartsWith("Prep"))
		{
			// Real slack: at least 2 px free on every side of the panel inside the space the Center container gets,
			// and the stack inside the panel plus the panel's own content margins must not exceed the panel (no touching edges).
			var center = screen.GetNode<Control>("Center");
			float areaH = ScreenH + center.OffsetBottom - center.OffsetTop;
			t.That(ScreenW - min.X >= 4 && areaH - min.Y >= 4, $"{name}: >= 2 px free on each side (free {ScreenW - min.X} x {areaH - min.Y})");
			var stackMin = screen.GetNode<Control>("Center/Panel/Stack").GetCombinedMinimumSize();
			var box = panel.GetThemeStylebox("panel");
			float marginsV = box.GetContentMargin(Side.Top) + box.GetContentMargin(Side.Bottom), marginsH = box.GetContentMargin(Side.Left) + box.GetContentMargin(Side.Right);
			t.That(stackMin.Y + marginsV <= min.Y + 0.5f && stackMin.X + marginsH <= min.X + 0.5f && box.GetContentMargin(Side.Bottom) >= 4, $"{name}: content ({stackMin}) sits inside the panel with its {box.GetContentMargin(Side.Bottom)} px margins");
		}
		t.That(AllControls(screen).All(c => !c.HasThemeFontSizeOverride("font_size")), $"{name}: no per-control font size overrides");
		screen.Free();
	}

	private static IEnumerable<Control> AllControls(Node n)
	{
		foreach (var child in n.GetChildren())
		{
			if (child is Control c) yield return c;
			foreach (var d in AllControls(child)) yield return d;
		}
	}
}
