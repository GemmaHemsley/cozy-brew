using Godot;

/// <summary>
/// Autoload (registered in project.godot) that switches between the four top-level screens with a short fade.
/// An autoload is a node Godot adds under /root before any scene loads and keeps alive across scene changes.
/// </summary>
public partial class SceneRouter : Node
{
	public const double FadeSeconds = 0.2;
	private const int FadeLayer = 100; // CanvasLayer draws above everything on lower layers (HUD, dialogue...)

	public static SceneRouter Instance { get; private set; }

	public bool IsTransitioning { get; private set; }

	private ColorRect _fade;
	private Tween _tween; // a Tween animates properties over time; it is created from a node and runs on its own

	// Built in _EnterTree (not _Ready) so GoTo is safe even when another autoload calls it during startup.
	public override void _EnterTree()
	{
		Instance = this;
		var layer = new CanvasLayer { Layer = FadeLayer };
		AddChild(layer);

		// Full-screen Espresso rectangle. Fully transparent via Modulate until a transition starts.
		_fade = new ColorRect { Color = Palette.Espresso, MouseFilter = Control.MouseFilterEnum.Ignore };
		_fade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_fade.Modulate = new Color(1, 1, 1, 0);
		layer.AddChild(_fade);
	}

	public override void _ExitTree()
	{
		_tween?.Kill();
		if (Instance == this)
			Instance = null;
	}

	public static string PathOf(Screen screen) => screen switch
	{
		Screen.Title => "res://scenes/Title.tscn",
		Screen.Prep => "res://scenes/Prep.tscn",
		Screen.Open => "res://scenes/Open.tscn",
		Screen.Close => "res://scenes/Close.tscn",
		_ => "res://scenes/Title.tscn",
	};

	/// <summary>Fade to Espresso, swap the scene, fade back in. Ignored while a transition is running.</summary>
	public void GoTo(Screen screen)
	{
		if (IsTransitioning)
			return;

		IsTransitioning = true;
		_fade.MouseFilter = Control.MouseFilterEnum.Stop; // swallow clicks mid-fade

		_tween?.Kill();
		_tween = CreateTween();
		_tween.TweenProperty(_fade, "modulate:a", 1.0f, FadeSeconds);
		_tween.TweenCallback(Callable.From(() => ChangeScene(screen)));
		_tween.TweenProperty(_fade, "modulate:a", 0.0f, FadeSeconds);
		_tween.TweenCallback(Callable.From(() =>
		{
			_fade.MouseFilter = Control.MouseFilterEnum.Ignore;
			IsTransitioning = false;
		}));
	}

	private void ChangeScene(Screen screen)
	{
		var error = GetTree().ChangeSceneToFile(PathOf(screen));
		if (error != Error.Ok)
		{
			// Stay on the current screen: the tween still fades back in and clears IsTransitioning.
			GD.PushError($"SceneRouter: could not load {PathOf(screen)}: {error}");
		}
	}

	/// <summary>Dev/test hook: abort any running fade and leave the router idle (no scene change happens).</summary>
	public void ResetTransition()
	{
		_tween?.Kill();
		_fade.Modulate = new Color(1, 1, 1, 0);
		_fade.MouseFilter = Control.MouseFilterEnum.Ignore;
		IsTransitioning = false;
	}
}
