using System;

/// <summary>Latte-art unlocks tied to friendship (proposal P6): Heart at 2 hearts with any regular, Tulip at 4, Rosetta at 5; Blob always.</summary>
public static class PourUnlocks
{
	public const int HeartAt = 2, TulipAt = 4, RosettaAt = 5;

	public static PourPattern BestPattern(int maxHeartsWithAnyRegular) =>
		maxHeartsWithAnyRegular >= RosettaAt ? PourPattern.Rosetta :
		maxHeartsWithAnyRegular >= TulipAt ? PourPattern.Tulip :
		maxHeartsWithAnyRegular >= HeartAt ? PourPattern.Heart : PourPattern.Blob;
}
