using System;
using System.Linq;

/// <summary>What <see cref="StockPlanner.ApplyBatch"/> did: units added to the case, units of older stock it replaced.</summary>
public readonly record struct BatchStocking(int Added, int Replaced);

/// <summary>Keeps <see cref="DayPlan"/> (counts) and <see cref="PastryStock"/> (quality) in step, and puts baked batches into the case.</summary>
public static class StockPlanner
{
	/// <summary>True if a batch of this pastry would change the case: there is free room, or older units of the same pastry to replace.</summary>
	public static bool CanStock(DayPlan plan, ItemId pastry) =>
		DayPlan.PastryCapacity - plan.TotalStock > 0 || plan.GetStock(pastry) > 0;

	/// <summary>
	/// Adds a batch to the case up to capacity (GAME_RULES "Prep baking"). Free room is filled first; what does not fit replaces older
	/// units of the same pastry, so baking into a full case still upgrades it. Anything beyond that is thrown away.
	/// </summary>
	public static BatchStocking ApplyBatch(DayPlan plan, PastryStock stock, ItemId pastry, int count, double quality)
	{
		Sync(plan, stock);
		int have = plan.GetStock(pastry);
		int room = Math.Max(0, DayPlan.PastryCapacity - plan.TotalStock);
		int added = Math.Max(0, Math.Min(count, room));
		int replaced = Math.Max(0, Math.Min(count - added, have));
		if (added + replaced == 0) return default;
		plan.TrySetStock(pastry, have + added);
		stock.AddBatch(pastry, added + replaced, quality, replaced);
		return new BatchStocking(added, replaced);
	}

	/// <summary>Makes the stock record's counts equal the plan's (call after the +/- buttons or when a day opens).</summary>
	public static void Sync(DayPlan plan, PastryStock stock)
	{
		foreach (var pastry in PastryRecipes.Pastries)
			if (stock.CountOf(pastry) != plan.GetStock(pastry))
				stock.SetPlain(pastry, plan.GetStock(pastry));
	}
}
