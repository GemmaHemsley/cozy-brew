using Godot;

/// <summary>
/// Title: "Little Bean Café", a New day button and a "How to play" button that swaps the menu for a short help panel
/// (the lines come from the Godot-free <see cref="Hints.HowToPlay"/>). Continue/Settings are not in the MVP.
/// X/Esc closes the help. Focus always sits on a button: New day on the menu, Back on the help.
/// </summary>
public partial class TitleScreen : Control
{
	private bool _starting;
	private Control _menu;
	private Control _help;
	private Button _newDay;
	private Button _howTo;
	private Button _back;

	public bool HelpOpen => _help != null && _help.Visible;
	public Button NewDayButton => _newDay;
	public Button BackButton => _back;
	/// <summary>Minimum size of the help panel (it is centred, so it fits the screen if this does).</summary>
	public Vector2 HelpPanelMinimumSize => _help.GetNode<Control>("Panel").GetCombinedMinimumSize();

	public override void _Ready()
	{
		ScreenKit.InitRoot(this, Palette.DarkRoast);
		var stack = ScreenKit.CenteredPanel(this, 4);
		_menu = GetNode<Control>("Center");
		ScreenKit.AddLabel(stack, "Little Bean", CafeTheme.TitleLabel, "Title");
		ScreenKit.AddLabel(stack, "Café", CafeTheme.HeadingLabel, "Subtitle");
		_newDay = ScreenKit.AddButton(stack, "New day", () =>
		{
			if (_starting) return; // double activation must reset the game only once
			_starting = true;
			GameState.Instance.NewGame();
			ScreenKit.GoTo(Screen.Prep);
		});
		_howTo = ScreenKit.AddButton(stack, "How to play", ShowHelp);

		BuildHelp();
		_newDay.GrabFocus(); // focus the first button so arrow keys / Z work without a mouse
	}

	private void BuildHelp()
	{
		_help = new CenterContainer { Name = "HelpCenter", Visible = false };
		((Control)_help).SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_help);
		var panel = new PanelContainer { Name = "Panel" };
		_help.AddChild(panel);
		ScreenKit.TightenPanel(panel, 6, 3);
		var stack = new VBoxContainer();
		stack.AddThemeConstantOverride("separation", 1);
		panel.AddChild(stack);
		ScreenKit.AddLabel(stack, "How to play", CafeTheme.HeadingLabel, "HelpTitle");
		foreach (string line in Hints.HowToPlay)
		{
			var label = new Label { Text = line, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(272, 0) };
			stack.AddChild(label);
		}
		_back = ScreenKit.AddButton(stack, "Back", HideHelp);
	}

	public void ShowHelp()
	{
		if (_help == null || HelpOpen || _starting) return;
		_menu.Visible = false;
		_help.Visible = true;
		_back.GrabFocus();
	}

	public void HideHelp()
	{
		if (!HelpOpen) return;
		_help.Visible = false;
		_menu.Visible = true;
		_howTo.GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (HelpOpen && @event.IsActionPressed("cancel") && !@event.IsEcho())
		{
			HideHelp();
			GetViewport().SetInputAsHandled();
			return;
		}
		ScreenKit.HandleConfirm(this, @event);
	}
}
