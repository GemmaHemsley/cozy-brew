/// <summary>Matcha whisking: circles around the bowl centre fill a stir meter, like Mix's bowl.</summary>
public sealed class WhiskModel
{
	public const double WhiskPerCircle = 0.08;
	public const double WhiskBandMin = 0.55, WhiskBandMax = 0.78;
	public const double ClumpedFrom = 0.9;
	public const double StirFalloff = 0.25;

	private readonly StirTracker _stir = new(WhiskPerCircle);

	public WhiskModel(Difficulty d) { Band = d.Apply(StepId.Whisk, new Band(WhiskBandMin, WhiskBandMax)); }

	public double Value => _stir.Value;
	public Band Band { get; }
	public int FullCircles => _stir.FullCircles;
	/// <summary>Over-whisked (>= 0.9); scored by the same band falloff as any other overshoot.</summary>
	public bool Clumped => Value >= ClumpedFrom;

	public void Sample(Pt pos, Pt centre) => _stir.Sample(pos, centre);

	public StepResult Finish() => StepResult.Of(StepId.Whisk, Meter.ScoreOf(Value, Band, StirFalloff));
}
