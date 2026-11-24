using System;
using System.Collections.Generic;

/// <summary>The nine shelf ingredients of the bakery Mix screen.</summary>
public enum Ingredient { Flour, Sugar, Egg, Butter, Milk, Berries, Choc, Cinnamon, Honey }

/// <summary>How a pastry is finished on the Top screen. Dust = coverage meter, Drizzle = trace, Streusel and Berries = place spots.</summary>
public enum ToppingKind { Dust, Drizzle, Streusel, Berries }

/// <summary>Godot-free recipe data for the four pastries (docs/GAME_RULES.md, Stations, Bakery).</summary>
public static class PastryRecipes
{
	public const double CroissantBakeSeconds = 60, MuffinBakeSeconds = 75, CookieBakeSeconds = 40, CakeBakeSeconds = 120;

	private static readonly IReadOnlyList<ItemId> PastryList = new[] { ItemId.Croissant, ItemId.Muffin, ItemId.Cookie, ItemId.Cake };

	public static IReadOnlyList<ItemId> Pastries => PastryList;

	public static bool IsPastry(ItemId p) => p is ItemId.Croissant or ItemId.Muffin or ItemId.Cookie or ItemId.Cake;

	private static void Require(ItemId p)
	{
		if (!IsPastry(p)) throw new ArgumentException($"{p} is not a pastry.", nameof(p));
	}

	public static IReadOnlyList<Ingredient> IngredientsFor(ItemId p)
	{
		Require(p);
		return p switch
		{
			ItemId.Croissant => new[] { Ingredient.Flour, Ingredient.Butter, Ingredient.Milk, Ingredient.Sugar },
			ItemId.Muffin => new[] { Ingredient.Flour, Ingredient.Egg, Ingredient.Butter, Ingredient.Sugar, Ingredient.Milk, Ingredient.Berries },
			ItemId.Cookie => new[] { Ingredient.Flour, Ingredient.Butter, Ingredient.Sugar, Ingredient.Egg, Ingredient.Choc },
			_ => new[] { Ingredient.Flour, Ingredient.Egg, Ingredient.Butter, Ingredient.Sugar, Ingredient.Milk },
		};
	}

	public static double BakeSeconds(ItemId p)
	{
		Require(p);
		return p switch
		{
			ItemId.Croissant => CroissantBakeSeconds,
			ItemId.Muffin => MuffinBakeSeconds,
			ItemId.Cookie => CookieBakeSeconds,
			_ => CakeBakeSeconds,
		};
	}

	/// <summary>Allowed toppings; the first is the default. Exactly one is scored per order.</summary>
	public static IReadOnlyList<ToppingKind> ToppingsFor(ItemId p)
	{
		Require(p);
		return p switch
		{
			ItemId.Croissant => new[] { ToppingKind.Dust },
			ItemId.Muffin => new[] { ToppingKind.Drizzle, ToppingKind.Streusel },
			ItemId.Cookie => new[] { ToppingKind.Drizzle },
			_ => new[] { ToppingKind.Berries },
		};
	}
}
