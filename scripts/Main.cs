using Godot;

/// <summary>Boot scene root (main.tscn): hands over to the Title screen via SceneRouter. All real screens live in scenes/.</summary>
public partial class Main : Node
{
	public override void _Ready()
	{
		// Deferred: wait until the tree has finished setting up before swapping scenes.
		Callable.From(() => SceneRouter.Instance?.GoTo(Screen.Title)).CallDeferred();
	}
}
