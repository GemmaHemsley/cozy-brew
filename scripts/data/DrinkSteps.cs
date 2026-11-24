using System;
using System.Collections.Generic;

/// <summary>Which hands-on station steps each menu item needs, in order. Pastries have none (stock or bakery).</summary>
public static class DrinkSteps
{
	private static readonly IReadOnlyList<StepId> None = Array.Empty<StepId>();
	private static readonly IReadOnlyList<StepId> Shot = new[] { StepId.Grind, StepId.Tamp, StepId.Pull };
	private static readonly IReadOnlyList<StepId> LatteSteps = new[] { StepId.Grind, StepId.Tamp, StepId.Pull, StepId.Steam, StepId.Pour };
	private static readonly IReadOnlyList<StepId> MatchaSteps = new[] { StepId.Whisk, StepId.Steam, StepId.Pour };
	private static readonly IReadOnlyList<StepId> CocoaSteps = new[] { StepId.Steam, StepId.Pour };

	public static IReadOnlyList<StepId> For(ItemId item) => item switch
	{
		ItemId.Espresso => Shot,
		ItemId.IcedCoffee => Shot,
		ItemId.Latte => LatteSteps,
		ItemId.Matcha => MatchaSteps,
		ItemId.Cocoa => CocoaSteps,
		_ => None,
	};

	public static bool UsesSteps(ItemId item) => For(item).Count > 0;
}
