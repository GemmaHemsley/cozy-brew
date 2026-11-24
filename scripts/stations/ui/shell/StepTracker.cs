using System.Collections.Generic;
using Godot;

/// <summary>
/// Row of step markers for the current order (top-right of the shell): done steps get a Fern dot,
/// the active step an Apricot ring and Cherry name, later steps a pale dot. A dumb view: <see cref="Set"/> rebuilds it.
/// </summary>
public partial class StepTracker : PanelContainer
{
	/// <summary>One small drawn dot. _Draw is Godot's custom-drawing callback (called when the node needs repainting).</summary>
	private partial class Marker : Control
	{
		public int State; // 0 todo, 1 active, 2 done
		public Marker() { CustomMinimumSize = new Vector2(9, 9); MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkCenter; }
		public override void _Draw()
		{
			var r = new Rect2(0, 0, 9, 9);
			DrawRect(r, Palette.Espresso);
			var inner = r.Grow(-1);
			DrawRect(inner, State == 2 ? Palette.Fern : State == 1 ? Palette.Apricot : Palette.Cream);
			if (State == 2) DrawRect(new Rect2(3, 3, 3, 3), Palette.Milk);
		}
	}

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

	public override void _Ready() => ScreenKit.TightenPanel(this, 4, 1);

	/// <summary>names in order; steps before activeIndex are done, activeIndex is current, the rest are todo. An empty list hides the tracker.</summary>
	public void Set(IReadOnlyList<string> names, int activeIndex)
	{
		foreach (var child in _row.GetChildren())
		{
			_row.RemoveChild(child);
			child.QueueFree();
		}
		Count = names?.Count ?? 0;
		ActiveIndex = activeIndex;
		Visible = Count > 0;
		for (int i = 0; i < Count; i++)
		{
			int state = i < activeIndex ? 2 : i == activeIndex ? 1 : 0;
			var item = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
			item.AddThemeConstantOverride("separation", 1);
			item.AddChild(new Marker { State = state });
			var label = new Label { Text = names[i], MouseFilter = MouseFilterEnum.Ignore };
			label.ThemeTypeVariation = state == 1 ? CafeTheme.HeadingLabel : CafeTheme.SecondaryLabel;
			if (state == 0) label.Modulate = new Color(1, 1, 1, 0.6f);
			item.AddChild(label);
			_row.AddChild(item);
		}
		Size = Vector2.Zero; // shrink back to the new minimum size
	}
}
