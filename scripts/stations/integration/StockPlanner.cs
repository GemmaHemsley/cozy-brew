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
	/// Adds a batch to the case up to capacity (GAME_RULES "Prep baking"). Free room is filled first (any quality). What does not fit
	/// replaces older units of the same pastry only if the batch quality is HIGHER than those units' average quality
	/// (<see cref="PastryStock.QualityOf"/>), so a burnt batch never downgrades a good case. Anything beyond that is thrown away.
	/// </summary>
	public static BatchStocking ApplyBatch(DayPlan plan, PastryStock stock, ItemId pastry, int count, double quality)
	{
		Sync(plan, stock);
		int have = plan.GetStock(pastry);
		int room = Math.Max(0, DayPlan.PastryCapacity - plan.TotalStock);
		int added = Math.Max(0, Math.Min(count, room));
		bool better = quality > stock.QualityOf(pastry);
		int replaced = better ? Math.Max(0, Math.Min(count - added, have)) : 0;
		if (added + replaced == 0) return default;
		plan.TrySetStock(pastry, have + added);
		stock.AddBatch(pastry, added + replaced, quality, replaced);
		return new BatchStocking(added, replaced);
	}

	/// <summary>
	/// Puts one pastry back in the case (a cancelled special). If the case is full it first drops one unit of the lowest-quality
	/// pastry in it (which may be the same pastry), so the returned item is never lost. The returned unit counts as plain stock (Q75).
	/// Returns false only if the pastry id is not a pastry.
	/// </summary>
	public static bool ReturnOne(DayPlan plan, PastryStock stock, ItemId pastry)
	{
		Sync(plan, stock);
		if (plan.TrySetStock(pastry, plan.GetStock(pastry) + 1)) { Sync(plan, stock); return true; }
		ItemId? worst = null;
		double worstQ = double.MaxValue;
		foreach (var p in PastryRecipes.Pastries)
		{
			if (plan.GetStock(p) <= 0) continue;
			double q = stock.QualityOf(p);
			if (q < worstQ) { worstQ = q; worst = p; }
		}
		if (worst is not { } drop) return false;
		plan.TrySetStock(drop, plan.GetStock(drop) - 1);
		bool ok = plan.TrySetStock(pastry, plan.GetStock(pastry) + 1);
		Sync(plan, stock);
		return ok;
	}

	/// <summary>Makes the stock record's counts equal the plan's (call after the +/- buttons or when a day opens).</summary>
	public static void Sync(DayPlan plan, PastryStock stock)
	{
		foreach (var pastry in PastryRecipes.Pastries)
			if (stock.CountOf(pastry) != plan.GetStock(pastry))
				stock.SetPlain(pastry, plan.GetStock(pastry));
	}
}
