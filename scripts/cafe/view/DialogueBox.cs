using Godot;

/// <summary>
/// Bottom dialogue panel: customer name (Cherry) + patience bar on the first row, their line below,
/// "Start brewing" / "Chat" buttons right-aligned. Layout follows art/DESIGN_REFERENCE.md.
/// Mouse works as usual; buttons are keyboard-focusable (arrows + Enter via Godot's ui_* actions, and Z via the
/// project's "confirm" action, handled in _Input).
/// </summary>
public partial class DialogueBox : Control
{
	[Signal] public delegate void StartBrewingPressedEventHandler();
	[Signal] public delegate void ChatPressedEventHandler();

	private const int TwoLinesHeight = 35; // two 12 px text lines, measured (one line is 16)
	private PanelContainer _panel;
	private Label _name;
	private Label _line;
	private ProgressBar _patience;
	private Button _brew;
	private Button _chat;
	private bool _hasLine;

	public bool BrewEnabled => _brew != null && !_brew.Disabled;
	public bool ChatEnabled => _chat != null && !_chat.Disabled;
	public string NameText => _name?.Text ?? "";
	public string LineText => _line?.Text ?? "";

	public override void _Ready() => EnsureBuilt();

	private void EnsureBuilt()
	{
		if (_panel != null) return;

		// Anchored to the bottom of the 320x180 screen: x 8..312 (8 px margins); 63 px is the content minimum (two-line text + buttons), bottom 2 px above the edge.
		MouseFilter = MouseFilterEnum.Ignore;
		_panel = new PanelContainer { Position = new Vector2(8, 115), Size = new Vector2(304, 63) };
		AddChild(_panel);
		ScreenKit.TightenPanel(_panel, 6, 3); // 12 px text: header 20 + two lines 35 + margins 6 = 61 <= 63
		var rows = new VBoxContainer();
		rows.AddThemeConstantOverride("separation", 0); // 0 keeps 2 px of slack inside the 63 px panel
		_panel.AddChild(rows);

		// Row 1: name, patience bar and the two buttons (12 px text leaves no room for a separate button row).
		// Row 2: the customer's line, at most two lines.
		var header = new HBoxContainer();
		header.AddThemeConstantOverride("separation", 4);
		rows.AddChild(header);
		_name = new Label { ThemeTypeVariation = CafeTheme.HeadingLabel, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		header.AddChild(_name);
		_patience = new ProgressBar
		{
			ThemeTypeVariation = CafeTheme.PatienceBar,
			ShowPercentage = false,
			MinValue = 0,
			MaxValue = 1,
			Step = 0.01,
			Value = 1,
			CustomMinimumSize = new Vector2(36, 6),
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			TooltipText = "Patience",
		};
		header.AddChild(_patience);
		_brew = MakeButton("Start brewing", () => EmitSignal(SignalName.StartBrewingPressed));
		_chat = MakeButton("Chat", () => EmitSignal(SignalName.ChatPressed));
		header.AddChild(_brew);
		header.AddChild(_chat);

		_line = new Label
		{
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			SizeFlagsVertical = SizeFlags.ExpandFill,
			CustomMinimumSize = new Vector2(0, TwoLinesHeight),
			MaxLinesVisible = 2, // a longer line is cut with "..." so the panel can never grow past the screen bottom
			TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
		};
		rows.AddChild(_line);

		Visible = false;
	}

	private static Button MakeButton(string text, System.Action onPress)
	{
		var button = new Button { Text = text, FocusMode = FocusModeEnum.All };
		button.Pressed += () =>
		{
			AudioHooks.Instance?.PlaySfx(SfxId.Click);
			onPress();
		};
		return button;
	}

	/// <summary>Shows the box with a customer's name and line. (Overload of CanvasItem.Show(), which takes no arguments.)</summary>
	public void Show(string customerName, string line)
	{
		EnsureBuilt();
		_name.Text = customerName ?? "";
		_line.Text = line ?? "";
		_hasLine = !string.IsNullOrEmpty(line);
		Visible = true;
		EnsureFocus();
	}

	public void SetPatience(double fraction01)
	{
		EnsureBuilt();
		_patience.Value = Mathf.Clamp(fraction01, 0.0, 1.0);
	}

	/// <summary>Sets enabled flags (disabled buttons use the theme's 50% style). Hides the box when both are false and there is no line.</summary>
	public void SetButtons(bool startBrewing, bool chat)
	{
		EnsureBuilt();
		_brew.Disabled = !startBrewing;
		_chat.Disabled = !chat;
		_brew.FocusMode = startBrewing ? FocusModeEnum.All : FocusModeEnum.None;
		_chat.FocusMode = chat ? FocusModeEnum.All : FocusModeEnum.None;
		if (!startBrewing && !chat && !_hasLine)
			Visible = false;
		else if (Visible)
			EnsureFocus();
	}

	public new void Hide()
	{
		EnsureBuilt();
		_hasLine = false;
		Visible = false;
		var focused = GetViewport()?.GuiGetFocusOwner();
		if (focused == _brew || focused == _chat) focused.ReleaseFocus();
	}

	/// <summary>Gives focus to the first enabled button, but only if no button of ours has it (never steals it mid-navigation).</summary>
	private void EnsureFocus()
	{
		if (!IsInsideTree() || !Visible) return;
		var owner = GetViewport().GuiGetFocusOwner();
		if ((owner == _brew && !_brew.Disabled) || (owner == _chat && !_chat.Disabled)) return;
		if (!_brew.Disabled) _brew.GrabFocus();
		else if (!_chat.Disabled) _chat.GrabFocus();
	}

	public override void _Input(InputEvent @event)
	{
		// Enter/Space are covered by Godot's ui_accept. Z is matched by key, not by the "confirm" action, because
		// confirm also contains Enter and using it would fire the button twice. If the Z binding changes, update this.
		if (!Visible || @event is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Z }) return;
		if (GetViewport().GuiGetFocusOwner() is Button b && (b == _brew || b == _chat) && !b.Disabled)
		{
			b.EmitSignal(BaseButton.SignalName.Pressed);
			GetViewport().SetInputAsHandled();
		}
	}
}
