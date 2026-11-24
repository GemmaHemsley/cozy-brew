using Godot;

/// <summary>
/// The player's barista. Origin = feet. Alternates idle/bob at 4 fps and blinks at random 3-5 s intervals.
/// _Process runs every rendered frame; delta is the seconds since the previous frame.
/// </summary>
public partial class Barista : Node2D
{
	private const double IdleFrameSeconds = 0.25; // 4 fps

	private Sprite2D _sprite;
	private readonly BlinkTimer _blink = new();
	private double _frameTimer;
	private bool _bob;

	public override void _Ready()
	{
		var size = ArtCatalog.SizeOf(ArtKeys.BaristaIdle);
		// Sprite2D draws centred by default; Centered=false + a negative offset puts the bottom-centre at our origin.
		_sprite = new Sprite2D { Centered = false, Offset = new Vector2(-(size.X / 2), -size.Y) };
		AddChild(_sprite);
		Refresh();
	}

	public override void _Process(double delta)
	{
		_frameTimer += delta;
		bool changed = false;
		while (_frameTimer >= IdleFrameSeconds)
		{
			_frameTimer -= IdleFrameSeconds;
			_bob = !_bob;
			changed = true;
		}
		changed |= _blink.Update(delta);
		if (changed) Refresh();
	}

	private void Refresh()
	{
		string key = _blink.Blinking ? ArtKeys.BaristaBlink : (_bob ? ArtKeys.BaristaBob : ArtKeys.BaristaIdle);
		_sprite.Texture = ArtCatalog.Get(key);
	}
}
