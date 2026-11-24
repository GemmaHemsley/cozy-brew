using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

/// <summary>Economy sanity: plays whole days over the real spawner and TipCalculator with scripted players.</summary>
public class CafeEconomySimulationTests
{
	private const double DayLength = 360;
	private readonly ITestOutputHelper _out;
	public CafeEconomySimulationTests(ITestOutputHelper output) => _out = output;

	/// <summary>Coins earned in one day if the player serves every arrival with the given skill.</summary>
	private static int PlayDay(int seed, int day, double accuracy, double patienceRemaining)
	{
		var avail = Menu.AvailableOnDay(day).ToList();
		var plan = DayPlan.CreateDefault(avail);
		int coins = 0;
		foreach (var a in new CustomerSpawner(seed).BuildSchedule(day, DayLength, avail, plan))
		{
			var item = Menu.Get(a.Item);
			double acc = item.Kind == ItemKind.Pastry ? 1.0 : accuracy;
			coins += TipCalculator.Calculate(item, patienceRemaining, acc, a.Mood, plan.IsSpecial(a.Item)).Total;
		}
		return coins;
	}

	private static double Average(int day, double accuracy, double patience) =>
		Enumerable.Range(1, 30).Average(seed => PlayDay(seed, day, accuracy, patience));

	[Fact]
	public void Day1_average_player_earns_a_modest_amount()
	{
		double avg = Average(1, 0.7, 0.6);
		_out.WriteLine($"day 1 accuracy 0.7 patience 0.6: {avg:F1} coins");
		// This sim serves EVERY customer, so it is a ceiling: real players lose some to walkouts. Target band for a
		// real average day is 20-45 (GAME_RULES); the sim measures ~44, so the assertion allows 15..50 to stay robust.
		Assert.InRange(avg, 15, 50);
	}

	[Theory]
	[InlineData(0.4, 0.5)]
	[InlineData(0.7, 0.6)]
	[InlineData(0.95, 0.8)]
	public void Earnings_grow_with_day_number(double accuracy, double patience)
	{
		var perDay = Enumerable.Range(1, 5).Select(d => Average(d, accuracy, patience)).ToList();
		_out.WriteLine($"acc {accuracy}: " + string.Join(", ", perDay.Select(x => x.ToString("F1"))));
		for (int i = 1; i < perDay.Count; i++) Assert.True(perDay[i] > perDay[i - 1], $"day {i + 1} should beat day {i}");
	}

	[Fact]
	public void Better_play_earns_more()
	{
		Assert.True(Average(1, 0.95, 0.8) > Average(1, 0.7, 0.6));
		Assert.True(Average(1, 0.7, 0.6) > Average(1, 0.4, 0.5));
	}

	[Fact]
	public void Bad_player_still_earns_something_every_day()
	{
		for (int day = 1; day <= 5; day++)
			for (int seed = 1; seed <= 30; seed++)
				Assert.True(PlayDay(seed, day, 0.4, 0.3) > 0, $"seed {seed} day {day}");
	}

	/// <summary>WP-G: day-1 brewing is easier (wider zone, slower marker), so real day-1 accuracy rises. Quantify it and pin the ceiling.</summary>
	[Fact]
	public void Day1_easing_raises_accuracy_for_a_random_stop_but_the_day1_ceiling_holds()
	{
		double Random(int day)
		{
			var c = TimingBarMath.ConfigFor(BrewStep.Shot, 0.75, day);
			double sum = 0; int n = 0;
			for (double target = TimingBarMath.TargetMin; target <= TimingBarMath.TargetMax; target += 0.01)
				for (double pos = 0; pos <= 1; pos += 0.01, n++)
					sum += TimingBarMath.Accuracy(pos, target, c.PerfectHalfWidth, c.ZeroAccuracyDistance);
			return sum / n;
		}
		double d1 = Random(1), d2 = Random(2), d3 = Random(3);
		_out.WriteLine($"mean accuracy of a uniformly random stop: day 1 {d1:F3}, day 2 {d2:F3}, day 3+ {d3:F3}");
		Assert.True(d1 > d2 && d2 > d3);

		// The best a day-1 player can do (perfect brews, 0.8 patience left) is the sim's top row: ~49 coins.
		double ceiling = Average(1, 1.0, 0.8);
		_out.WriteLine($"day 1 ceiling (accuracy 1.0, patience 0.8): {ceiling:F1} coins");
		Assert.InRange(ceiling, 30, 55);
	}
}
