using Godot;

/// <summary>
/// A customer standing in the café. Origin = feet. Knows nothing about orders or moods: it just draws a
/// sprite, an optional name and a patience bar, and slides around.
/// Signals are Godot's events: declare a delegate ending in EventHandler, then EmitSignal(SignalName.X).
/// </summary>
public partial class Customer : Node2D
{
	[Signal] public delegate void ArrivedEventHandler();
	[Signal] public delegate void LeftEventHandler();

	private Sprite2D _sprite;
	private Label _name;
	private ProgressBar _patience;
	private Tween _tween; // a Tween animates properties over time; we keep it so we can stop/free it.
	private string _artKey = ArtKeys.CustFox;
	private string _displayName = "";

	/// <summary>The running slide, exposed so headless tests can step it manually (they cannot wait for frames).</summary>
	public Tween ActiveTween => _tween;

	public override void _Ready() => EnsureBuilt();

	private void EnsureBuilt()
	{
		if (_sprite != null) return;
		_sprite = new Sprite2D { Centered = false };
		AddChild(_sprite);

		_patience = new ProgressBar
		{
			ThemeTypeVariation = CafeTheme.PatienceBar, // named style from the project Theme (Fern fill)
			ShowPercentage = false,
			MinValue = 0,
			MaxValue = 1,
			Step = 0.01,
			Value = 1,
			CustomMinimumSize = new Vector2(16, 4),
			Size = new Vector2(16, 4),
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		AddChild(_patience);

		_name = new Label
		{
			ThemeTypeVariation = CafeTheme.SecondaryLabel,
			HorizontalAlignment = HorizontalAlignment.Center,
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		AddChild(_name);
		ApplyLayout();
	}

	public void Setup(string artKey, string displayName)
	{
		_artKey = artKey;
		_displayName = displayName ?? "";
		EnsureBuilt();
		ApplyLayout();
	}

	public void SetPatience(double fraction01)
	{
		EnsureBuilt();
		_patience.Value = Mathf.Clamp(fraction01, 0.0, 1.0);
	}

	public void ShowPatience(bool visible)
	{
		EnsureBuilt();
		_patience.Visible = visible;
	}

	/// <summary>Show the display name above the patience bar (off by default).</summary>
	public void ShowName(bool visible)
	{
		EnsureBuilt();
		_name.Visible = visible;
	}

	/// <summary>
	/// Slides to <paramref name="target"/> and emits Arrived once, when the slide completes.
	/// Rules (same for Leave/Left): a new WalkTo/Leave call supersedes any slide in progress, and the superseded
	/// slide emits NOTHING; so each call emits its signal at most once, and exactly once unless it is superseded or
	/// the node leaves the tree first. Treat Left as terminal. If the node is not in the tree yet, it snaps to the
	/// target immediately and the signal is emitted deferred (end of the current frame), so connect handlers first.
	/// </summary>
	public void WalkTo(Vector2 target, double seconds) => Slide(target, seconds, SignalName.Arrived);

	/// <summary>Slides to the exit and emits Left (see <see cref="WalkTo"/> for the rules). Does not free the node; the owner decides.</summary>
	public void Leave(Vector2 exit, double seconds) => Slide(exit, seconds, SignalName.Left);

	private void Slide(Vector2 target, double seconds, StringName doneSignal)
	{
		EnsureBuilt();
		_tween?.Kill(); // superseded slide: killed tweens never run their callback, so no signal
		_tween = null;
		if (!IsInsideTree())
		{
			// CreateTween() needs the node in the tree, so snap and report completion deferred.
			Position = target.Round();
			CallDeferred(GodotObject.MethodName.EmitSignal, doneSignal);
			return;
		}
		Vector2 from = Position;
		_tween = CreateTween();
		// TweenMethod calls our lambda each step with the interpolated value; rounding keeps whole-pixel positions.
		_tween.TweenMethod(Callable.From<Vector2>(v => Position = v.Round()), from, target.Round(), Mathf.Max(seconds, 0.0));
		_tween.TweenCallback(Callable.From(() => EmitSignal(doneSignal)));
	}

	public override void _ExitTree()
	{
		_tween?.Kill();
		_tween = null;
	}

	private void ApplyLayout()
	{
		var size = ArtCatalog.SizeOf(_artKey);
		_sprite.Texture = ArtCatalog.Get(_artKey);
		// Feet at the origin: sprite's bottom-centre sits on (0,0).
		_sprite.Position = new Vector2(-(size.X / 2), -size.Y);
		_patience.Position = new Vector2(-8, -size.Y - 6);
		_name.Text = _displayName;
		_name.Position = new Vector2(-24, -size.Y - 16);
		_name.Size = new Vector2(48, 10);
	}
}
