using Godot;

/// <summary>A small key-cap label ("Space", "Arrows", "Q/E") drawn in code: Milk face, Espresso outline, Walnut text, 1 px shadow.</summary>
public partial class KeyChip : Control
{
	/// <summary>Chip height: 1 px outline + face tall enough for the 12 px font's descenders + outline/shadow row.</summary>
	public const int ChipHeight = 16;

	private string _text = "";

	public string Text
	{
		get => _text;
		set
		{
			_text = value ?? "";
			RefreshSize();
			QueueRedraw();
		}
	}

	public KeyChip() { MouseFilter = MouseFilterEnum.Ignore; RefreshSize(); }

	public override void _Ready() => RefreshSize();

	private Font TextFont => GetThemeFont("font", "Label");

	private void RefreshSize()
	{
		float textWidth = TextFont?.GetStringSize(_text, HorizontalAlignment.Left, -1, CafeTheme.BodySize).X ?? _text.Length * 6;
		CustomMinimumSize = new Vector2(Mathf.Ceil(textWidth) + 6, ChipHeight);
		Size = CustomMinimumSize;
	}

	public override void _Draw()
	{
		int w = Mathf.RoundToInt(Size.X), h = Mathf.RoundToInt(Size.Y);
		DrawRect(new Rect2(0, 1, w, h - 1), Palette.Espresso);                 // outline + bottom shadow
		DrawRect(new Rect2(1, 1, w - 2, h - 3), Palette.Milk);                 // face
		var font = TextFont;
		if (font != null)
			DrawString(font, new Vector2(3, Mathf.Round(font.GetAscent(CafeTheme.BodySize)) - 1), _text, HorizontalAlignment.Left, -1, CafeTheme.BodySize, Palette.Walnut);
	}
}
