using System.Collections.Generic;

/// <summary>Small helper for "does the results list contain this step".</summary>
internal static class CoffeeResultsExtensions
{
	public static bool Has(this IReadOnlyList<StepResult> results, StepId step)
	{
		foreach (var r in results) if (r.Step == step) return true;
		return false;
	}
}
