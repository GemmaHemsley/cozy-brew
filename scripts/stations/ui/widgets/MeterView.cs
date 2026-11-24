using Godot;

/// <summary>
/// A meter drawn in code from plain numbers: Espresso frame, Cream track, a Matcha target band, an optional Apricot warning band
/// (from <c>warnFrom</c> to the end), a Latte fill up to the value, and a Milk marker line at the value.
/// Horizontal fills left to right; <see cref="Vertical"/> fills bottom to top. Bands underneath the fill show in darker colours
/// so the player still sees what they passed. Values outside min..max are clamped; a zero-width range draws an empty meter.
/// Godot note: _Draw runs when the control asks for a repaint (QueueRedraw); everything is drawn with whole-pixel rectangles.
/// </summary>
public partial class MeterView : Control
{
	private double _min, _max = 1, _value, _bandMin, _bandMax, _warnFrom = double.NaN;
	private bool _vertical;

	public bool Vertical
	{
		get => _vertical;
		set { _vertical = value; QueueRedraw(); }
	}
	public double Value => _value;
	public double Min => _min;
	public double Max => _max;
	public double BandMin => _bandMin;
	public double BandMax => _bandMax;
	public double WarnFrom => _warnFrom;

	public MeterView() { MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new Vector2(12, 12); }

	public void Set(double min, double max, double value, double bandMin, double bandMax, double warnFrom = double.NaN)
	{
		_min = min; _max = max; _value = value; _bandMin = bandMin; _bandMax = bandMax; _warnFrom = warnFrom;
		QueueRedraw();
	}

	/// <summary>Position along the meter (0..1, clamped) of a value; 0 when the range is empty or the value is NaN.</summary>
	public double Fraction(double v)
	{
		double span = _max - _min;
		if (!(span > 0) || double.IsNaN(v)) return 0;
		return System.Math.Clamp((v - _min) / span, 0, 1);
	}

	public override void _Draw()
	{
		int w = Mathf.RoundToInt(Size.X), h = Mathf.RoundToInt(Size.Y);
		if (w < 3 || h < 3) return;
		DrawRect(new Rect2(0, 0, w, h), Palette.Espresso);
		int iw = w - 2, ih = h - 2;
		DrawRect(new Rect2(1, 1, iw, ih), Palette.Cream);
		int length = _vertical ? ih : iw;
		int fillEnd = Mathf.RoundToInt((float)Fraction(_value) * length);

		if (!double.IsNaN(_warnFrom))
			Band(Fraction(_warnFrom), 1.0, length, fillEnd, Palette.Apricot, Palette.Cherry);
		if (!double.IsNaN(_bandMin) && !double.IsNaN(_bandMax) && _bandMax > _bandMin)
			Band(Fraction(_bandMin), Fraction(_bandMax), length, fillEnd, Palette.Matcha, Palette.Fern);

		// Latte fill below the value wherever no band covers it, then the Milk marker line on top.
		if (fillEnd > 0) FillGaps(fillEnd);
		int m = System.Math.Clamp(fillEnd, 0, length - 1);
		DrawSeg(System.Math.Max(0, m - 1), System.Math.Min(length, m + 2), Palette.Milk);
		DrawSeg(System.Math.Max(0, m - 1), System.Math.Max(0, m - 1) + 1, Palette.Espresso);
		DrawSeg(System.Math.Min(length, m + 2) - 1, System.Math.Min(length, m + 2), Palette.Espresso);
	}

	// Paints Latte under the fill first would hide bands, so bands are drawn with their own dark/bright split and the
	// uncovered part of the fill is painted here after them, skipping the band spans.
	private void FillGaps(int fillEnd)
	{
		int length = _vertical ? Mathf.RoundToInt(Size.Y) - 2 : Mathf.RoundToInt(Size.X) - 2;
		bool[] covered = new bool[fillEnd];
		void Mark(double f0, double f1)
		{
			int a = Mathf.RoundToInt((float)f0 * length), b = Mathf.RoundToInt((float)f1 * length);
			if (b <= a) b = a + 1;
			for (int i = System.Math.Max(0, a); i < System.Math.Min(fillEnd, b); i++) covered[i] = true;
		}
		if (!double.IsNaN(_warnFrom)) Mark(Fraction(_warnFrom), 1.0);
		if (!double.IsNaN(_bandMin) && !double.IsNaN(_bandMax) && _bandMax > _bandMin) Mark(Fraction(_bandMin), Fraction(_bandMax));
		int start = -1;
		for (int i = 0; i <= fillEnd; i++)
		{
			bool gap = i < fillEnd && !covered[i];
			if (gap && start < 0) start = i;
			else if (!gap && start >= 0) { DrawSeg(start, i, Palette.Latte); start = -1; }
		}
	}

	private void Band(double f0, double f1, int length, int fillEnd, Color bright, Color dark)
	{
		int a = Mathf.RoundToInt((float)f0 * length), b = Mathf.RoundToInt((float)f1 * length);
		if (b <= a) b = a + 1;
		int split = System.Math.Clamp(fillEnd, a, b);
		if (split < b) DrawSeg(split, b, bright);
		if (split > a) DrawSeg(a, split, dark);
	}

	/// <summary>Fills the span [from, to) along the meter's long axis, inside the frame.</summary>
	private void DrawSeg(int from, int to, Color color)
	{
		if (to <= from) return;
		int iw = Mathf.RoundToInt(Size.X) - 2, ih = Mathf.RoundToInt(Size.Y) - 2;
		var rect = _vertical ? new Rect2(1, 1 + ih - to, iw, to - from) : new Rect2(1 + from, 1, to - from, ih);
		DrawRect(rect, color);
	}
}
