using System.Collections.Generic;
using Godot;

/// <summary>
/// Everything the Top screen draws in code on top of the hero pastry: a hint arrow over the tool you need, faint place markers
/// (filled once hit), and sifted-sugar dots whose count follows the coverage. Positions are in this control's pixels
/// (the control covers the whole screen, so they are screen pixels).
/// </summary>
public partial class TopOverlay : Control
{
	public const int MaxDustDots = 60;
	private readonly List<Vector2> _spots = new();
	private readonly List<bool> _hit = new();
	private Color _spotColour = Palette.Honey;
	private Rect2 _target;
	private Rect2? _hint;
	private double _coverage;
	private int _time;
	private readonly List<Vector2> _ghost = new();

	public int SpotCount => _spots.Count;
	public int HitCount { get { int n = 0; foreach (var h in _hit) if (h) n++; return n; } }
	public int DustDotsShown => (int)System.Math.Round(System.Math.Clamp(_coverage, 0, 1) * MaxDustDots);
	public int GhostCount => _ghost.Count;
	public bool HintShown => _hint.HasValue;

	public TopOverlay() { MouseFilter = MouseFilterEnum.Ignore; }

	public void SetTarget(Rect2 target) { _target = target; QueueRedraw(); }
	public void SetSpots(IReadOnlyList<Vector2> normalised, Color colour)
	{
		_spots.Clear(); _hit.Clear();
		if (normalised != null) foreach (var s in normalised) { _spots.Add(s); _hit.Add(false); }
		_spotColour = colour;
		QueueRedraw();
	}
	public void MarkHit(int i) { if (i >= 0 && i < _hit.Count) { _hit[i] = true; QueueRedraw(); } }
	public int NearestUnhit(Vector2 normalised)
	{
		int best = -1; float bd = float.MaxValue;
		for (int i = 0; i < _spots.Count; i++)
		{
			if (_hit[i]) continue;
			float d = _spots[i].DistanceTo(normalised);
			if (d < bd) { bd = d; best = i; }
		}
		return best;
	}
	/// <summary>The dotted drizzle guide (screen pixels). Drawn here, not with TraceView's Honey ghost, because Honey vanishes on a golden muffin.</summary>
	public void SetGhost(IReadOnlyList<Vector2> pts)
	{
		_ghost.Clear();
		if (pts != null) _ghost.AddRange(pts);
		QueueRedraw();
	}
	public void SetCoverage(double c) { if (c != _coverage) { _coverage = c; QueueRedraw(); } }
	public void SetHint(Rect2? toolRect) { if (_hint == toolRect) return; _hint = toolRect; QueueRedraw(); }

	/// <summary>Wobbles the hint arrow by whole pixels (called from the screen's Tick).</summary>
	public void Animate(double seconds)
	{
		int t = (int)(seconds * 4);
		if (t != _time) { _time = t; if (_hint.HasValue) QueueRedraw(); }
	}

	public override void _Draw()
	{
		if (_hint is Rect2 h)
		{
			float bob = (_time % 2 == 0) ? 0 : 1;
			var tip = new Vector2(Mathf.Floor(h.Position.X + h.Size.X / 2), h.Position.Y - 3 + bob);
			DrawColoredPolygon(new[] { tip + new Vector2(-3, -4), tip + new Vector2(3, -4), tip }, Palette.Lamplight);
		}
		float carry = 0;
		for (int i = 0; i + 1 < _ghost.Count; i++)
		{
			var a = _ghost[i]; var b = _ghost[i + 1];
			float len = a.DistanceTo(b);
			if (len <= 0) continue;
			var dir = (b - a) / len;
			for (float d = carry; d < len; d += 3f)
			{
				var q = (a + dir * d).Round();
				DrawRect(new Rect2(q + new Vector2(0, 1), Vector2.One), Palette.Espresso);
				DrawRect(new Rect2(q, Vector2.One), Palette.Milk);
				carry = d + 3f - len;
			}
		}
		for (int i = 0; i < _spots.Count; i++)
		{
			var p = (_target.Position + _spots[i] * _target.Size).Round();
			if (_hit[i]) DrawRect(new Rect2(p - new Vector2(2, 2), new Vector2(4, 4)), _spotColour);
			else
			{
				var c = new Color(Palette.Milk, 0.7f);
				DrawRect(new Rect2(p - new Vector2(3, 0), new Vector2(7, 1)), c);
				DrawRect(new Rect2(p - new Vector2(0, 3), new Vector2(1, 7)), c);
			}
		}
		// Sifted sugar: a fixed scatter (golden-angle spiral) so dots appear in the same places each time.
		for (int i = 0; i < DustDotsShown; i++)
		{
			float a = i * 2.39996f, r = Mathf.Sqrt((i + 0.5f) / MaxDustDots);
			var p = _target.GetCenter() + new Vector2(Mathf.Cos(a) * r * _target.Size.X / 2, Mathf.Sin(a) * r * _target.Size.Y / 2);
			DrawRect(new Rect2(p.Round(), Vector2.One), Palette.Milk);
		}
	}
}
