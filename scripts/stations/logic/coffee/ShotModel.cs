using System;

/// <summary>
/// Click to start, click to stop the espresso pull. The whole stop window (and the tiger end) shifts
/// with the dose and the tamp quality: under-dosed or badly tamped shots run faster.
/// </summary>
public sealed class ShotModel
{
	public const double DarkEndSeconds = 8;
	public const double TigerEndSeconds = 30;
	public const double PullBandMin = 25, PullBandMax = 30;
	public const double PullFalloffSeconds = 6;
	public const double NominalDoseGrams = 18;
	public const double DoseShiftSecondsPerGram = 1.5;
	public const double UnevenShiftSeconds = -3, ChannelShiftSeconds = -6;
	public const double ChannelFlickerFromSeconds = 12;
	public const int ChannelFlickerEvery = 4;
	public const double StreamFramesPerSecond = 8;
	public const int StreamFrameCount = 4;
	public const int CupFillMax = 4;

	private readonly TampQuality _tamp;

	public ShotModel(Difficulty d, double doseGrams, TampQuality tamp)
	{
		_tamp = tamp;
		var shift = (doseGrams - NominalDoseGrams) * DoseShiftSecondsPerGram + tamp switch
		{
			TampQuality.Uneven => UnevenShiftSeconds,
			TampQuality.Channel => ChannelShiftSeconds,
			_ => 0,
		};
		var nominal = d.Apply(StepId.Pull, new Band(PullBandMin, PullBandMax));   // scaled about its own centre
		Window = new Band(nominal.Min + shift, nominal.Max + shift);
		TigerEnd = TigerEndSeconds + shift;                                         // not scaled by difficulty
	}

	public bool Running { get; private set; }
	public double Elapsed { get; private set; }
	public Band Window { get; }
	public double TigerEnd { get; }

	private int FrameCounter => (int)Math.Floor(Elapsed * StreamFramesPerSecond);
	public int StreamFrame => FrameCounter % StreamFrameCount;

	/// <summary>Channel from 12 s: the stream flickers.</summary>
	public bool Flickering => _tamp == TampQuality.Channel && Elapsed >= ChannelFlickerFromSeconds;

	/// <summary>Stage by time; while Flickering, one frame in 4 shows Blonde instead of the real stage.</summary>
	public StreamStage Stage
	{
		get
		{
			if (Elapsed < DarkEndSeconds) return StreamStage.Dark;
			if (Elapsed >= TigerEnd) return StreamStage.Blonde;
			if (Flickering && FrameCounter % ChannelFlickerEvery == ChannelFlickerEvery - 1) return StreamStage.Blonde;
			return StreamStage.Tiger;
		}
	}

	public int CupFill => (int)Math.Clamp(Math.Floor(CupFillMax * Elapsed / Math.Max(TigerEnd, 1)), 0, CupFillMax);

	public void Start() { Running = true; }

	public void Tick(double dt)
	{
		if (Running && dt > 0) Elapsed += dt;
	}

	/// <summary>Stops the pull. Stopping before the Tiger stage starts scores 0.</summary>
	public StepResult Stop()
	{
		Running = false;
		var score = Elapsed < DarkEndSeconds ? 0 : Meter.ScoreOf(Elapsed, Window, PullFalloffSeconds);
		return StepResult.Of(StepId.Pull, score);
	}
}
