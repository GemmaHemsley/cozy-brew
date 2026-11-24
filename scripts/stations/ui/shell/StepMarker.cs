using Godot;

/// <summary>One small 9x9 drawn dot of the <see cref="StepTracker"/>. _Draw is Godot's custom-drawing callback (called when the node needs repainting).</summary>
public partial class StepMarker : Control
{
	public int State; // 0 todo, 1 active, 2 done

	public StepMarker()
	{
		CustomMinimumSize = new Vector2(9, 9);
		Size = new Vector2(9, 9);
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public override void _Draw()
	{
		var r = new Rect2(0, 0, 9, 9);
		DrawRect(r, Palette.Espresso);
		var inner = r.Grow(-1);
		DrawRect(inner, State == 2 ? Palette.Fern : State == 1 ? Palette.Apricot : Palette.Cream);
		if (State == 2) DrawRect(new Rect2(3, 3, 3, 3), Palette.Milk);
	}
}
