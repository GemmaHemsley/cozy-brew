using System;
using Xunit;

/// <summary>WP-O review fixes: bad batches never downgrade the case, cancelled specials never lose their pastry, special-bake oven policy.</summary>
public class StationIntegrationReviewTests
{
	private static DayPlan Plan(int croissant, int muffin, int cookie)
	{
		var plan = new DayPlan();
		Assert.True(plan.TrySetStock(ItemId.Croissant, croissant));
		Assert.True(plan.TrySetStock(ItemId.Muffin, muffin));
		Assert.True(plan.TrySetStock(ItemId.Cookie, cookie));
		return plan;
	}

	[Fact]
	public void A_burnt_batch_does_not_replace_a_full_case_of_better_pastries()
	{
		var plan = Plan(4, 4, 4);
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		var r = StockPlanner.ApplyBatch(plan, stock, ItemId.Croissant, 4, 10);
		Assert.Equal(default, r);
		Assert.Equal(4, plan.GetStock(ItemId.Croissant));
		Assert.Equal(75, stock.QualityOf(ItemId.Croissant), 9);
	}

	[Fact]
	public void A_batch_of_equal_quality_does_not_replace()
	{
		var plan = Plan(4, 4, 4);
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		Assert.Equal(default, StockPlanner.ApplyBatch(plan, stock, ItemId.Croissant, 4, 75));
	}

	[Fact]
	public void A_bad_batch_still_fills_free_room_but_replaces_nothing()
	{
		var plan = Plan(6, 2, 0); // 8 of 12, four free
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		var r = StockPlanner.ApplyBatch(plan, stock, ItemId.Croissant, 4, 10);
		Assert.Equal(new BatchStocking(4, 0), r);
		Assert.Equal(10, plan.GetStock(ItemId.Croissant));
	}

	[Fact]
	public void A_bad_batch_into_partial_room_adds_what_fits_and_does_not_replace_the_rest()
	{
		var plan = Plan(6, 3, 0); // 9 of 12: three free
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		var r = StockPlanner.ApplyBatch(plan, stock, ItemId.Croissant, 4, 10);
		Assert.Equal(new BatchStocking(3, 0), r);
	}

	[Fact]
	public void ReturnOne_uses_free_room()
	{
		var plan = Plan(3, 3, 3);
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		Assert.True(StockPlanner.ReturnOne(plan, stock, ItemId.Cookie));
		Assert.Equal(4, plan.GetStock(ItemId.Cookie));
		Assert.Equal(4, stock.CountOf(ItemId.Cookie));
	}

	[Fact]
	public void ReturnOne_into_a_full_case_drops_the_lowest_quality_unit_and_keeps_the_returned_pastry()
	{
		var plan = Plan(4, 4, 3); // 11 of 12; cake not involved
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		StockPlanner.ApplyBatch(plan, stock, ItemId.Cookie, 1, 100); // fills the last slot: cookies 4 at 81.25
		Assert.Equal(12, plan.TotalStock);
		Assert.True(StockPlanner.ReturnOne(plan, stock, ItemId.Cookie));
		Assert.Equal(12, plan.TotalStock);
		Assert.Equal(12, stock.CountOf(ItemId.Croissant) + stock.CountOf(ItemId.Muffin) + stock.CountOf(ItemId.Cookie));
		// a plain croissant or muffin (Q75, the lowest) was dropped, the cookie came back
		Assert.Equal(5, plan.GetStock(ItemId.Cookie));
		Assert.Equal(7, plan.GetStock(ItemId.Croissant) + plan.GetStock(ItemId.Muffin));
	}

	[Fact]
	public void ReturnOne_into_a_case_full_of_the_same_pastry_keeps_the_count()
	{
		var plan = Plan(12, 0, 0);
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		Assert.True(StockPlanner.ReturnOne(plan, stock, ItemId.Croissant));
		Assert.Equal(12, plan.GetStock(ItemId.Croissant));
	}

	[Fact]
	public void ReturnOne_rejects_a_non_pastry()
	{
		var plan = Plan(1, 1, 1);
		var stock = new PastryStock();
		Assert.False(StockPlanner.ReturnOne(plan, stock, ItemId.Latte));
	}

	[Fact]
	public void Waiting_on_a_special_bake_runs_the_oven_at_4x_and_stops_draining_patience()
	{
		var oven = new Oven(Difficulty.Default);
		OvenPolicy.Apply(oven, false, true, false, waitingOnBake: true);
		Assert.Equal(Oven.PrepOvenSpeed, oven.SpeedMultiplier);
		Assert.False(OvenPolicy.PatienceDrains(true));
		// a normal drink order is unaffected
		OvenPolicy.Apply(oven, false, true, false, waitingOnBake: false);
		Assert.Equal(1, oven.SpeedMultiplier);
		Assert.True(OvenPolicy.PatienceDrains(false));
		// prep stays 4x, relaxed still pauses off the oven tab
		OvenPolicy.Apply(oven, true, false, true);
		Assert.Equal(Oven.PrepOvenSpeed, oven.SpeedMultiplier);
		Assert.True(oven.Paused);
	}

	[Fact]
	public void A_special_cake_bakes_in_30_seconds_at_4x()
	{
		var oven = new Oven(Difficulty.Default);
		oven.Insert(0, ItemId.Cake, 100, 5);
		OvenPolicy.Apply(oven, false, true, false, waitingOnBake: true);
		oven.Tick(PastryRecipes.BakeSeconds(ItemId.Cake) / Oven.PrepOvenSpeed * 0.7);
		Assert.Equal(BakeStage.Golden, oven.Slots[0].Stage);
	}

	[Fact]
	public void NeedsAttention_and_IsBusy_follow_the_oven()
	{
		var oven = new Oven(Difficulty.Default);
		Assert.False(OvenPolicy.NeedsAttention(oven));
		Assert.False(OvenPolicy.IsBusy(oven));
		oven.Insert(1, ItemId.Cookie, 80);
		Assert.True(OvenPolicy.IsBusy(oven));
		Assert.False(OvenPolicy.NeedsAttention(oven));
		oven.Tick(PastryRecipes.BakeSeconds(ItemId.Cookie) * 0.7);
		Assert.True(OvenPolicy.NeedsAttention(oven));
		oven.Tick(PastryRecipes.BakeSeconds(ItemId.Cookie));
		Assert.Equal(BakeStage.Burnt, oven.Slots[1].Stage);
		Assert.True(OvenPolicy.NeedsAttention(oven));
		oven.Enqueue(ItemId.Muffin, 50);
		oven.Clear();
		Assert.False(OvenPolicy.IsBusy(oven));
	}
}
