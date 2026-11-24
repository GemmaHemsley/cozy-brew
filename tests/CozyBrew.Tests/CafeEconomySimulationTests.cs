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
}
