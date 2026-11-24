/// <summary>GAME_RULES "Regular bonus" (proposal P4): three stars on an order from a regular earns +1 chat point.</summary>
public static class FriendshipRule
{
	public static bool EarnsChatPoint(Stars stars, bool isRegular) => isRegular && stars == Stars.Three;
}
