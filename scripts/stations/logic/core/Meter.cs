using System;

/// <summary>A value that rises while held (optionally slower above a point), clamped to a range.</summary>
public sealed class Meter
{
	private readonly double _rate, _slowFrom, _slowFactor;

	public Meter(double min, double max, double ratePerSecond, double slowFrom = double.NaN, double slowFactor = 1.0)
	{
		if (max < min) (min, max) = (max, min);
		Min = min; Max = max; _rate = ratePerSecond; _slowFrom = slowFrom; _slowFactor = slowFactor;
		Value = min;
	}

	public double Value { get; private set; }
	public double Min { get; }
	public double Max { get; }
	public bool Holding { get; private set; }

	public void Hold() => Holding = true;
	public void Release() => Holding = false;

	/// <summary>Advances the value while held. The rate (slow zone or not) is chosen from the value at the START of the tick,
	/// so one large dt that crosses slowFrom still runs entirely at the old rate. Use small steps (per frame) for accuracy.</summary>
	public void Tick(double dt)
	{
		if (!(dt > 0) || !Holding) return;
		var rate = !double.IsNaN(_slowFrom) && Value >= _slowFrom ? _rate * _slowFactor : _rate;
		Value = Math.Clamp(Value + rate * dt, Min, Max);
	}

	public void Add(double amount) => Value = Math.Clamp(Value + amount, Min, Max);

	public double Stop() { Holding = false; return Value; }

	public void Reset(double value = double.NaN)
	{
		Holding = false;
		Value = double.IsNaN(value) ? Min : Math.Clamp(value, Min, Max);
	}

	public double Score(Band band, double falloff) => ScoreOf(Value, band, falloff);

	public bool IsOver(double warnFrom) => Value >= warnFrom;

	/// <summary>100 inside the band, linear to 0 over <paramref name="falloff"/> outside it, 0 beyond. falloff &lt;= 0 is a hard step.</summary>
	public static double ScoreOf(double value, Band band, double falloff)
	{
		if (band.Contains(value)) return 100;
		var d = value < band.Min ? band.Min - value : value - band.Max;
		if (!(falloff > 0)) return 0;
		return Math.Max(0, 100 * (1 - d / falloff));
	}
}
