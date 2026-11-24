using System;
using System.Collections.Generic;

/// <summary>Step results -> OrderScore -> stars and tip accuracy. No Godot, so it is unit tested.</summary>
public static class OrderEvaluator
{
	/// <summary>Converts what a station screen reports (the StepId name and a score) back to a StepResult. Throws ArgumentException for an unknown step name.</summary>
	public static StepResult ToResult(string stepName, double score) => StepResult.Of(Enum.Parse<StepId>(stepName), score);

	public static OrderOutcome Evaluate(IReadOnlyCollection<StepId> required, IReadOnlyCollection<StepResult> results)
	{
		double score = OrderScore.Compute(required, results);
		return new OrderOutcome(score, StarRating.FromScore(score), QualityMap.ToAccuracy(score));
	}
}
