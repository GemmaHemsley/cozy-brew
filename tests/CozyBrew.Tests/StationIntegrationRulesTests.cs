using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

public class StationIntegrationRulesTests
{
	[Theory]
	[InlineData(0, 0)]
	[InlineData(100, 1)]
	[InlineData(88, 0.88)]
	[InlineData(-5, 0)]
	[InlineData(140, 1)]
	[InlineData(double.NaN, 0)]
	public void QualityMap_is_score_over_100_clamped(double score, double expected) =>
		Assert.Equal(expected, QualityMap.ToAccuracy(score), 9);

	[Theory]
	[InlineData(Stars.Three, true, true)]
	[InlineData(Stars.Three, false, false)]
	[InlineData(Stars.Two, true, false)]
	[InlineData(Stars.One, true, false)]
	[InlineData(Stars.None, true, false)]
	public void Only_three_stars_on_a_regular_earn_a_chat_point(Stars stars, bool regular, bool expected) =>
		Assert.Equal(expected, FriendshipRule.EarnsChatPoint(stars, regular));

	[Theory]
	[InlineData(ItemId.Latte, false, OrderRoute.CoffeeStations)]
	[InlineData(ItemId.Latte, true, OrderRoute.CoffeeStations)]
	[InlineData(ItemId.IcedCoffee, false, OrderRoute.CoffeeStations)]
	[InlineData(ItemId.Muffin, false, OrderRoute.FromStock)]
	[InlineData(ItemId.Cake, false, OrderRoute.FromStock)]
	[InlineData(ItemId.Cookie, true, OrderRoute.BakeryMadeToOrder)]
	[InlineData(ItemId.Croissant, true, OrderRoute.BakeryMadeToOrder)]
	public void Routing_sends_drinks_to_coffee_special_pastries_to_the_bakery_and_the_rest_to_stock(ItemId item, bool special, OrderRoute expected) =>
		Assert.Equal(expected, OrderRouting.For(item, special));

	[Fact]
	public void Routing_covers_every_menu_item() =>
		Assert.All(Menu.All, i => Assert.True(Enum.IsDefined(OrderRouting.For(i.Id, true))));

	[Theory]
	[InlineData(100, Stars.Three, 1.0)]
	[InlineData(90, Stars.Three, 0.9)]
	[InlineData(89.9, Stars.Two, 0.899)]
	[InlineData(70, Stars.Two, 0.7)]
	[InlineData(40, Stars.One, 0.4)]
	[InlineData(39, Stars.None, 0.39)]
	public void Evaluator_maps_score_to_stars_and_accuracy(double score, Stars stars, double accuracy)
	{
		var required = new[] { StepId.Grind, StepId.Tamp, StepId.Pull };
		var results = required.Select(s => StepResult.Of(s, score)).ToList();
		var outcome = OrderEvaluator.Evaluate(required, results);
		Assert.Equal(score, outcome.Score, 9);
		Assert.Equal(stars, outcome.Stars);
		Assert.Equal(accuracy, outcome.Accuracy, 9);
	}

	[Fact]
	public void Evaluator_weights_steps_like_OrderScore()
	{
		var required = new[] { StepId.Grind, StepId.Tamp, StepId.Pull };
		var results = new[] { StepResult.Of(StepId.Grind, 100), StepResult.Of(StepId.Tamp, 100), StepResult.Of(StepId.Pull, 0) };
		// (15 x 100 + 20 x 100 + 25 x 0) / 60
		Assert.Equal(3500.0 / 60, OrderEvaluator.Evaluate(required, results).Score, 9);
	}

	[Fact]
	public void ToResult_converts_the_screen_step_name_and_clamps()
	{
		Assert.Equal(new StepResult(StepId.Steam, 100), OrderEvaluator.ToResult("Steam", 130));
		Assert.Equal(StepId.Bake, OrderEvaluator.ToResult("Bake", 10).Step);
		Assert.Throws<ArgumentException>(() => OrderEvaluator.ToResult("Froth", 50));
	}

	[Fact]
	public void Perfect_scores_make_a_three_star_tip_that_beats_a_poor_one()
	{
		var latte = Menu.Get(ItemId.Latte);
		var perfect = TipCalculator.Calculate(latte, 1.0, QualityMap.ToAccuracy(100), Mood.Cheerful, false);
		var poor = TipCalculator.Calculate(latte, 1.0, QualityMap.ToAccuracy(20), Mood.Cheerful, false);
		Assert.Equal(4, perfect.Tip);
		Assert.True(poor.Tip < perfect.Tip);
		Assert.Equal(4, poor.Sale); // the sale is always paid
	}

	[Theory]
	[InlineData(0, PourPattern.Blob)]
	[InlineData(1, PourPattern.Blob)]
	[InlineData(2, PourPattern.Heart)]
	[InlineData(3, PourPattern.Heart)]
	[InlineData(4, PourPattern.Tulip)]
	[InlineData(5, PourPattern.Rosetta)]
	public void Pour_patterns_unlock_with_hearts(int hearts, PourPattern expected) =>
		Assert.Equal(expected, PourUnlocks.BestPattern(hearts));

	[Fact]
	public void Relaxed_pauses_the_oven_off_the_oven_tab_only()
	{
		Assert.True(OvenPolicy.ShouldPause(true, false));
		Assert.False(OvenPolicy.ShouldPause(true, true));
		Assert.False(OvenPolicy.ShouldPause(false, false));
	}

	[Fact]
	public void OvenPolicy_sets_pause_and_prep_speed()
	{
		var oven = new Oven(Difficulty.Default);
		OvenPolicy.Apply(oven, relaxed: true, onOvenTab: false, prep: true);
		Assert.True(oven.Paused);
		Assert.Equal(Oven.PrepOvenSpeed, oven.SpeedMultiplier);
		OvenPolicy.Apply(oven, relaxed: false, onOvenTab: false, prep: false);
		Assert.False(oven.Paused);
		Assert.Equal(1, oven.SpeedMultiplier);
	}

	[Fact]
	public void A_paused_oven_does_not_advance_and_a_prep_oven_runs_four_times_faster()
	{
		var oven = new Oven(Difficulty.Default);
		oven.Insert(0, ItemId.Croissant, 80);
		OvenPolicy.Apply(oven, true, false, false);
		oven.Tick(10);
		Assert.Equal(0, oven.Slots[0].Elapsed);
		OvenPolicy.Apply(oven, false, false, true);
		oven.Tick(10);
		Assert.Equal(40, oven.Slots[0].Elapsed, 9);
	}

	[Fact]
	public void Ticket_text_is_short()
	{
		Assert.Equal("Iced", TicketText.ItemShort(ItemId.IcedCoffee));
		Assert.Equal("Latte", TicketText.ItemShort(ItemId.Latte));
		Assert.Equal("Croiss.", TicketText.ItemShort(ItemId.Croissant));
		Assert.Equal("Juniper", TicketText.NameShort("Juniper"));
		Assert.Equal(TicketText.MaxChars, TicketText.NameShort("Bartholomew").Length);
		Assert.Equal("", TicketText.NameShort(null));
		Assert.All(Menu.All, i => Assert.True(TicketText.ItemShort(i.Id).Length <= TicketText.MaxChars));
	}

	[Fact]
	public void Batch_quality_matches_BatchBake()
	{
		var batch = new BatchBake(ItemId.Muffin, Difficulty.Default, new Random(1));
		batch.SubmitMix(StepResult.Of(StepId.Mix, 80));
		batch.SubmitBake(StepResult.Of(StepId.Bake, 100));
		Assert.Equal(batch.Quality, BatchQuality.Of(80, 100), 9);
		Assert.Equal((30 * 80 + 40 * 100) / 70.0, BatchQuality.Of(80, 100), 9);
	}
}
