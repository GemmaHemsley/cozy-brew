using System;
using System.Collections.Generic;
using System.Linq;

public enum BowlState { Dry, Streaky, Smooth, Tough }

/// <summary>Mix screen: add every ingredient, then stir circles until the batter is smooth.</summary>
public sealed class MixModel
{
	public const double StirPerCircle = 0.06, StirBandMin = 0.55, StirBandMax = 0.78, StirFalloff = 0.25;
	public const double DryBelow = 0.2, ToughFrom = 0.90;
	/// <summary>Assumption: a tough batter can never score above this, however wide the band is.</summary>
	public const double ToughMaxScore = 30;

	private readonly StirTracker _stir = new(StirPerCircle);
	private readonly List<Ingredient> _added = new();
	private readonly IReadOnlyList<Ingredient> _required;

	public MixModel(Difficulty d, ItemId pastry)
	{
		_required = PastryRecipes.IngredientsFor(pastry);
		Pastry = pastry;
		Band = d.Apply(StepId.Mix, new Band(StirBandMin, StirBandMax));
	}

	public ItemId Pastry { get; }
	public Band Band { get; }
	public IReadOnlyList<Ingredient> Added => _added;
	public bool IsReady => _added.Count == _required.Count;
	public double Value => _stir.Value;
	public int FullCircles => _stir.FullCircles;

	/// <summary>False (no penalty) when the ingredient is not in the recipe or is already in the bowl.</summary>
	public bool TryAdd(Ingredient i)
	{
		if (!_required.Contains(i) || _added.Contains(i)) return false;
		_added.Add(i);
		return true;
	}

	public void StirSample(Pt pos, Pt centre)
	{
		if (!IsReady) return;
		_stir.Sample(pos, centre);
	}

	private double ToughStart => Math.Max(ToughFrom, Band.Max);

	public BowlState Bowl =>
		Value >= ToughStart ? BowlState.Tough :
		Value < DryBelow ? BowlState.Dry :
		Value < Band.Min ? BowlState.Streaky : BowlState.Smooth;

	public StepResult Finish()
	{
		if (!IsReady) return StepResult.Of(StepId.Mix, 0);
		double s = Meter.ScoreOf(Value, Band, StirFalloff);
		if (Bowl == BowlState.Tough) s = Math.Min(s, ToughMaxScore);
		return StepResult.Of(StepId.Mix, s);
	}
}
