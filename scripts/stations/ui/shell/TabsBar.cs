using Godot;

/// <summary>
/// The six station tabs along the bottom (Order, Espresso, Milk, Mix, Oven, Top). The current tab is shown pressed;
/// <see cref="SetAlert"/> shows a red dot on a tab (something there needs attention) and <see cref="SetEnabled"/> greys one out.
/// Emits <see cref="TabPressed"/> when the player clicks a tab; the shell reacts to it.
/// Godot note: [Signal] marks a delegate as a Godot signal; C# code subscribes with <c>+=</c> and emits with EmitSignal.
/// </summary>
public partial class TabsBar : Control
{
	[Signal] public delegate void TabPressedEventHandler(int tab);

	// Wider tabs for longer names so 12 px text fits in 316 px.
	private static readonly float[] Stretch = { 0.85f, 1.45f, 0.85f, 0.8f, 0.9f, 0.8f };
	private static readonly string[] Names = { "Order", "Espresso", "Milk", "Mix", "Oven", "Top" };
	private readonly Button[] _buttons = new Button[StationShell.TabCount];
	private readonly bool[] _alerts = new bool[StationShell.TabCount];
	private readonly Control[] _dots = new Control[StationShell.TabCount];

	public TabsBar()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 1);
		row.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(row);
		for (int i = 0; i < StationShell.TabCount; i++)
		{
			int index = i;
			var button = new Button
			{
				Text = Names[i],
				ToggleMode = true,
				FocusMode = FocusModeEnum.None, // arrows are steering keys, so tabs must never take keyboard focus
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				ClipText = true,
				SizeFlagsStretchRatio = Stretch[i],
			};
			button.AddThemeConstantOverride("h_separation", 0);
			button.Pressed += () => OnPressed(index);
			var dot = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false, CustomMinimumSize = new Vector2(5, 5), Size = new Vector2(5, 5) };
			dot.Draw += () =>
			{
				dot.DrawRect(new Rect2(0, 0, 5, 5), Palette.Espresso);
				dot.DrawRect(new Rect2(1, 1, 3, 3), Palette.Cherry);
			};
			button.AddChild(dot);
			button.Resized += () => dot.Position = new Vector2(button.Size.X - 7, 1);
			row.AddChild(button);
			_buttons[i] = button;
			_dots[i] = dot;
		}
		_buttons[0].SetPressedNoSignal(true);
	}

	public override void _Ready()
	{
		// The theme's button box has 4 px side margins; tabs are tight on width, so shave them to 1 px (per node, via a copy).
		foreach (var button in _buttons)
			foreach (string style in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
				if (button.GetThemeStylebox(style).Duplicate() is StyleBox box)
				{
					box.SetContentMargin(Side.Left, 1);
					box.SetContentMargin(Side.Right, 1);
					button.AddThemeStyleboxOverride(style, box);
				}
	}

	public bool HasAlert(StationShell.Tab tab) => InRange(tab) && _alerts[(int)tab];
	public bool IsEnabled(StationShell.Tab tab) => InRange(tab) && !_buttons[(int)tab].Disabled;
	public string LabelOf(StationShell.Tab tab) => Names[(int)tab];
	public bool IsSelected(StationShell.Tab tab) => InRange(tab) && _buttons[(int)tab].ButtonPressed;

	public void SetAlert(StationShell.Tab tab, bool on)
	{
		if (!InRange(tab)) return;
		_alerts[(int)tab] = on;
		_dots[(int)tab].Visible = on;
	}

	public void SetEnabled(StationShell.Tab tab, bool on)
	{
		if (InRange(tab)) _buttons[(int)tab].Disabled = !on;
	}

	/// <summary>Called by the shell to show which tab is current (does not emit TabPressed).</summary>
	public void SetSelected(StationShell.Tab tab)
	{
		for (int i = 0; i < _buttons.Length; i++)
			_buttons[i].SetPressedNoSignal(i == (int)tab);
	}

	/// <summary>Test hook: behaves like a mouse click on the tab.</summary>
	public void Press(StationShell.Tab tab)
	{
		if (InRange(tab) && !_buttons[(int)tab].Disabled) OnPressed((int)tab);
	}

	private void OnPressed(int index) => EmitSignal(SignalName.TabPressed, index);

	private static bool InRange(StationShell.Tab tab) => (int)tab >= 0 && (int)tab < StationShell.TabCount;
}
