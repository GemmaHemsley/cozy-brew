using System;
using System.Collections.Generic;

/// <summary>Which minigame steps each menu item needs (docs/GAME_RULES.md, Brewing).</summary>
public static class BrewRecipes
{
	private static readonly BrewStep[] None = Array.Empty<BrewStep>();

	/// <summary>Steps in order. Pastries return an empty list (no minigame).</summary>
	public static IReadOnlyList<BrewStep> StepsFor(ItemId item) => item switch
	{
		ItemId.Espresso => new[] { BrewStep.Shot },
		ItemId.Latte => new[] { BrewStep.Shot, BrewStep.Milk },
		ItemId.Matcha => new[] { BrewStep.Matcha, BrewStep.Milk },
		ItemId.Cocoa => new[] { BrewStep.Cocoa, BrewStep.Milk },
		ItemId.IcedCoffee => new[] { BrewStep.Shot, BrewStep.Ice, BrewStep.Milk },
		_ => None,
	};

	/// <summary>Short step name shown as the panel heading.</summary>
	public static string NameFor(BrewStep step) => step switch
	{
		BrewStep.Shot => "Pull the shot",
		BrewStep.Milk => "Steam the milk",
		BrewStep.Matcha => "Whisk the matcha",
		BrewStep.Cocoa => "Stir the cocoa",
		BrewStep.Ice => "Add the ice",
		_ => "Brew",
	};

	/// <summary>Plain-language instruction under the step name; what the green zone means for this step.</summary>
	public static string InstructionFor(BrewStep step) => step switch
	{
		BrewStep.Shot => "Stop in the green: rich shot",
		BrewStep.Milk => "Stop in the green: silky foam",
		BrewStep.Matcha => "Stop in the green: smooth whisk",
		BrewStep.Cocoa => "Stop in the green: creamy cocoa",
		BrewStep.Ice => "Stop in the green: chilled just right",
		_ => "Stop in the green",
	};

	/// <summary>The keys line shown on every brew panel.</summary>
	public const string KeysText = "Click or press Enter/z to stop";
}
