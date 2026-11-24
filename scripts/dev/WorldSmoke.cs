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
		bool arrived = false, left = false;
		customer.Arrived += () => arrived = true;
		customer.Left += () => left = true;
		customer.WalkTo(new Vector2(50.4f, 60.6f), 0.05);
		Finish(customer);
		t.That(arrived, "Customer.WalkTo emits Arrived");
		t.That(customer.Position == new Vector2(50, 61), "Customer ends on a whole-pixel position");
		customer.Leave(new Vector2(-16, 61), 0.05);
		Finish(customer);
		t.That(left, "Customer.Leave emits Left");
		t.That(GodotObject.IsInstanceValid(customer), "Leave does not free the customer");
		customer.QueueFree();

		// DialogueBox
		var box = GD.Load<PackedScene>("res://scenes/ui/DialogueBox.tscn").Instantiate<DialogueBox>();
		t.Root.AddChild(box);
		box.Show("Sage", "Hello there.");
		t.That(box.Visible && box.NameText == "Sage" && box.LineText == "Hello there.", "DialogueBox.Show sets name and line");
		box.SetButtons(true, false);
		t.That(box.BrewEnabled && !box.ChatEnabled, "SetButtons(true,false) disables Chat only");
		box.SetButtons(false, true);
		t.That(!box.BrewEnabled && box.ChatEnabled, "SetButtons(false,true) disables Start brewing only");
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
