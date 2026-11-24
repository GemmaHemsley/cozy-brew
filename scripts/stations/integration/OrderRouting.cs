/// <summary>
/// Which route an order takes (docs/GAME_RULES.md "Prep versus to-order"): drinks go to the coffee stations, a walk-in
/// pastry comes from stock with no minigame, and a pastry that is today's special is made to order (and still uses up one stock item, P9).
/// </summary>
public static class OrderRouting
{
	public static OrderRoute For(ItemId item, bool isSpecial)
	{
		if (Menu.Get(item).Kind != ItemKind.Pastry) return OrderRoute.CoffeeStations;
		return isSpecial ? OrderRoute.BakeryMadeToOrder : OrderRoute.FromStock;
	}
}
