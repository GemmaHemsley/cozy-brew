using System.Linq;
using Xunit;

public class HintsTests
{
	[Fact]
	public void How_to_play_has_four_to_six_short_lines()
	{
		Assert.InRange(Hints.HowToPlay.Count, 4, 6);
		Assert.All(Hints.HowToPlay, l => Assert.InRange(l.Length, 10, 40));
	}

	[Fact]
	public void Prep_hint_only_on_day_one()
	{
		Assert.False(string.IsNullOrEmpty(Hints.PrepText(1)));
		Assert.Null(Hints.PrepText(2));
		Assert.Null(Hints.PrepText(5));
		Assert.Contains("Open shop", Hints.PrepText(1));
	}

	[Fact]
	public void Open_steps_follow_the_flow()
	{
		Assert.Equal(OpenHintStep.WaitingForCustomer, Hints.OpenStep(1, false, false, false, false, 0));
		Assert.Equal(OpenHintStep.ClickCustomer, Hints.OpenStep(1, false, false, false, true, 0));
		Assert.Equal(OpenHintStep.StartBrewing, Hints.OpenStep(1, false, true, false, true, 0));
		Assert.Equal(OpenHintStep.Brewing, Hints.OpenStep(1, true, false, false, true, 0));
		Assert.Equal(OpenHintStep.Served, Hints.OpenStep(1, false, false, true, false, 1));
		Assert.Equal(OpenHintStep.None, Hints.OpenStep(1, false, false, false, true, 1));
	}

	[Fact]
	public void No_open_hints_after_day_one()
	{
		Assert.Equal(OpenHintStep.None, Hints.OpenStep(2, true, true, true, true, 0));
	}

	[Fact]
	public void Every_active_step_has_text_that_fits_one_line_and_none_has_no_text()
	{
		foreach (var step in System.Enum.GetValues<OpenHintStep>())
		{
			string text = Hints.OpenText(step);
			if (step == OpenHintStep.None) Assert.Null(text);
			else Assert.InRange(text.Length, 5, 40);
		}
	}
}
