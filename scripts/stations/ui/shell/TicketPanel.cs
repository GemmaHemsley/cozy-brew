using Godot;

/// <summary>
/// The order ticket in the station shell's top-left corner, at most 84x32 px (x2..86, y2..34) so it never covers a moving part:
/// a menu icon on the left and two rows: "Who: Line1" (for example "Juniper: Latte") and Line2 (for example "extra hot").
/// Rows that do not fit are cut with an ellipsis; with an icon about 9 characters fit per row, without one about 12.
/// A dumb view; the session calls <see cref="Set"/>.
/// Godot note: a PanelContainer draws the theme's 9-slice panel box and sizes itself around its children.
/// </summary>
public partial class TicketPanel : PanelContainer
{
	private readonly TextureRect _icon = new() { CustomMinimumSize = new Vector2(16, 16), StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Ignore };
	// Row 1 shows "Who: Line1" (Heading), row 2 shows Line2 (Secondary). TrimEllipsis ends an over-long row with "..." so truncation is visible.
	private readonly Label _row1 = new() { ThemeTypeVariation = CafeTheme.HeadingLabel, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Label _row2 = new() { ThemeTypeVariation = CafeTheme.SecondaryLabel, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };

	public string Who { get; private set; } = "";
	public string Line1 { get; private set; } = "";
	public string Line2 { get; private set; } = "";
	/// <summary>Text currently shown on the first row ("Who: Line1").</summary>
	public string Row1Text => _row1.Text;
	public Texture2D Icon => _icon.Texture;

	public TicketPanel()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(StationShell.TicketMaxWidth, 0);
		ClipContents = true;
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 3);
		AddChild(row);
		var iconBox = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		iconBox.AddChild(_icon);
		row.AddChild(iconBox);
		var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
		text.AddThemeConstantOverride("separation", -4); // two 16 px rows overlap by 4 so the whole ticket is 32 px high
		row.AddChild(text);
		text.AddChild(_row1);
		text.AddChild(_row2);
	}

	public override void _Ready() => ScreenKit.TightenPanel(this, 4, 2); // 4 + 28 + ... = 32 px high;

	public void Set(string who, string itemArtKey, string line1, string line2)
	{
		Who = who ?? "";
		Line1 = line1 ?? "";
		Line2 = line2 ?? "";
		_row1.Text = Line1.Length == 0 ? Who : Who.Length == 0 ? Line1 : $"{Who}: {Line1}";
		_row2.Text = Line2;
		_icon.Texture = string.IsNullOrEmpty(itemArtKey) ? null : ArtCatalog.Get(itemArtKey);
		_icon.GetParent<Control>().Visible = _icon.Texture != null; // no icon: the text gets the full width
	}
}
