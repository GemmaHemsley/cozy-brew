/// <summary>Hold to grind beans; release near 18 g. Slows down above 16 g and stops at 22 g.</summary>
public sealed class GrindModel
{
	public const double GrindRateGramsPerSecond = 2.4;
	public const double GrindSlowFromGrams = 16;
	public const double GrindSlowFactor = 0.40;
	public const double GrindMaxGrams = 22;
	public const double GrindBandMin = 17.5, GrindBandMax = 18.5;
	public const double GrindFalloffGrams = 4;

	private readonly Meter _meter = new(0, GrindMaxGrams, GrindRateGramsPerSecond, GrindSlowFromGrams, GrindSlowFactor);

	public GrindModel(Difficulty d) { Band = d.Apply(StepId.Grind, new Band(GrindBandMin, GrindBandMax)); }

	public double Grams => _meter.Value;
	public bool Holding => _meter.Holding;
	public Band Band { get; }

	public void Hold() => _meter.Hold();
	public void Release() => _meter.Release();
	public void Tick(double dt) => _meter.Tick(dt);

	/// <summary>Releases and scores the grams. Ends the step.</summary>
	public StepResult Finish()
	{
		_meter.Release();
		return StepResult.Of(StepId.Grind, _meter.Score(Band, GrindFalloffGrams));
	}
}
