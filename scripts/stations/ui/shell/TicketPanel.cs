using Godot;

/// <summary>
/// The order ticket in the station shell's top-left corner: customer name, a menu icon and two short lines
/// (for example "Latte, heart art" / "Oat milk"). A dumb view; the session calls <see cref="Set"/>.
/// Godot note: a PanelContainer draws the theme's 9-slice panel box and sizes itself around its children.
/// </summary>
public partial class TicketPanel : PanelContainer
{
	private readonly TextureRect _icon = new() { CustomMinimumSize = new Vector2(16, 16), StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Label _who = new() { ThemeTypeVariation = CafeTheme.HeadingLabel, ClipText = true, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Label _line1 = new() { ClipText = true, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Label _line2 = new() { ThemeTypeVariation = CafeTheme.SecondaryLabel, ClipText = true, MouseFilter = MouseFilterEnum.Ignore };

	public string Who => _who.Text;
	public string Line1 => _line1.Text;
	public string Line2 => _line2.Text;
	public Texture2D Icon => _icon.Texture;

	public TicketPanel()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(96, 0);
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 3);
		AddChild(row);
		var iconBox = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		iconBox.AddChild(_icon);
		row.AddChild(iconBox);
		var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
		text.AddThemeConstantOverride("separation", -2);
		row.AddChild(text);
		text.AddChild(_who);
		text.AddChild(_line1);
		text.AddChild(_line2);
	}

	public override void _Ready() => ScreenKit.TightenPanel(this, 4, 2);

	public void Set(string who, string itemArtKey, string line1, string line2)
	{
		_who.Text = who ?? "";
		_line1.Text = line1 ?? "";
		_line2.Text = line2 ?? "";
		_icon.Texture = string.IsNullOrEmpty(itemArtKey) ? null : ArtCatalog.Get(itemArtKey);
	}
}
