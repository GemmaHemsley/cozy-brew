/// <summary>Short strings for the station ticket (about 8 characters fit per row next to the icon).</summary>
public static class TicketText
{
	public const int MaxChars = 8;

	/// <summary>Menu name, shortened where it would not fit the ticket row next to the icon ("Iced", "Croiss.").</summary>
	public static string ItemShort(ItemId item) => item switch
	{
		ItemId.IcedCoffee => "Iced",
		ItemId.Croissant => "Croiss.",
		_ => Menu.Get(item).Name,
	};

	public static string NameShort(string name) =>
		string.IsNullOrEmpty(name) ? "" : name.Length <= MaxChars ? name : name.Substring(0, MaxChars);
}
