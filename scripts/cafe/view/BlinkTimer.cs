/// <summary>
/// Plain C# helper (no Godot types): tells an animated sprite when its eyes should be closed.
/// Waits a random 3-5 s, then reports "blinking" for 0.12 s, then repeats. Call <see cref="Update"/> each frame.
/// </summary>
public sealed class BlinkTimer
{
	public const double MinInterval = 3.0;
	public const double MaxInterval = 5.0;
	public const double BlinkSeconds = 0.12;

	private readonly System.Random _rng;
	private double _timer;

	public bool Blinking { get; private set; }

	public BlinkTimer(System.Random rng = null)
	{
		_rng = rng ?? new System.Random();
		_timer = NextInterval();
	}

	private double NextInterval() => MinInterval + _rng.NextDouble() * (MaxInterval - MinInterval);

	/// <summary>Advances time; returns true if <see cref="Blinking"/> changed this call.</summary>
	public bool Update(double delta)
	{
		bool before = Blinking;
		_timer -= delta;
		if (_timer <= 0)
		{
			Blinking = !Blinking;
			_timer = Blinking ? BlinkSeconds : NextInterval();
		}
		return before != Blinking;
	}
}
