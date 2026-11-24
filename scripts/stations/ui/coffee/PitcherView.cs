using Godot;

/// <summary>
/// The cut-away milk pitcher: the shell sprite, then milk body and foam as rectangles inside the interior rectangle, then the steam wand. Numbers come from StationArtKeys (interior rect and wand x inside the 70x84 shell).
/// Depth 0 = wand at the foam surface, 1 = near the bottom. Godot note: _Draw runs when QueueRedraw() asks for a repaint.
/// </summary>
public partial class PitcherView : Control
{
	public const int MilkBodyPx = 36;
	public const double FoamPxPerCm = 12;
	public const int WandTipMargin = 4;

	private double _foamCm, _depth = 0.5, _bubbly;
	private SteamState _state = SteamState.Cold;
	private bool _showWand = true;

	public double FoamCm => _foamCm;

	/// <summary>Local y of the foam surface (top of foam).</summary>
	public int SurfaceY => InteriorBottom - MilkBodyPx - Mathf.RoundToInt((float)(_foamCm * FoamPxPerCm));
	private static int InteriorBottom => StationArtKeys.PitcherInteriorY + StationArtKeys.PitcherInteriorH;

	/// <summary>Local y of the wand tip for a depth 0..1 at the current foam level.</summary>
	public int TipY(double depth) => SurfaceY + Mathf.RoundToInt((float)(Mathf.Clamp(depth, 0, 1) * (InteriorBottom - WandTipMargin - SurfaceY)));

	/// <summary>Depth 0..1 for a local y (inverse of TipY).</summary>
	public double DepthAtY(double localY)
	{
		double span = InteriorBottom - WandTipMargin - SurfaceY;
		return span <= 0 ? 0 : Mathf.Clamp((localY - SurfaceY) / span, 0, 1);
	}

	public void Set(double foamCm, double depth, SteamState state, double bubblyFraction, bool showWand)
	{
		if (foamCm == _foamCm && depth == _depth && state == _state && bubblyFraction == _bubbly && showWand == _showWand) return;
		_foamCm = foamCm; _depth = depth; _state = state; _bubbly = bubblyFraction; _showWand = showWand;
		QueueRedraw();
	}

	public override void _Draw()
	{
		// The shell sprite is opaque inside, so it goes first and the milk is painted over its interior.
		DrawTexture(ArtCatalog.Get(StationArtKeys.PartMilkPitcherShell56x72), Vector2.Zero);
		int ix = StationArtKeys.PitcherInteriorX, iy = StationArtKeys.PitcherInteriorY, iw = StationArtKeys.PitcherInteriorW;
		int bottom = InteriorBottom;
		int milkTop = bottom - MilkBodyPx;
		int foamTop = SurfaceY;
		DrawRect(new Rect2(ix, iy, iw, milkTop - iy), Palette.Dusk);                     // the empty top of the pitcher
		DrawRect(new Rect2(ix, milkTop, iw, bottom - milkTop), _state == SteamState.Scald ? Palette.Peach : Palette.Milk);
		if (foamTop < milkTop) DrawRect(new Rect2(ix, foamTop, iw, milkTop - foamTop), Palette.Cream);
		// Sky ripples in the milk, and big Sky bubbles in the foam when it is bubbly.
		for (int i = 0; i < 4; i++)
			DrawRect(new Rect2(ix + 6 + (i % 2) * 12 + i * 3, milkTop + 5 + i * 7, 14 + (i % 3) * 4, 1), Palette.Sky);
		if (_bubbly > 0.05 && foamTop < milkTop)
			for (int i = 0; i < 5; i++)
				DrawRect(new Rect2(ix + 4 + i * 9, foamTop + 1 + (i % 2) * 2, 3, 3), Palette.Sky);
		if (!_showWand) return;
		int x = StationArtKeys.PitcherWandX, tip = TipY(_depth);
		DrawRect(new Rect2(x, 0, 2, tip), Palette.Dusk);
		DrawRect(new Rect2(x - 1, tip - 1, 4, 3), Palette.Espresso);
	}
}
