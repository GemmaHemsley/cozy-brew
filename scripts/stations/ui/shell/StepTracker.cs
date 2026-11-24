using System.Collections.Generic;
using Godot;

/// <summary>
/// Row of step markers for the current order (top-right of the shell): done steps get a Fern dot,
/// the active step an Apricot ring and Cherry name, later steps a pale dot. A dumb view: <see cref="Set"/> rebuilds it.
/// </summary>
public partial class StepTracker : PanelContainer
{
	private const int ItemHeight = 12, LabelShift = -3;

	private readonly HBoxContainer _row = new() { MouseFilter = MouseFilterEnum.Ignore };
	public int Count { get; private set; }
	public int ActiveIndex { get; private set; } = -1;

	public StepTracker()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		_row.AddThemeConstantOverride("separation", 2);
		AddChild(_row);
		Visible = false;
	}

	public override void _Ready() => ScreenKit.TightenPanel(this, 4, 0); // 12 px high: the items fill the panel, text drawn over its 1 px border rows (glyphs leave them empty);

	/// <summary>names in order; steps before activeIndex are done, activeIndex is current, the rest are todo. An empty list hides the tracker.</summary>
	public void Set(IReadOnlyList<string> names, int activeIndex)
	{
		foreach (var child in _row.GetChildren())
		{
			_row.RemoveChild(child);
			child.Free(); // immediate: our own just-removed children
		}
		Count = names?.Count ?? 0;
		ActiveIndex = activeIndex;
		Visible = Count > 0;
		for (int i = 0; i < Count; i++)
		{
			int state = i < activeIndex ? 2 : i == activeIndex ? 1 : 0;
			// A Label is at least 16 px tall, which would make the tracker 18+ px. So each step is a fixed 12 px high Control that
			// clips its label; the label is positioned by hand (not by a container) and shifted up so the glyphs sit in the 12 px.
			var label = new Label { Text = names[i], MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(10, LabelShift) };
			label.ThemeTypeVariation = state == 1 ? CafeTheme.HeadingLabel : CafeTheme.SecondaryLabel;
			if (state == 0) label.Modulate = new Color(1, 1, 1, 0.6f);
			float textWidth = GetThemeFont("font", "Label")?.GetStringSize(names[i], HorizontalAlignment.Left, -1, CafeTheme.BodySize).X ?? names[i].Length * 6;
			var item = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, SizeFlagsVertical = SizeFlags.ShrinkCenter,
				CustomMinimumSize = new Vector2(10 + Mathf.Ceil(textWidth) + 1, ItemHeight) };
			item.AddChild(new StepMarker { State = state });
			item.AddChild(label);
			_row.AddChild(item);
		}
		Size = Vector2.Zero; // shrink back to the new minimum size
	}
}
