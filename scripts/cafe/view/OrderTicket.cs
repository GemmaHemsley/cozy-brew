using Godot;

/// <summary>
/// A small order ticket (panel, 102 px wide): "#07" + customer name, item icon + item name, progress bar.
/// Children are built in code on first use, so the scene file is just this script on a Control.
/// </summary>
public partial class OrderTicket : Control
{
	private const int Width = 102;

	private Label _number;
	private Label _customer;
	private TextureRect _icon;
	private Label _item;
	private ProgressBar _progress;

	public string ItemName => _item?.Text ?? "";
	public string CustomerName => _customer?.Text ?? "";

	public override void _Ready() => EnsureBuilt();

	private void EnsureBuilt()
	{
		if (_item != null) return;

		// PanelContainer + BoxContainers lay their children out automatically (like WPF StackPanel/Grid).
		var panel = new PanelContainer { CustomMinimumSize = new Vector2(Width, 0), MouseFilter = MouseFilterEnum.Ignore };
		AddChild(panel);
		ScreenKit.TightenPanel(panel, 4, 2); // compact: the 12 px text leaves no room for the theme's roomier margins
		var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		rows.AddThemeConstantOverride("separation", 1);
		panel.AddChild(rows);

		var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		rows.AddChild(header);
		_number = new Label { ThemeTypeVariation = CafeTheme.SecondaryLabel, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		header.AddChild(_number);
		_customer = new Label { ThemeTypeVariation = CafeTheme.HeadingLabel };
		header.AddChild(_customer);

		var itemRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		itemRow.AddThemeConstantOverride("separation", 3);
		rows.AddChild(itemRow);
		_icon = new TextureRect
		{
			CustomMinimumSize = new Vector2(16, 16),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Keep,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		itemRow.AddChild(_icon);
		_item = new Label { VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		itemRow.AddChild(_item);

		_progress = new ProgressBar
		{
			ShowPercentage = false, // default ProgressBar fill is Apricot in the theme
			MinValue = 0,
			MaxValue = 1,
			Step = 0.01,
			CustomMinimumSize = new Vector2(0, 4),
			MouseFilter = MouseFilterEnum.Ignore,
		};
		rows.AddChild(_progress);
		_number.Text = "#00";
	}

	public void SetOrder(MenuItem item, string customerName, int orderNumber)
	{
		EnsureBuilt();
		_number.Text = $"#{orderNumber:00}";
		_customer.Text = customerName ?? "";
		_item.Text = item.Name;
		_icon.Texture = ArtCatalog.Get(item.ArtKey);
		FitToContent();
	}

	public void SetProgress(double fraction01)
	{
		EnsureBuilt();
		_progress.Value = Mathf.Clamp(fraction01, 0.0, 1.0);
	}

	private void FitToContent()
	{
		var panel = GetChild<Control>(0);
		panel.ResetSize();
		Size = panel.GetCombinedMinimumSize();
	}
}
