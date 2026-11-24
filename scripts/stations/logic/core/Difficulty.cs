using System;
using System.Collections.Generic;

/// <summary>Band/radius scaling from the week, owned upgrades and Relaxed mode.</summary>
public sealed class Difficulty
{
	public const double WeeklyShrink = 0.05, MinBandScale = 0.60, UpgradeScale = 1.25, RelaxedScale = 2.0;
	public const int DaysPerWeek = 7;

	private readonly HashSet<StationUpgrade> _upgrades;
	private readonly int _day;

	public Difficulty(int day, IReadOnlyCollection<StationUpgrade> upgrades, bool relaxed)
	{
		_day = day;
		_upgrades = new HashSet<StationUpgrade>(upgrades);
		Relaxed = relaxed;
		Week = WeekOf(day);
	}

	public int Week { get; }
	public bool Relaxed { get; }

	/// <summary>(day - 1) / 7; days below 1 count as week 0.</summary>
	public static int WeekOf(int day) => Math.Max(0, day - 1) / DaysPerWeek;

	public static Difficulty Default { get; } = new(1, Array.Empty<StationUpgrade>(), false);

	private static StationUpgrade? UpgradeFor(StepId step) => step switch
	{
		StepId.Grind => StationUpgrade.GrinderScale,
		StepId.Tamp => StationUpgrade.LevellingTamper,
		StepId.Steam => StationUpgrade.ThermometerClip,
		StepId.Bake => StationUpgrade.OvenLight,
		_ => null,
	};

	public double ScaleFor(StepId step)
	{
		double s = Math.Max(MinBandScale, 1 - WeeklyShrink * Week);
		var up = UpgradeFor(step);
		if (up is { } u && _upgrades.Contains(u)) s *= UpgradeScale;
		if (Relaxed) s *= RelaxedScale;
		return s;
	}

	public Band Apply(StepId step, Band baseBand) => baseBand.Scale(ScaleFor(step));

	public double ScaleRadius(StepId step, double baseRadius) => baseRadius * ScaleFor(step);
}
