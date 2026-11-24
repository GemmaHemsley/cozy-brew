using System;

/// <summary>
/// Hold to press (pressure 0..1) while keeping a drifting level bubble inside a ring.
/// Score = pressureScore x levelScore / 100. The bubble position is in px relative to the level centre.
/// </summary>
public sealed class TampModel
{
	public const double TampPressureRate = 0.45;
	public const double TampBandMin = 0.62, TampBandMax = 0.80;
	public const double TampPressureFalloff = 0.25;
	public const double TampRingRadiusPx = 3.5;
	public const double TampLevelSizePx = 9;
	public const double TampLevelFalloffPx = 6;
	public const double BubbleDriftPxPerSecond = 6;
	public const double BubbleSteerPxPerSecond = 14;      // how fast a full steer input (1.0) moves the bubble
	public const double WobbleTurnRadPerSecond = 4;       // how fast the drift heading wanders
	public const double TampedMinScore = 70, UnevenMinScore = 40;

	private readonly Meter _pressure = new(0, 1, TampPressureRate);
	private readonly Band _band;
	private readonly Random _rng;
	private double _heading, _bx, _by, _steerX, _steerY;
	private bool _finished;

	public TampModel(Difficulty d, Random rng)
	{
		_rng = rng ?? throw new ArgumentNullException(nameof(rng));
		_band = d.Apply(StepId.Tamp, new Band(TampBandMin, TampBandMax));
		RingRadius = d.ScaleRadius(StepId.Tamp, TampRingRadiusPx);
		_heading = rng.NextDouble() * 2 * Math.PI;
	}

	public double Pressure => _pressure.Value;
	public Pt Bubble => new(_bx, _by);
	public double RingRadius { get; }
	public double LevelHalfSize => TampLevelSizePx / 2;
	public Band PressureBand => _band;

	public void Hold() => _pressure.Hold();

	/// <summary>Sets this frame's steering (-1..1 per axis). It is applied, then cleared, by the next Tick.</summary>
	public void Steer(double dx, double dy)
	{
		_steerX = Math.Clamp(dx, -1, 1);
		_steerY = Math.Clamp(dy, -1, 1);
	}

	public void Tick(double dt)
	{
		if (!(dt > 0) || _finished) return;
		_pressure.Tick(dt);
		_heading += (_rng.NextDouble() * 2 - 1) * WobbleTurnRadPerSecond * dt;
		_bx += Math.Cos(_heading) * BubbleDriftPxPerSecond * dt + _steerX * BubbleSteerPxPerSecond * dt;
		_by += Math.Sin(_heading) * BubbleDriftPxPerSecond * dt + _steerY * BubbleSteerPxPerSecond * dt;
		_steerX = _steerY = 0;
		var h = LevelHalfSize;
		_bx = Math.Clamp(_bx, -h, h);
		_by = Math.Clamp(_by, -h, h);
	}

	/// <summary>Valid after <see cref="Finish"/> (Tamped before that).</summary>
	public TampQuality Quality { get; private set; } = TampQuality.Tamped;

	public static TampQuality QualityOf(double score) =>
		score >= TampedMinScore ? TampQuality.Tamped : score >= UnevenMinScore ? TampQuality.Uneven : TampQuality.Channel;

	public StepResult Finish()
	{
		_pressure.Release();
		_finished = true;
		var dist = Math.Sqrt(_bx * _bx + _by * _by);
		var level = Meter.ScoreOf(dist, new Band(0, RingRadius), TampLevelFalloffPx);
		var press = _pressure.Score(_band, TampPressureFalloff);
		var r = StepResult.Of(StepId.Tamp, press * level / 100);
		Quality = QualityOf(r.Score);
		return r;
	}
}
