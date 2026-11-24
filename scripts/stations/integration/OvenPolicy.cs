/// <summary>When the day's oven runs: Relaxed mode pauses it unless the player is on the Oven tab; Prep runs it at 4x (GAME_RULES "Bake", P7).</summary>
public static class OvenPolicy
{
	public static bool ShouldPause(bool relaxed, bool onOvenTab) => relaxed && !onOvenTab;

	/// <summary>Oven speed: 4x in Prep, and 4x while a made-to-order pastry's batter is mixed and not yet pulled (P9); otherwise 1x.</summary>
	public static double Speed(bool prep, bool waitingOnBake) => prep || waitingOnBake ? Oven.PrepOvenSpeed : 1;

	/// <summary>The customer's patience only drains while the player is NOT waiting on their special's bake (Mix and Top time still costs patience).</summary>
	public static bool PatienceDrains(bool waitingOnBake) => !waitingOnBake;

	/// <summary>True when a slot is almost done, golden or burnt: the café HUD shows its oven indicator.</summary>
	public static bool NeedsAttention(Oven oven)
	{
		if (oven.AnyAlmostDone) return true;
		foreach (var s in oven.Slots)
			if (s != null && (s.Stage == BakeStage.Golden || s.Stage == BakeStage.Burnt)) return true;
		return false;
	}

	/// <summary>True when the oven has a batter waiting or baking (no LINQ; safe to call every frame).</summary>
	public static bool IsBusy(Oven oven)
	{
		if (oven.Waiting.Count > 0) return true;
		foreach (var s in oven.Slots) if (s != null) return true;
		return false;
	}

	/// <summary>Sets Paused and SpeedMultiplier on the shared oven for this frame.</summary>
	public static void Apply(Oven oven, bool relaxed, bool onOvenTab, bool prep, bool waitingOnBake = false)
	{
		oven.Paused = ShouldPause(relaxed, onOvenTab);
		oven.SpeedMultiplier = Speed(prep, waitingOnBake);
	}
}
