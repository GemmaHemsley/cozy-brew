/// <summary>Quality (0..100) of a prep batch from its Mix and Bake scores: the same weights as <see cref="BatchBake.Quality"/> (Mix 30, Bake 40, renormalised).</summary>
public static class BatchQuality
{
	public static double Of(double mixScore, double bakeScore) =>
		OrderScore.Compute(new[] { StepId.Mix, StepId.Bake }, new[] { StepResult.Of(StepId.Mix, mixScore), StepResult.Of(StepId.Bake, bakeScore) });
}
