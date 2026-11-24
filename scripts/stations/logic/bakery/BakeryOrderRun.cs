using System;
using System.Collections.Generic;

/// <summary>Made-to-order pastry: Mix, then Bake, then Top.</summary>
public sealed class BakeryOrderRun
{
	private readonly List<StepResult> _results = new();
	private static readonly StepId[] Order = { StepId.Mix, StepId.Bake, StepId.Top };

	public BakeryOrderRun(ItemId pastry, Difficulty d, Random rng, ToppingKind? topping = null)
	{
		Pastry = pastry;
		Mix = new MixModel(d, pastry);
		Topping = new ToppingModel(d, pastry, topping ?? PastryRecipes.ToppingsFor(pastry)[0], rng);
	}

	public ItemId Pastry { get; }
	public IReadOnlyList<StepId> Steps => Order;
	public MixModel Mix { get; }
	public ToppingModel Topping { get; }
	public bool IsDone => _results.Count == Order.Length;
	public StepId Current => IsDone ? Order[^1] : Order[_results.Count];

	/// <summary>Accepts only the result for the current step; false otherwise.</summary>
	public bool Submit(StepResult r)
	{
		if (IsDone || r.Step != Current) return false;
		_results.Add(r);
		return true;
	}

	/// <summary>0..100 via OrderScore (Mix 30, Bake 40, Top 30). Throws until all three steps are submitted.</summary>
	public double FinalScore
	{
		get
		{
			if (!IsDone) throw new InvalidOperationException("Order is not finished.");
			return OrderScore.Compute(Order, _results);
		}
	}
}
