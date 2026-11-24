using Godot;

/// <summary>Four small Milk puffs that rise and fade above the wand while steaming. Advance(dt) is called by the Milk screen each frame.</summary>
public partial class SteamPuffs : Control
{
	private const double CycleSeconds = 1.2;
	private double _t;
	private bool _active;

	public bool Active => _active;

	public void Advance(double dt, bool active)
	{
		if (!active && !_active) return;
		_active = active;
		if (active) _t = (_t + dt) % CycleSeconds;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (!_active) return;
		for (int i = 0; i < 4; i++)
		{
			double phase = (_t / CycleSeconds + i / 4.0) % 1.0;
			int y = (int)(Size.Y - 4 - phase * (Size.Y - 4));
			int x = 2 + i * 5 + (i % 2 == 0 ? 0 : 2);
			int s = phase < 0.8 ? 4 : 2;
			DrawRect(new Rect2(x, y, s, s), phase < 0.8 ? Palette.Milk : Palette.Cream);
		}
	}
}
