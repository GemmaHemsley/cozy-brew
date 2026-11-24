using System;
using System.Collections.Generic;

/// <summary>
/// Shared circle counting for the whisk (WP-J) and mix bowl (WP-K).
/// Semantics: each Sample gives the angle of pos around centre. The change since the previous sample is
/// wrapped to (-pi, pi]; changes larger than maxStep radians are treated as a jump and ignored (the
/// reference angle just moves). The first accepted movement fixes the stir direction (either way round
/// works); movement the other way subtracts progress (floored at 0; at 0 the direction flips). When
/// progress reaches 2 pi a circle is complete: its roundness = clamp(1 - 2 x stddev(radius)/mean(radius)),
/// i.e. 1 for a constant radius and 0 once the radius varies by half its mean. Value adds
/// perCircle x roundness per circle, clamped 0..1. Samples at the centre (radius ~0) are ignored.
/// </summary>
public sealed class StirTracker
{
	private const double TwoPi = Math.PI * 2;
	private readonly double _perCircle, _maxStep;
	private readonly List<double> _radii = new();
	private double _lastAngle, _progress, _value;
	private bool _hasLast;
	private int _dir;

	public StirTracker(double perCircle, double maxStep = 0.5) { _perCircle = perCircle; _maxStep = maxStep; }

	public int FullCircles { get; private set; }
	/// <summary>Roundness (0..1) of the most recently completed circle; 0 before the first.</summary>
	public double Roundness { get; private set; }
	public double Value => Math.Clamp(_value, 0, 1);

	public void Sample(Pt pos, Pt centre)
	{
		double dx = pos.X - centre.X, dy = pos.Y - centre.Y;
		double r = Math.Sqrt(dx * dx + dy * dy);
		if (r < 1e-9) return;
		double angle = Math.Atan2(dy, dx);
		if (!_hasLast) { _lastAngle = angle; _hasLast = true; _radii.Add(r); return; }

		double delta = angle - _lastAngle;
		while (delta > Math.PI) delta -= TwoPi;
		while (delta <= -Math.PI) delta += TwoPi;
		_lastAngle = angle;
		if (Math.Abs(delta) > _maxStep || delta == 0) return;

		int sign = delta > 0 ? 1 : -1;
		if (_dir == 0) _dir = sign;
		if (sign == _dir) { _progress += Math.Abs(delta); _radii.Add(r); }
		else
		{
			_progress -= Math.Abs(delta);
			if (_progress <= 0) { _progress = 0; _dir = sign; _radii.Clear(); }
		}

		if (_progress >= TwoPi)
		{
			_progress -= TwoPi;
			FullCircles++;
			Roundness = RoundnessOf(_radii);
			_value += _perCircle * Roundness;
			_radii.Clear();
		}
	}

	private static double RoundnessOf(List<double> radii)
	{
		if (radii.Count < 2) return 0;
		double mean = 0; foreach (var r in radii) mean += r; mean /= radii.Count;
		double var = 0; foreach (var r in radii) var += (r - mean) * (r - mean); var /= radii.Count;
		return Math.Clamp(1 - 2 * Math.Sqrt(var) / mean, 0, 1);
	}

	public void Reset()
	{
		_radii.Clear(); _progress = 0; _value = 0; _hasLast = false; _dir = 0;
		FullCircles = 0; Roundness = 0;
	}
}
