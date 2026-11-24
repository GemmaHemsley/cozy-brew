using System;
using System.Collections.Generic;

/// <summary>
/// Quality of the pastries in the case (proposal P1). <see cref="DayPlan"/> only stores counts, so this parallel record keeps,
/// per pastry, how many there are and their running average quality 0..100. Store-bought stock (the +/- buttons) is
/// <see cref="DefaultStockQuality"/>. Walk-in orders call <see cref="Take"/> and feed quality / 100 as the tip accuracy.
/// </summary>
public sealed class PastryStock
{
	public const double DefaultStockQuality = 75;

	private sealed class Lot { public int Count; public double Quality = DefaultStockQuality; }
	private readonly Dictionary<ItemId, Lot> _lots = new();

	private Lot LotOf(ItemId p) { if (!_lots.TryGetValue(p, out var l)) _lots[p] = l = new Lot(); return l; }

	public int CountOf(ItemId p) => _lots.TryGetValue(p, out var l) ? l.Count : 0;

	/// <summary>Average quality of what is in the case (the default 75 when there is none).</summary>
	public double QualityOf(ItemId p) => _lots.TryGetValue(p, out var l) && l.Count > 0 ? l.Quality : DefaultStockQuality;

	/// <summary>
	/// Adds a batch. <paramref name="replacing"/> of the older units are thrown out first (a full case: the fresh batch takes their place),
	/// so the net change in count is <c>count - replacing</c>. The quality becomes the weighted average.
	/// </summary>
	public void AddBatch(ItemId p, int count, double quality, int replacing = 0)
	{
		if (count <= 0) return;
		var lot = LotOf(p);
		replacing = Math.Clamp(replacing, 0, lot.Count);
		int keep = lot.Count - replacing;
		quality = double.IsNaN(quality) ? DefaultStockQuality : Math.Clamp(quality, 0, 100);
		lot.Quality = (keep * lot.Quality + count * quality) / (keep + count);
		lot.Count = keep + count;
	}

	/// <summary>Makes the count equal <paramref name="count"/>: extra units are plain (quality 75), fewer units keep the average.</summary>
	public void SetPlain(ItemId p, int count)
	{
		count = Math.Max(0, count);
		var lot = LotOf(p);
		if (count > lot.Count)
			lot.Quality = (lot.Count * lot.Quality + (count - lot.Count) * DefaultStockQuality) / count;
		lot.Count = count;
		if (count == 0) lot.Quality = DefaultStockQuality;
	}

	/// <summary>Takes one pastry out and returns its quality 0..100 (the average). With none left it returns 75 and changes nothing.</summary>
	public double Take(ItemId p)
	{
		if (!_lots.TryGetValue(p, out var lot) || lot.Count <= 0) return DefaultStockQuality;
		double q = lot.Quality;
		lot.Count--;
		if (lot.Count == 0) lot.Quality = DefaultStockQuality;
		return q;
	}

	public void Clear() => _lots.Clear();
}
