using Godot;

/// <summary>
/// One-line (or two-line) hint strip for the first-day walkthrough (WP-G). A dumb view: the owning screen decides the
/// text (see the Godot-free <see cref="Hints"/>) and calls <see cref="SetText"/>; null or empty hides the bar.
/// Dismiss with a click on the bar or X/Esc (the screen calls <see cref="Dismiss"/> when 'cancel' is not otherwise
/// used). Once dismissed it stays hidden for the lifetime of the screen. It never takes keyboard focus and only
/// covers its own rectangle, so it cannot block anything else.
/// Godot notes: a PanelContainer draws the theme's panel box and sizes itself around its children; MouseFilter.Stop
/// means this control receives clicks (we need that to dismiss), Ignore would let them fall through.
/// </summary>
public partial class HintBar : PanelContainer
{
	private Label _label;
	private Label _close;
	private string _text = "";

	public bool Dismissed { get; private set; }
	public string Text => _text;
	/// <summary>True when the bar is actually showing something.</summary>
	public bool Showing => Visible && !Dismissed && !string.IsNullOrEmpty(_text);

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Stop;
		FocusMode = FocusModeEnum.None;
		ScreenKit.TightenPanel(this, 5, 1);

		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 4);
		AddChild(row);
		_label = new Label
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			MouseFilter = MouseFilterEnum.Ignore,
			Text = _text,
		};
		row.AddChild(_label);
		_close = new Label { Text = "x", ThemeTypeVariation = CafeTheme.HeadingLabel, MouseFilter = MouseFilterEnum.Ignore };
		row.AddChild(_close);
		Refresh();
	}

	public void SetText(string text)
	{
		_text = text ?? "";
		if (_label != null) _label.Text = _text;
		Refresh();
	}

	public void Dismiss()
	{
		Dismissed = true;
		Refresh();
	}

	private void Refresh() => Visible = !Dismissed && !string.IsNullOrEmpty(_text);

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
		{
			AcceptEvent();
			Dismiss();
		}
	}
}
