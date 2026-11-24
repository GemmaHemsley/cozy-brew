using System;
using System.Collections.Generic;

public enum BakeStage { Raw, Under, Golden, Burnt }

public sealed record WaitingItem(ItemId Pastry, double MixQuality, int OrderId);

public sealed class BakeSlot
{
	internal BakeSlot(int orderId, ItemId pastry, double quality)
	{
		OrderId = orderId; Pastry = pastry; Quality = quality; Seconds = PastryRecipes.BakeSeconds(pastry);
	}
	public int OrderId { get; }
	public ItemId Pastry { get; }
	public double Seconds { get; }
	/// <summary>Mix score 0..100 carried through from the bowl.</summary>
	public double Quality { get; }
	public double Elapsed { get; internal set; }
	public double Fraction => Seconds <= 0 ? 0 : Math.Min(1, Elapsed / Seconds);
	public BakeStage Stage =>
		Fraction < Oven.UnderFrom ? BakeStage.Raw :
		Fraction < Oven.GoldenFrom ? BakeStage.Under :
		Fraction < Oven.BurntFrom ? BakeStage.Golden : BakeStage.Burnt;
}

/// <summary>Three-slot oven that keeps baking on every screen. Pure logic: the caller feeds Tick(dt).</summary>
public sealed class Oven
{
	public const int SlotCount = 3;
	public const double UnderFrom = 0.35, GoldenFrom = 0.64, BurntFrom = 0.93;
	public const double BakeBandMin = 0.64, BakeBandMax = 0.82;
	public const double UnderRampStartScore = 20, BurntEdgeScore = 50, BurntScore = 10;
	public const double AlmostDoneFrom = 0.60;
	public const double PrepOvenSpeed = 4;
	/// <summary>Tick is split into steps of at most this many game seconds so a huge dt cannot skip a stage.</summary>
	public const double MaxTickStepSeconds = 1;

	private readonly BakeSlot[] _slots = new BakeSlot[SlotCount];
	private readonly List<WaitingItem> _waiting = new();

	public Oven(Difficulty d)
	{
		var b = d.Apply(StepId.Bake, new Band(BakeBandMin, BakeBandMax));
		GoldenBand = new Band(Math.Max(b.Min, UnderFrom), Math.Min(b.Max, BurntFrom));
	}

	public IReadOnlyList<BakeSlot> Slots => _slots;
	public IReadOnlyList<WaitingItem> Waiting => _waiting;
	public Band GoldenBand { get; }
	public bool Paused { get; set; }
	public double SpeedMultiplier { get; set; } = 1;

	/// <summary>Raised from Pull with the finished slot (OrderId links back to its order) and the Bake score.</summary>
	public event Action<BakeSlot, StepResult> Pulled;

	public bool AnyAlmostDone
	{
		get { foreach (var s in _slots) if (s != null && s.Fraction >= AlmostDoneFrom) return true; return false; }
	}

	public bool Insert(int slot, ItemId pastry, double mixQuality, int orderId = 0)
	{
		if (slot < 0 || slot >= SlotCount || _slots[slot] != null || !PastryRecipes.IsPastry(pastry)) return false;
		_slots[slot] = new BakeSlot(orderId, pastry, Math.Clamp(mixQuality, 0, 100));
		return true;
	}

	public void Enqueue(ItemId pastry, double mixQuality, int orderId = 0)
	{
		if (!PastryRecipes.IsPastry(pastry)) throw new ArgumentException($"{pastry} is not a pastry.", nameof(pastry));
		_waiting.Add(new WaitingItem(pastry, Math.Clamp(mixQuality, 0, 100), orderId));
	}

	public bool InsertFromWaiting(int waitingIndex, int slot)
	{
		if (waitingIndex < 0 || waitingIndex >= _waiting.Count) return false;
		var w = _waiting[waitingIndex];
		if (!Insert(slot, w.Pastry, w.MixQuality, w.OrderId)) return false;
		_waiting.RemoveAt(waitingIndex);
		return true;
	}

	public StepResult? Pull(int slot, out BakeSlot pulled)
	{
		pulled = null;
		if (slot < 0 || slot >= SlotCount || _slots[slot] is not BakeSlot s) return null;
		_slots[slot] = null;
		pulled = s;
		var result = StepResult.Of(StepId.Bake, ScoreAt(s.Fraction));
		Pulled?.Invoke(s, result);
		return result;
	}

	public double ScoreAt(double fraction)
	{
		if (fraction < UnderFrom) return 0;
		if (fraction >= BurntFrom) return BurntScore;
		var b = GoldenBand;
		if (fraction < b.Min) return Lerp(UnderRampStartScore, 100, (fraction - UnderFrom) / (b.Min - UnderFrom));
		if (fraction <= b.Max) return 100;
		return Lerp(100, BurntEdgeScore, (fraction - b.Max) / (BurntFrom - b.Max));
	}

	private static double Lerp(double a, double b, double t) => a + (b - a) * Math.Clamp(t, 0, 1);

	public void Tick(double dt)
	{
		if (!(dt > 0) || Paused) return;
		double left = dt * SpeedMultiplier;
		while (left > 0)
		{
			double step = Math.Min(left, MaxTickStepSeconds);
			left -= step;
			foreach (var s in _slots)
				if (s != null) s.Elapsed = Math.Min(s.Seconds, s.Elapsed + step);
		}
	}

	public void Clear()
	{
		Array.Clear(_slots);
		_waiting.Clear();
	}
}
