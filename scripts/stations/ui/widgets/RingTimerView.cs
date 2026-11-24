using Godot;

/// <summary>
/// A round timer drawn in code: Cream face, a Matcha arc for the "good" window, a Cherry arc for "burnt", an Apricot progress arc
/// just inside, and a needle. All values are fractions of a full turn (0 = 12 o'clock, clockwise); inputs outside 0..1 are clamped,
/// and NaN counts as 0, so edge values never throw.
/// </summary>
public partial class RingTimerView : Control
{
	private double _progress, _greenFrom, _greenTo, _burntFrom = 1;

	public double Progress => _progress;
	public double GreenFrom => _greenFrom;
	public double GreenTo => _greenTo;
	public double BurntFrom => _burntFrom;

	public RingTimerView() { MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new Vector2(26, 26); }

	public void Set(double progress01, double greenFrom01, double greenTo01, double burntFrom01)
	{
		_progress = Clean(progress01);
		_greenFrom = Clean(greenFrom01);
		_greenTo = Clean(greenTo01);
		_burntFrom = Clean(burntFrom01);
		QueueRedraw();
	}

	private static double Clean(double v) => double.IsNaN(v) ? 0 : System.Math.Clamp(v, 0, 1);

	// Fraction of a turn to a Godot angle: Godot's 0 rad points right, so start at -90 degrees (up) and go clockwise.
	private static float Angle(double f) => (float)(-Mathf.Pi / 2 + f * Mathf.Tau);

	public override void _Draw()
	{
		float diameter = Mathf.Floor(Mathf.Min(Size.X, Size.Y));
		if (diameter < 8) return;
		var c = new Vector2(Mathf.Floor(Size.X / 2), Mathf.Floor(Size.Y / 2));
		float r = diameter / 2;
		DrawCircle(c, r, Palette.Espresso, true);
		DrawCircle(c, r - 1, Palette.Cream, true);
		float ring = r - 3; // centre line of the 3 px wide coloured arcs
		if (_greenTo > _greenFrom) DrawArc(c, ring, Angle(_greenFrom), Angle(_greenTo), 24, Palette.Matcha, 3, false);
		if (_burntFrom < 1) DrawArc(c, ring, Angle(_burntFrom), Angle(1), 24, Palette.Cherry, 3, false);
		if (_progress > 0) DrawArc(c, ring - 3, Angle(0), Angle(_progress), 24, Palette.Apricot, 2, false);
		float a = Angle(_progress);
		DrawLine(c, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r - 2), Palette.Espresso, 1, false);
		DrawCircle(c, 1.5f, Palette.Espresso, true);
	}
}
