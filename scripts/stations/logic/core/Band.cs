using System;

/// <summary>A green zone on a meter. Min/Max are swapped if given reversed.</summary>
public readonly record struct Band
{
	public double Min { get; }
	public double Max { get; }

	public Band(double min, double max)
	{
		if (min <= max) { Min = min; Max = max; }
		else { Min = max; Max = min; }
	}

	public double Center => (Min + Max) / 2;
	public double Width => Max - Min;

	/// <summary>Inclusive at both ends.</summary>
	public bool Contains(double v) => v >= Min && v <= Max;

	/// <summary>Same centre, width times factor. factor &lt;= 0 gives a zero-width band at the centre (never inverted).</summary>
	public Band Scale(double factor)
	{
		var c = Center;
		if (!(factor > 0)) return new Band(c, c);
		var half = Width * factor / 2;
		return new Band(c - half, c + half);
	}
}
