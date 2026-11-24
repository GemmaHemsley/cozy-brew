using System;

/// <summary>Prep batch: Mix then Bake (no topping). The whole batch uses one oven slot.</summary>
public sealed class BatchBake
{
	public const int BatchSize = 4;

	private StepResult? _mix, _bake;

	public BatchBake(ItemId pastry, Difficulty d, Random rng)
	{
		_ = rng; // reserved so callers keep one constructor shape with BakeryOrderRun
		Pastry = pastry;
		Mix = new MixModel(d, pastry);
	}

	public ItemId Pastry { get; }
	public MixModel Mix { get; }
	public int Count => BatchSize;
	public bool IsDone => _bake != null;
	/// <summary>The Mix score to pass to Oven.Insert; null until SubmitMix.</summary>
	public double? MixQuality => _mix?.Score;

	public bool SubmitMix(StepResult r)
	{
		if (_mix != null || r.Step != StepId.Mix) return false;
		_mix = r; return true;
	}

	public bool SubmitBake(StepResult r)
	{
		if (_mix == null || _bake != null || r.Step != StepId.Bake) return false;
		_bake = r; return true;
	}

	/// <summary>0..100, Mix and Bake weights from OrderScore renormalised. Throws until done.</summary>
	public double Quality
	{
		get
		{
			if (!IsDone) throw new InvalidOperationException("Batch is not finished.");
			return OrderScore.Compute(new[] { StepId.Mix, StepId.Bake }, new[] { _mix.Value, _bake.Value });
		}
	}
}
