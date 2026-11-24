using System;
using System.Collections.Generic;

/// <summary>Pour latte art: trace the ghost pattern (unit circle, y down) while the cup fills.</summary>
public sealed class PourModel
{
	public const double PourHitRadius = 0.12, PourSpillRadius = 0.20;
	public const double MilkVisibleFill = 0.5;
	public const double PourFillPerSecond = 0.2;       // full cup in 5 s
	public const double GhostMaxRadius = 0.85;          // patterns are scaled to fit inside this
	public const double BlobRadius = 0.40;
	public const int BlobPoints = 24, StemPoints = 12, ArcPoints = 14, HeartPoints = 48, RosettaPairs = 5, LeafPoints = 6;

	private readonly TracePath _trace;

	public PourModel(Difficulty d, PourPattern pattern)
	{
		Ghost = BuildGhost(pattern);
		_trace = new TracePath(Ghost, d.ScaleRadius(StepId.Pour, PourHitRadius), d.ScaleRadius(StepId.Pour, PourSpillRadius));
	}

	public IReadOnlyList<Pt> Ghost { get; }
	public double Fill { get; private set; }
	public bool MilkVisible => Fill >= MilkVisibleFill;
	public bool IsFull => Fill >= 1;

	/// <summary>Adds a sample at pos (unit circle coordinates) and fills the cup. Ignored once full or if dt &lt;= 0.</summary>
	public void Pour(Pt pos, double dt)
	{
		if (!(dt > 0) || IsFull) return;
		_trace.AddSample(pos);
		Fill = Math.Min(1, Fill + PourFillPerSecond * dt);
	}

	public StepResult Finish() => StepResult.Of(StepId.Pour, _trace.Score);

	// ---- ghost shapes: built from simple curves then scaled to fit GhostMaxRadius
	private static IReadOnlyList<Pt> BuildGhost(PourPattern p)
	{
		var pts = new List<Pt>();
		switch (p)
		{
			case PourPattern.Blob:
				// a filled disc as a spiral from the centre outwards
				for (int i = 0; i < BlobPoints; i++)
				{
					double t = (i + 1) / (double)BlobPoints, r = BlobRadius * Math.Sqrt(t), a = i * 2.4;
					pts.Add(new Pt(r * Math.Cos(a), r * Math.Sin(a)));
				}
				pts.Add(new Pt(0, 0));
				return pts;
			case PourPattern.Heart:
				for (int i = 0; i < HeartPoints; i++)
				{
					double t = i * 2 * Math.PI / HeartPoints;
					double x = 16 * Math.Pow(Math.Sin(t), 3);
					double y = -(13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t));   // tip points down
					pts.Add(new Pt(x, y));
				}
				break;
			case PourPattern.Tulip:
				Stem(pts);
				for (int k = 0; k < 3; k++)   // three stacked cups, narrowing upwards
				{
					double cy = -0.1 - 0.3 * k, rad = 0.55 - 0.12 * k;
					for (int i = 0; i < ArcPoints; i++)
					{
						double a = Math.PI * (i / (double)(ArcPoints - 1));   // lower half circle
						pts.Add(new Pt(rad * Math.Cos(a), cy + rad * 0.5 * Math.Sin(a)));
					}
				}
				break;
			default:   // Rosetta: a stem with angled leaves down both sides
				Stem(pts);
				for (int k = 0; k < RosettaPairs; k++)
				{
					double y = 0.5 - 0.3 * k, w = 0.6 - 0.08 * k;
					for (int i = 1; i <= LeafPoints; i++)
					{
						double f = i / (double)LeafPoints;
						pts.Add(new Pt(w * f, y - 0.25 * f));
						pts.Add(new Pt(-w * f, y - 0.25 * f));
					}
				}
				break;
		}
		return Fit(pts);
	}

	private static void Stem(List<Pt> pts)
	{
		for (int i = 0; i < StemPoints; i++) pts.Add(new Pt(0, 0.8 - 1.5 * i / (StemPoints - 1)));
	}

	/// <summary>Scales about the origin so the farthest point sits at GhostMaxRadius.</summary>
	private static IReadOnlyList<Pt> Fit(List<Pt> pts)
	{
		double max = 0;
		foreach (var q in pts) max = Math.Max(max, Math.Sqrt(q.X * q.X + q.Y * q.Y));
		double s = max > 0 ? GhostMaxRadius / max : 1;
		var res = new Pt[pts.Count];
		for (int i = 0; i < res.Length; i++) res[i] = new Pt(pts[i].X * s, pts[i].Y * s);
		return res;
	}
}
