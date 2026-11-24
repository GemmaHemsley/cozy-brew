using System;
using System.Collections.Generic;

/// <summary>Compares the player's traced samples against a ghost path (pour pattern, drizzle line).</summary>
public sealed class TracePath
{
	private readonly Pt[] _ghost;
	private readonly double _hit, _spill;
	private readonly List<Pt> _samples = new();

	public TracePath(IReadOnlyList<Pt> ghost, double hitRadius, double spillRadius)
	{
		_ghost = new Pt[ghost.Count];
		for (int i = 0; i < _ghost.Length; i++) _ghost[i] = ghost[i];
		_hit = hitRadius; _spill = spillRadius;
	}

	public int SampleCount => _samples.Count;
	public void AddSample(Pt p) => _samples.Add(p);
	public void Clear() => _samples.Clear();

	private static double Dist(Pt a, Pt b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

	/// <summary>Fraction of ghost points with a sample within hitRadius (0 if no samples).</summary>
	public double Coverage
	{
		get
		{
			if (_samples.Count == 0 || _ghost.Length == 0) return 0;
			int hit = 0;
			foreach (var g in _ghost)
				foreach (var s in _samples)
					if (Dist(g, s) <= _hit) { hit++; break; }
			return (double)hit / _ghost.Length;
		}
	}

	/// <summary>Fraction of samples farther than spillRadius from every ghost point (0 if no samples). With an empty ghost and at least one sample, every sample is spill, so 1.
	/// Coverage, Spill and MeanDistance are O(ghost x samples) per read; read them once at the end of a step, not every frame.</summary>
	public double Spill
	{
		get
		{
			if (_samples.Count == 0) return 0;
			if (_ghost.Length == 0) return 1;
			int far = 0;
			foreach (var s in _samples) if (Nearest(s) > _spill) far++;
			return (double)far / _samples.Count;
		}
	}

	/// <summary>Mean over samples of the distance to the nearest ghost point (0 if none).</summary>
	public double MeanDistance
	{
		get
		{
			if (_samples.Count == 0 || _ghost.Length == 0) return 0;
			double sum = 0;
			foreach (var s in _samples) sum += Nearest(s);
			return sum / _samples.Count;
		}
	}

	/// <summary>100 x max(0, Coverage - Spill).</summary>
	public double Score => 100 * Math.Max(0, Coverage - Spill);

	private double Nearest(Pt s)
	{
		double best = double.MaxValue;
		foreach (var g in _ghost) best = Math.Min(best, Dist(g, s));
		return best;
	}
}
