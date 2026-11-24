using System;

/// <summary>Score (0..100) of one finished step. Models always create results with <see cref="Of"/>.</summary>
public readonly record struct StepResult(StepId Step, double Score)
{
	/// <summary>Clamps the score to 0..100 (NaN becomes 0).</summary>
	public static StepResult Of(StepId step, double score) =>
		new(step, double.IsNaN(score) ? 0 : Math.Clamp(score, 0, 100));
}
