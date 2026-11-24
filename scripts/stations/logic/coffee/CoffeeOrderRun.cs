using System;
using System.Collections.Generic;

/// <summary>
/// Runs one drink through its steps in order. Step models are created lazily when their step becomes current
/// (null before that, and null for steps the drink does not use). Submit only accepts the current step's result.
/// </summary>
public sealed class CoffeeOrderRun
{
	private readonly Difficulty _d;
	private readonly Random _rng;
	private readonly bool _extraFoam;
	private readonly PourPattern _pattern;
	private readonly List<StepResult> _results = new();
	private int _index;
	private TampQuality _tampQuality = TampQuality.Tamped;

	public CoffeeOrderRun(ItemId drink, Difficulty d, Random rng, bool extraFoam = false, PourPattern pattern = PourPattern.Blob)
	{
		if (!DrinkSteps.UsesSteps(drink)) throw new ArgumentException($"{drink} has no station steps.", nameof(drink));
		Drink = drink; _d = d; _rng = rng; _extraFoam = extraFoam; _pattern = pattern;
		Steps = DrinkSteps.For(drink);
		StartCurrent();
	}

	public ItemId Drink { get; }
	public IReadOnlyList<StepId> Steps { get; }
	public IReadOnlyList<StepResult> Results => _results;
	public bool IsDone => _index >= Steps.Count;
	/// <summary>The step being played; the last step once the run is done.</summary>
	public StepId Current => Steps[Math.Min(_index, Steps.Count - 1)];
	public double DoseGrams { get; private set; }

	public GrindModel Grind { get; private set; }
	public TampModel Tamp { get; private set; }
	public ShotModel Shot { get; private set; }
	public WhiskModel Whisk { get; private set; }
	public SteamModel Steam { get; private set; }
	public PourModel Pour { get; private set; }

	/// <summary>Accepts the result of the current step and moves on. Returns false (ignored) for any other step or when done.</summary>
	public bool Submit(StepResult r)
	{
		if (IsDone || r.Step != Current) return false;
		_results.Add(r);
		if (r.Step == StepId.Grind) DoseGrams = Grind?.Grams ?? 0;
		if (r.Step == StepId.Tamp) _tampQuality = TampModel.QualityOf(r.Score);
		_index++;
		if (!IsDone) StartCurrent();
		return true;
	}

	/// <summary>OrderScore over all steps, 0..100. Throws until the run is done.</summary>
	public double FinalScore =>
		IsDone ? OrderScore.Compute(Steps, _results) : throw new InvalidOperationException("The order is not finished.");

	private void StartCurrent()
	{
		switch (Current)
		{
			case StepId.Grind: Grind = new GrindModel(_d); break;
			case StepId.Tamp: Tamp = new TampModel(_d, _rng); break;
			case StepId.Pull: Shot = new ShotModel(_d, DoseGrams, _tampQuality); break;
			case StepId.Whisk: Whisk = new WhiskModel(_d); break;
			case StepId.Steam: Steam = new SteamModel(_d, Drink, _extraFoam); break;
			case StepId.Pour: Pour = new PourModel(_d, _pattern); break;
		}
	}
}
