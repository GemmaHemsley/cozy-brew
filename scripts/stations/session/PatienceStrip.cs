using Godot;

/// <summary>
/// A thin bar along the top edge of the station shell showing how much patience the waiting customer has left, so the player can
/// see it from any tab. Drawn in code (Control._Draw); the session calls <see cref="SetValue"/> every frame.
/// </summary>
public partial class PatienceStrip : Control
{
	public const int Height = 2;
	public double Value { get; private set; } = 1;

	public PatienceStrip()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Position = Vector2.Zero;
		Size = new Vector2(StationShell.BaseWidth, Height);
		CustomMinimumSize = Size;
	}

	public void SetValue(double value)
	{
		value = double.IsNaN(value) ? 0 : Mathf.Clamp(value, 0, 1);
		if (Mathf.IsEqualApprox((float)value, (float)Value)) return;
		Value = value;
		QueueRedraw(); // Godot: asks for _Draw to run again on the next frame
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(0, 0, StationShell.BaseWidth, Height), Palette.Espresso);
		int width = (int)Mathf.Round(StationShell.BaseWidth * Value);
		DrawRect(new Rect2(0, 0, width, Height), Value < 0.25 ? Palette.Cherry : Palette.Fern);
	}
}
