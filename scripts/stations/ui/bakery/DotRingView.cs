using Godot;

/// <summary>A dotted ellipse drawn in code (the Mix stir ring). One 1 px dot about every 4 px along the outline.</summary>
public partial class DotRingView : Control
{
	private bool _lit;

	/// <summary>Lit = bright (stirring is allowed); unlit = faint.</summary>
	public bool Lit
	{
		get => _lit;
		set { _lit = value; QueueRedraw(); }
	}

	public DotRingView() { MouseFilter = MouseFilterEnum.Ignore; }

	public override void _Draw()
	{
		// The ellipse fills this control's rectangle (control size = stir_ring rect from layout.json).
		var c = new Vector2(Mathf.Floor(Size.X / 2), Mathf.Floor(Size.Y / 2));
		float rx = Size.X / 2 - 1, ry = Size.Y / 2 - 1;
		if (rx < 2 || ry < 1) return;
		int dots = Mathf.Max(12, Mathf.RoundToInt(Mathf.Tau * (rx + ry) / 2 / 4));
		var colour = _lit ? Palette.Milk : new Color(Palette.Milk, 0.45f);
		for (int i = 0; i < dots; i++)
		{
			float a = Mathf.Tau * i / dots;
			var p = (c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry)).Round();
			DrawRect(new Rect2(p, Vector2.One), colour);
		}
	}
}
