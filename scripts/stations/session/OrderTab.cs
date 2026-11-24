using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// The Order tab of the station shell: a small panel listing the order's steps with their scores as they come in, then the
/// overall score and stars, with a Serve (or Done) button once every step is finished and a Back button to leave the order.
/// It is a plain Control (not an IStationScreen): the shell accepts any Control on the Order tab. A dumb view; <see cref="StationSession"/> feeds it.
/// Godot note: a GridContainer lays its children out in rows of N columns; MouseFilter.Ignore lets clicks fall through to _UnhandledInput.
/// </summary>
public partial class OrderTab : Control
{
	public event Action ServePressed;
	public event Action BackPressed;

	private readonly PanelContainer _panel = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly Label _title = new() { ThemeTypeVariation = CafeTheme.HeadingLabel, ClipText = true, MouseFilter = MouseFilterEnum.Ignore };
	private readonly GridContainer _grid = new() { Columns = 3, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Dictionary<StepId, Label> _cells = new();
	private readonly Button _serve = new() { Text = "Serve", CustomMinimumSize = new Vector2(60, 14), FocusMode = FocusModeEnum.None, Disabled = true };
	private readonly Button _back = new() { Text = "Cancel order", CustomMinimumSize = new Vector2(80, 14), FocusMode = FocusModeEnum.None };

	public string TitleText => _title.Text;
	public bool ServeEnabled => !_serve.Disabled;
	public string ServeText => _serve.Text;
	public string BackText => _back.Text;
	public int StepCellCount => _cells.Count;
	public string CellText(StepId step) => _cells.TryGetValue(step, out var l) ? l.Text : null;

	public OrderTab()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		// Centre of the shell between the ticket (top-left), the tracker (top-right), the instruction strip (y119) and the tabs.
		_panel.Position = new Vector2(60, 38);
		_panel.CustomMinimumSize = new Vector2(200, 0);
		AddChild(_panel);
		var stack = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		stack.AddThemeConstantOverride("separation", 0);
		_panel.AddChild(stack);
		stack.AddChild(_title);
		_grid.AddThemeConstantOverride("h_separation", 6);
		_grid.AddThemeConstantOverride("v_separation", -2);
		stack.AddChild(_grid);
		var buttons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
		buttons.AddThemeConstantOverride("separation", 6);
		stack.AddChild(buttons);
		buttons.AddChild(_serve);
		buttons.AddChild(_back);
		_serve.Pressed += () => { if (!_serve.Disabled) { AudioHooks.Instance?.PlaySfx(SfxId.Confirm); ServePressed?.Invoke(); } };
		_back.Pressed += () => { AudioHooks.Instance?.PlaySfx(SfxId.Cancel); BackPressed?.Invoke(); };
	}

	public override void _Ready() => ScreenKit.TightenPanel(_panel, 5, 3);

	// confirm (Z / Enter) serves when the tab is showing; it is only unhandled when no Control wanted it.
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("confirm") && !@event.IsEcho() && IsVisibleInTree() && !_serve.Disabled)
		{
			_serve.EmitSignal(BaseButton.SignalName.Pressed);
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>Starts a fresh order: the heading text, the steps to show (one cell each, "Name --") and the button texts.</summary>
	public void Begin(string title, IReadOnlyList<StepId> steps, string serveText, string backText)
	{
		_title.Text = title;
		foreach (var child in _grid.GetChildren()) { _grid.RemoveChild(child); child.Free(); } // our own just-removed children
		_cells.Clear();
		foreach (var step in steps)
		{
			var cell = new Label { Text = $"{step} --", ThemeTypeVariation = CafeTheme.SecondaryLabel, MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(60, 0) };
			_grid.AddChild(cell);
			_cells[step] = cell;
		}
		_serve.Text = serveText;
		_serve.Disabled = true;
		_back.Text = backText;
		_back.Visible = true;
	}

	public void SetStepScore(StepId step, double score)
	{
		if (!_cells.TryGetValue(step, out var cell)) return;
		cell.Text = $"{step} {(int)Math.Round(score)}";
		cell.ThemeTypeVariation = CafeTheme.HeadingLabel;
	}

	/// <summary>All steps are done: show the headline and enable Serve.</summary>
	public void ShowResult(string headline)
	{
		_title.Text = headline;
		_serve.Disabled = false;
	}

	public void SetTitle(string text) => _title.Text = text;

	/// <summary>After Serve was pressed: lock both buttons so a second click does nothing.</summary>
	public void Lock()
	{
		_serve.Disabled = true;
		_back.Disabled = true;
	}
}
