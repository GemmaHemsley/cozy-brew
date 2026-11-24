/// <summary>When the day's oven runs: Relaxed mode pauses it unless the player is on the Oven tab; Prep runs it at 4x (GAME_RULES "Bake", P7).</summary>
public static class OvenPolicy
{
	public static bool ShouldPause(bool relaxed, bool onOvenTab) => relaxed && !onOvenTab;

	/// <summary>Sets Paused and SpeedMultiplier on the shared oven for this frame.</summary>
	public static void Apply(Oven oven, bool relaxed, bool onOvenTab, bool prep)
	{
		oven.Paused = ShouldPause(relaxed, onOvenTab);
		oven.SpeedMultiplier = prep ? Oven.PrepOvenSpeed : 1;
	}
}
