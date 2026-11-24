using Godot;

/// <summary>
/// Draws the tamp level's target ring and bubble over the bubble_level sprite. Centre of this control = centre of the level;
/// the bubble is the model's offset in pixels from that centre. Whole-pixel rectangles only.
/// Godot note: _Draw runs when QueueRedraw() asks for it.
/// </summary>
public partial class TampBubbleView : Control
{
	private Vector2 _bubble;
	private double _ring = 3.5;
	private bool _showBubble;

	public void Set(Vector2 bubble, double ringRadius, bool showBubble)
	{
		if (bubble == _bubble && ringRadius == _ring && showBubble == _showBubble) return;
		_bubble = bubble; _ring = ringRadius; _showBubble = showBubble;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var c = new Vector2(Mathf.Round(Size.X / 2), Mathf.Round(Size.Y / 2));
		int r = Mathf.CeilToInt((float)_ring);
		for (int y = -r; y <= r; y++)
			for (int x = -r; x <= r; x++)
			{
				float d = Mathf.Sqrt(x * x + y * y);
				if (Mathf.Abs(d - (float)_ring) < 0.6f) DrawRect(new Rect2(c + new Vector2(x, y), Vector2.One), Palette.Fern);
			}
		if (!_showBubble) return;
		var b = (c + _bubble).Round();
		DrawRect(new Rect2(b - new Vector2(2, 2), new Vector2(4, 4)), Palette.Espresso);
		DrawRect(new Rect2(b - new Vector2(1, 1), new Vector2(2, 2)), Palette.Milk);
	}
}
