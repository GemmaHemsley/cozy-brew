using System.Linq;
using Godot;

/// <summary>Smoke checks for WP-C: every world scene instantiates, room slots are sane, signals fire, UI reacts.</summary>
public class WorldSmoke : ISmokeSuite
{
	public string Name => "World (WP-C)";

	public void Run(SmokeCheck t)
	{
		foreach (var path in new[]
		{
			"res://scenes/actors/CafeRoom.tscn", "res://scenes/actors/Barista.tscn", "res://scenes/actors/Biscuit.tscn",
			"res://scenes/actors/Customer.tscn", "res://scenes/ui/OrderTicket.tscn", "res://scenes/ui/DialogueBox.tscn",
			"res://scenes/dev/RoomPreview.tscn",
		})
		{
			var node = GD.Load<PackedScene>(path).Instantiate();
			t.Root.AddChild(node);
			t.That(node.IsInsideTree(), $"{path} instantiates and enters the tree");
			node.QueueFree();
		}

		// Room
		var room = GD.Load<PackedScene>("res://scenes/actors/CafeRoom.tscn").Instantiate<CafeRoom>();
		t.Root.AddChild(room);
		var slots = Enumerable.Range(0, CafeRoom.SlotCount).Select(room.GetSlotPosition).ToList();
		t.That(slots.All(s => s == s.Round()), "slot positions are whole pixels");
		t.That(slots.Distinct().Count() == CafeRoom.SlotCount, "slot positions are distinct");
		t.That(slots.All(s => s.X >= 0 && s.X <= 320 && s.Y >= 0 && s.Y <= 180), "slots lie inside 320x180");
		t.That(room.BaristaPosition == room.BaristaPosition.Round() && room.DoorPosition == room.DoorPosition.Round(), "barista and door positions are whole pixels");
		t.That(room.GetChildCount() > 5, "room built its scenery");
		room.QueueFree();

		// Customer signals
		var customer = GD.Load<PackedScene>("res://scenes/actors/Customer.tscn").Instantiate<Customer>();
		t.Root.AddChild(customer);
		customer.Setup(ArtKeys.CustFox, "Juniper");
		customer.SetPatience(0.5);
		int arrivedCount = 0, leftCount = 0;
		customer.Arrived += () => arrivedCount++;
		customer.Left += () => leftCount++;
		customer.WalkTo(new Vector2(50.4f, 60.6f), 0.05);
		Finish(customer);
		t.That(arrivedCount == 1, $"Customer.WalkTo emits Arrived exactly once (got {arrivedCount})");
		t.That(customer.Position == new Vector2(50, 61), "Customer ends on a whole-pixel position");
		customer.Leave(new Vector2(-16, 61), 0.05);
		Finish(customer);
		t.That(leftCount == 1, $"Customer.Leave emits Left exactly once (got {leftCount})");
		t.That(GodotObject.IsInstanceValid(customer), "Leave does not free the customer");
		Finish(customer); // stepping a finished tween again must not re-emit
		t.That(arrivedCount == 1 && leftCount == 1, "no duplicate emissions after completion");

		// Superseded slide: WalkTo then Leave emits only Left; a double WalkTo emits Arrived once.
		arrivedCount = leftCount = 0;
		customer.WalkTo(new Vector2(10, 10), 0.5);
		customer.Leave(new Vector2(-16, 10), 0.5);
		Finish(customer);
		t.That(arrivedCount == 0 && leftCount == 1, $"WalkTo superseded by Leave: Left once, no Arrived ({arrivedCount}/{leftCount})");
		arrivedCount = leftCount = 0;
		customer.WalkTo(new Vector2(10, 10), 0.5);
		customer.WalkTo(new Vector2(20, 20), 0.5);
		Finish(customer);
		t.That(arrivedCount == 1 && customer.Position == new Vector2(20, 20), "double WalkTo: Arrived once, at the second target");

		// Removed from the tree mid-slide: tween killed, nothing emitted.
		arrivedCount = 0;
		customer.WalkTo(new Vector2(99, 99), 0.5);
		var inFlight = customer.ActiveTween;
		t.Root.RemoveChild(customer);
		t.That(!inFlight.IsValid() && arrivedCount == 0, "leaving the tree kills the tween without emitting");
		customer.QueueFree();

		// Slide before the node is in the tree: no exception, snaps to target.
		var early = GD.Load<PackedScene>("res://scenes/actors/Customer.tscn").Instantiate<Customer>();
		early.Setup(ArtKeys.CustSage, "Sage");
		early.WalkTo(new Vector2(33, 44), 1.0);
		t.That(early.Position == new Vector2(33, 44), "WalkTo before entering the tree snaps to the target without throwing");
		early.Free();

		// BlinkTimer (Godot-free, but the test project cannot link scripts/cafe/view, so it is covered here)
		var blink = new BlinkTimer(new System.Random(1));
		bool blinkedEarly = false;
		for (int i = 0; i < 29; i++) { blink.Update(0.1); blinkedEarly |= blink.Blinking; }
		t.That(!blinkedEarly, "BlinkTimer: no blink before 3 s");
		bool sawBlink = false;
		for (int i = 0; i < 21; i++) { blink.Update(0.1); sawBlink |= blink.Blinking; }
		t.That(sawBlink, "BlinkTimer: blinks by 5 s");
		var b2 = new BlinkTimer(new System.Random(2));
		t.That(b2.Update(100) && b2.Blinking, "BlinkTimer: Update returns true on change; huge delta toggles once");
		t.That(!b2.Update(BlinkTimer.BlinkSeconds / 2) && b2.Blinking, "BlinkTimer: Update returns false when state unchanged");
		t.That(b2.Update(BlinkTimer.BlinkSeconds) && !b2.Blinking, "BlinkTimer: blink lasts about 0.12 s");
		t.That(!b2.Update(BlinkTimer.MinInterval - 0.1) && !b2.Blinking, "BlinkTimer: next blink waits at least 3 s");

		// DialogueBox
		var box = GD.Load<PackedScene>("res://scenes/ui/DialogueBox.tscn").Instantiate<DialogueBox>();
		t.Root.AddChild(box);
		box.Show("Sage", "Hello there.");
		t.That(box.Visible && box.NameText == "Sage" && box.LineText == "Hello there.", "DialogueBox.Show sets name and line");
		box.SetButtons(true, false);
		t.That(box.BrewEnabled && !box.ChatEnabled, "SetButtons(true,false) disables Chat only");
		box.SetButtons(false, true);
		t.That(!box.BrewEnabled && box.ChatEnabled, "SetButtons(false,true) disables Start brewing only");
		box.SetButtons(true, true);
		t.Root.GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
		box.Show("Sage", "Again");
		t.That(t.Root.GetViewport().GuiGetFocusOwner() is Button, "Show() focuses a button when none has focus (any call order)");
		var focused = t.Root.GetViewport().GuiGetFocusOwner();
		box.SetButtons(true, true);
		t.That(t.Root.GetViewport().GuiGetFocusOwner() == focused, "SetButtons does not steal focus from the current button");
		box.Hide();
		box.SetButtons(false, false);
		t.That(!box.Visible, "Hide hides; both-false with no line stays hidden");
		box.QueueFree();

		// OrderTicket
		var ticket = GD.Load<PackedScene>("res://scenes/ui/OrderTicket.tscn").Instantiate<OrderTicket>();
		t.Root.AddChild(ticket);
		ticket.SetOrder(Menu.Get(ItemId.Latte), "Juniper", 7);
		ticket.SetProgress(0.5);
		t.That(ticket.ItemName == Menu.Get(ItemId.Latte).Name && ticket.CustomerName == "Juniper", "OrderTicket.SetOrder shows item and customer name");
		t.That(ticket.Size.X >= 80 && ticket.Size.X <= 100, $"OrderTicket is about 80 px wide (got {ticket.Size.X})");
		ticket.QueueFree();
	}

	/// <summary>
	/// Suites are synchronous (SmokeTest quits right after Run), so we cannot await frames. Instead pause the
	/// customer's tween and advance it by hand with Tween.CustomStep, which runs it deterministically to completion.
	/// </summary>
	private static void Finish(Customer customer)
	{
		var tween = customer.ActiveTween;
		tween.Pause();
		tween.CustomStep(1.0);
	}
}
