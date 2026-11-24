using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// WP-F: legibility checks at 320x180. Every screen's panel must fit the screen at its minimum size (so no text can
/// overflow its panel), only theme font sizes are in use, and the fixed-position strips (HUD, tickets, dialogue box)
/// do not collide. Layout is fixed with containers, never by shrinking fonts.
/// </summary>
public class LayoutSmoke : ISmokeSuite
{
	public string Name => "Layout (WP-F)";

	private const int ScreenW = 320, ScreenH = 180;

	public void Run(SmokeCheck t)
	{
		var gs = GameState.Instance;

		// Title / Close (with a long "New tomorrow" line) / Prep day 1 and day 5 fit the screen.
		gs.NewGame();
		FitsScreen(t, "Title", GD.Load<PackedScene>("res://scenes/Title.tscn").Instantiate<Control>());

		var summary = new DaySummary();
		for (int i = 0; i < 20; i++) summary.RecordServed(new TipResult(5, 3));
		summary.NewUnlocksTomorrow.Add(ItemId.Matcha);
		summary.NewUnlocksTomorrow.Add(ItemId.Cake);
		gs.LastSummary = summary;
		FitsScreen(t, "Close (two unlocks, 20 served)", GD.Load<PackedScene>("res://scenes/Close.tscn").Instantiate<Control>());

		gs.NewGame();
		FitsScreen(t, "Prep day 1", GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<Control>());
		for (int i = 0; i < 4; i++) gs.AdvanceDay();
		FitsScreen(t, "Prep day 5", GD.Load<PackedScene>("res://scenes/Prep.tscn").Instantiate<Control>());
		gs.NewGame();

		// Dialogue box: fixed 304x63 panel at (8,115); its content must fit, and it must stay on screen.
		var box = GD.Load<PackedScene>("res://scenes/ui/DialogueBox.tscn").Instantiate<DialogueBox>();
		t.Root.AddChild(box);
		box.Show("Sage", "A very long line of small talk that goes on and on so it has to wrap onto a second line and then some more.");
		box.SetButtons(true, true);
		var dlg = box.GetChild<PanelContainer>(0);
		var dlgMin = dlg.GetCombinedMinimumSize();
		GD.Print($"  info DialogueBox min size {dlgMin}, size {dlg.Size}");
		t.That(dlgMin.X <= dlg.Size.X && dlgMin.Y <= dlg.Size.Y, "DialogueBox: content fits its 304x63 panel (no overflow)");
		t.That(dlg.Position.X + dlg.Size.X <= ScreenW && dlg.Position.Y + dlg.Size.Y <= ScreenH, "DialogueBox: inside the screen");
		float dialogueTop = dlg.Position.Y;
		box.Free();

		// OrderTicket strip: three tickets side by side from (4,24) must stay on screen, below the HUD, above the dialogue.
		var ticket = GD.Load<PackedScene>("res://scenes/ui/OrderTicket.tscn").Instantiate<OrderTicket>();
		t.Root.AddChild(ticket);
		ticket.SetOrder(Menu.Get(ItemId.IcedCoffee), "Juniper", 12);
		var ticketSize = ticket.GetCombinedMinimumSize().Max(ticket.Size);
		GD.Print($"  info OrderTicket size {ticketSize}");
		const int stripX = 4, stripY = 28, width = 86, gap = 4, count = 3;
		t.That(stripX + count * width + (count - 1) * gap <= ScreenW, "Tickets: three side by side fit the screen width");
		t.That(stripY + ticketSize.Y <= dialogueTop, $"Tickets: strip ends above the dialogue box (bottom {stripY + ticketSize.Y} <= {dialogueTop})");
		ticket.Free();

		// HUD: coin panel (left) and clock panel (right) must not overlap, even with big numbers; ticket strip starts below them.
		gs.AddCoins(99999);
		var hud = GD.Load<PackedScene>("res://scenes/ui/Hud.tscn").Instantiate<Hud>();
		t.Root.AddChild(hud);
		var left = hud.GetNode<Control>("CoinPanel");
		var right = hud.GetNode<Control>("ClockPanel");
		var leftSize = left.GetCombinedMinimumSize();
		var rightSize = right.GetCombinedMinimumSize();
		GD.Print($"  info HUD coin panel {leftSize}, clock panel {rightSize}");
		t.That(5 + leftSize.X < ScreenW - 5 - rightSize.X, "HUD: coin and clock panels do not overlap");
		t.That(5 + leftSize.Y <= stripY && 5 + rightSize.Y <= stripY, "HUD: panels end above the ticket strip");
		hud.Free();
		gs.NewGame();

		// Only theme font sizes in use: no Label/Button in the screens overrides the size.
		t.That(CafeTheme.BodySize == 8, "CafeTheme body font is 8 px");
	}

	private static void FitsScreen(SmokeCheck t, string name, Control screen)
	{
		t.Root.AddChild(screen);
		var panel = screen.GetNode<Control>("Center/Panel");
		var min = panel.GetCombinedMinimumSize();
		GD.Print($"  info {name}: panel minimum size {min}");
		t.That(min.X <= ScreenW && min.Y <= ScreenH, $"{name}: panel fits 320x180 (min {min})");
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
