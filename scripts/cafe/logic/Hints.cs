using System.Collections.Generic;

/// <summary>Which beat of the Day-1 Open-screen walkthrough the player is on.</summary>
public enum OpenHintStep { None, WaitingForCustomer, ClickCustomer, StartBrewing, Brewing, Served }

/// <summary>
/// Onboarding text (WP-G). Pure state-to-text functions, no Godot, so they are unit tested; the views (HintBar, TitleScreen)
/// only display what is returned here. There is no save system, so "first day" is simply Day == 1.
/// Every hint is one line (at most 40 characters at 12 px) except Prep, which gets two.
/// </summary>
public static class Hints
{
	public const int TutorialDay = 1;

	// NB: Pixelify Sans draws a capital Z like a 2, so key hints say "Enter" (same action) and a lowercase z.
	public static readonly IReadOnlyList<string> HowToPlay = new[]
	{
		"Prep, open the shop, serve, close.",
		"Click a customer to take their order.",
		"Brew: stop the marker in the green.",
		"Quick, accurate service earns tips.",
		"Chat after serving for friendship.",
		"Coins unlock new recipes.",
	};

	public static bool IsTutorialDay(int day) => day <= TutorialDay;

	/// <summary>Prep-screen hint, or null after the first day.</summary>
	public static string PrepText(int day) => IsTutorialDay(day)
		? "Grind: stop the marker in the green. Stock pastries, pick a special, Open shop."
		: null;

	/// <summary>Priority: brewing > ordering > a served customer > a waiting customer > nothing yet. Once someone has been served the walkthrough ends.</summary>
	public static OpenHintStep OpenStep(int day, bool brewing, bool ordering, bool servedDialogue, bool customerWaiting, int servedCount)
	{
		if (!IsTutorialDay(day)) return OpenHintStep.None;
		if (brewing) return OpenHintStep.Brewing;
		if (ordering) return OpenHintStep.StartBrewing;
		if (servedDialogue) return OpenHintStep.Served;
		if (servedCount > 0) return OpenHintStep.None;
		return customerWaiting ? OpenHintStep.ClickCustomer : OpenHintStep.WaitingForCustomer;
	}

	public static string OpenText(OpenHintStep step) => step switch
	{
		OpenHintStep.WaitingForCustomer => "Shop is open! First customer coming up.",
		OpenHintStep.ClickCustomer => "A customer is waiting: click them.",
		OpenHintStep.StartBrewing => "Click Start brewing (or press Enter).",
		OpenHintStep.Brewing => "Stop the marker in the green: click.",
		OpenHintStep.Served => "They pay you! Chat for friendship.",
		_ => null,
	};
}
