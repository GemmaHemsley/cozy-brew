using Godot;

/// <summary>
/// The cup seen from above on the Milk screen: the cup sprite for a catalog key, an optional matcha disc (whisking and pouring
/// matcha), and an optional dotted guide ring (the whisk path). Centre = centre of the control.
/// </summary>
public partial class PourCupView : Control
{
	private string _key = StationArtKeys.PartMilkCupTopR34Crema;
	private bool _matcha;
	private int _guideRadius;

	public string Key => _key;

	public void Set(string artKey, bool matchaDisc, int guideRadius)
	{
		if (artKey == _key && matchaDisc == _matcha && guideRadius == _guideRadius) return;
		_key = artKey; _matcha = matchaDisc; _guideRadius = guideRadius;
		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawTexture(ArtCatalog.Get(_key), Vector2.Zero);
		var c = new Vector2(Mathf.Round(Size.X / 2), Mathf.Round(Size.Y / 2));
		if (_matcha)
			for (int y = -26; y <= 26; y++)
				for (int x = -26; x <= 26; x++)
					if (x * x + y * y <= 26 * 26) DrawRect(new Rect2(c + new Vector2(x, y), Vector2.One), Palette.Matcha);
		if (_guideRadius > 0)
			for (int a = 0; a < 48; a += 2)
			{
				double ang = a * Mathf.Tau / 48;
				var p = (c + new Vector2(Mathf.Cos((float)ang), Mathf.Sin((float)ang)) * _guideRadius).Round();
				DrawRect(new Rect2(p, Vector2.One), Palette.Cream);
			}
	}
}
