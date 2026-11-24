using Godot;

/// <summary>Dev-only: fills the preview scene's actors and UI with sample data so a human can eyeball the room. No game logic.</summary>
public partial class RoomPreview : Node2D
{
	public override void _Ready()
	{
		GetNode<Customer>("Room/Customer0").Setup(ArtKeys.CustFox, "Juniper");
		GetNode<Customer>("Room/Customer1").Setup(ArtKeys.CustSage, "Sage");
		GetNode<Customer>("Room/Customer2").Setup(ArtKeys.CustBeanie, "Milo");
		GetNode<Customer>("Room/Customer0").SetPatience(0.9);
		GetNode<Customer>("Room/Customer1").SetPatience(0.5);
		GetNode<Customer>("Room/Customer2").SetPatience(0.2);

		var ticket = GetNode<OrderTicket>("UiLayer/OrderTicket");
		ticket.SetOrder(Menu.Get(ItemId.Latte), "Juniper", 7);
		ticket.SetProgress(0.6);

		var dialogue = GetNode<DialogueBox>("UiLayer/DialogueBox");
		dialogue.Show("Juniper", "Morning! Could I get a honey latte? Extra foam, if the cat doesn't mind.");
		dialogue.SetPatience(0.9);
		dialogue.SetButtons(true, true);
	}
}
