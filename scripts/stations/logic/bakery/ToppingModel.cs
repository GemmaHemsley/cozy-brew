using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Top screen: one scored topping per order. All coordinates are normalised 0..1 over the pastry sprite.</summary>
public sealed class ToppingModel
{
	public const double DrizzleHitRadius = 0.08, DrizzleSpillRadius = 0.14;
	public const int DrizzleGhostPoints = 24;
	public const double DustBandMin = 0.60, DustBandMax = 0.85, DustFalloff = 0.30;
	/// <summary>Assumption: dust coverage gained per second of hovering.</summary>
	public const double DustRatePerSecond = 0.25;
	public const double PlaceHitRadius = 0.25, PlaceExtraClickPenalty = 5;
	public const int StreuselSpotCount = 5, BerrySpotCount = 6;
	public const double PlaceJitter = 0.05;

	private static readonly Pt[] StreuselBase = { new(0.25, 0.25), new(0.75, 0.25), new(0.5, 0.5), new(0.25, 0.75), new(0.75, 0.75) };
	private static readonly Pt[] BerryBase =
		{ new(0.25, 0.3), new(0.5, 0.25), new(0.75, 0.3), new(0.25, 0.7), new(0.5, 0.75), new(0.75, 0.7) };

	private readonly Difficulty _d;
	private readonly TracePath _trace;
	private readonly Meter _dust;
	private readonly Band _dustBand;
	private readonly List<Pt> _spots = new();
	private readonly bool[] _hit;
	private readonly double _placeRadius;
	private int _extra;

	public ToppingModel(Difficulty d, ItemId pastry, ToppingKind kind, Random rng)
	{
		if (!PastryRecipes.ToppingsFor(pastry).Contains(kind))
			throw new ArgumentException($"{kind} is not a topping for {pastry}.", nameof(kind));
		_d = d; Kind = kind;
		var ghost = new List<Pt>();
		_hit = Array.Empty<bool>();
		switch (kind)
		{
			case ToppingKind.Drizzle:
				ghost.AddRange(MakeGhost(rng.Next(3)));
				_trace = new TracePath(ghost, d.ScaleRadius(StepId.Top, DrizzleHitRadius), d.ScaleRadius(StepId.Top, DrizzleSpillRadius));
				break;
			case ToppingKind.Dust:
				_dust = new Meter(0, 1, 0);
				_dustBand = d.Apply(StepId.Top, new Band(DustBandMin, DustBandMax));
				break;
			default:
				foreach (var b in kind == ToppingKind.Streusel ? StreuselBase : BerryBase)
					_spots.Add(new Pt(Jitter(b.X, rng), Jitter(b.Y, rng)));
				_hit = new bool[_spots.Count];
				_placeRadius = d.ScaleRadius(StepId.Top, PlaceHitRadius);
				break;
		}
		Ghost = ghost;
	}

	private static double Jitter(double v, Random rng) => Math.Clamp(v + (rng.NextDouble() * 2 - 1) * PlaceJitter, 0, 1);

	// Three wavy lines across the pastry; shape 0..2 differ in frequency and phase.
	private static IEnumerable<Pt> MakeGhost(int shape)
	{
		double cycles = shape switch { 0 => 1.5, 1 => 2.5, _ => 2.0 };
		double sign = shape == 2 ? -1 : 1;
		for (int i = 0; i < DrizzleGhostPoints; i++)
		{
			double t = i / (double)(DrizzleGhostPoints - 1);
			yield return new Pt(0.1 + 0.8 * t, 0.5 + sign * 0.3 * Math.Sin(t * cycles * 2 * Math.PI));
		}
	}

	public ToppingKind Kind { get; }
	public IReadOnlyList<Pt> Ghost { get; }
	public IReadOnlyList<Pt> Spots => _spots;
	public int SpotsHit { get { int n = 0; foreach (var h in _hit) if (h) n++; return n; } }
	public int ExtraClicks => _extra;
	public Band DustBand => _dustBand;

	public void DrizzleSample(Pt p) => _trace?.AddSample(p);

	public void DustAdd(double dt)
	{
		if (_dust == null || !(dt > 0)) return;
		_dust.Add(DustRatePerSecond * dt);
	}

	public double Coverage => _dust?.Value ?? 0;

	/// <summary>Place: a click takes the nearest unmarked spot within the hit radius; anything else is an extra click.</summary>
	public void Click(Pt p)
	{
		if (_spots.Count == 0) return;
		int best = -1; double bestD = double.MaxValue;
		for (int i = 0; i < _spots.Count; i++)
		{
			if (_hit[i]) continue;
			double dx = _spots[i].X - p.X, dy = _spots[i].Y - p.Y, dist = Math.Sqrt(dx * dx + dy * dy);
			if (dist <= _placeRadius && dist < bestD) { best = i; bestD = dist; }
		}
		if (best >= 0) _hit[best] = true; else _extra++;
	}

	public StepResult Finish()
	{
		double s = Kind switch
		{
			ToppingKind.Drizzle => _trace.Score,
			ToppingKind.Dust => Meter.ScoreOf(_dust.Value, _dustBand, DustFalloff),
			_ => 100.0 * SpotsHit / _spots.Count - PlaceExtraClickPenalty * _extra,
		};
		return StepResult.Of(StepId.Top, s);
	}
}
