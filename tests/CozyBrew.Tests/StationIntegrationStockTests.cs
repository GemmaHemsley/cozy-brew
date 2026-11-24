using System;
using System.Linq;
using Xunit;

public class StationIntegrationStockTests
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
	public void Empty_stock_has_the_plain_quality()
	{
		var stock = new PastryStock();
		Assert.Equal(75, stock.QualityOf(ItemId.Muffin));
		Assert.Equal(0, stock.CountOf(ItemId.Muffin));
		Assert.Equal(75, stock.Take(ItemId.Muffin)); // nothing to take: harmless
		Assert.Equal(0, stock.CountOf(ItemId.Muffin));
	}

	[Fact]
	public void A_batch_sets_the_quality_and_count()
	{
		var stock = new PastryStock();
		stock.AddBatch(ItemId.Croissant, 4, 90);
		Assert.Equal(4, stock.CountOf(ItemId.Croissant));
		Assert.Equal(90, stock.QualityOf(ItemId.Croissant), 9);
	}

	[Fact]
	public void Two_batches_average_by_count()
	{
		var stock = new PastryStock();
		stock.AddBatch(ItemId.Croissant, 4, 100);
		stock.AddBatch(ItemId.Croissant, 4, 60);
		Assert.Equal(8, stock.CountOf(ItemId.Croissant));
		Assert.Equal(80, stock.QualityOf(ItemId.Croissant), 9);
	}

	[Fact]
	public void Taking_decrements_and_returns_the_average_and_resets_when_empty()
	{
		var stock = new PastryStock();
		stock.AddBatch(ItemId.Cookie, 2, 100);
		Assert.Equal(100, stock.Take(ItemId.Cookie), 9);
		Assert.Equal(1, stock.CountOf(ItemId.Cookie));
		Assert.Equal(100, stock.Take(ItemId.Cookie), 9);
		Assert.Equal(0, stock.CountOf(ItemId.Cookie));
		Assert.Equal(75, stock.QualityOf(ItemId.Cookie));
	}

	[Fact]
	public void SetPlain_adds_store_bought_units_and_removing_keeps_the_average()
	{
		var stock = new PastryStock();
		stock.AddBatch(ItemId.Muffin, 4, 95);
		stock.SetPlain(ItemId.Muffin, 8); // four plain (75) join four at 95
		Assert.Equal(85, stock.QualityOf(ItemId.Muffin), 9);
		stock.SetPlain(ItemId.Muffin, 2);
		Assert.Equal(2, stock.CountOf(ItemId.Muffin));
		Assert.Equal(85, stock.QualityOf(ItemId.Muffin), 9);
		stock.SetPlain(ItemId.Muffin, 0);
		Assert.Equal(75, stock.QualityOf(ItemId.Muffin));
	}

	[Fact]
	public void Replacing_old_units_drops_them_from_the_average()
	{
		var stock = new PastryStock();
		stock.SetPlain(ItemId.Muffin, 4);               // four at 75
		stock.AddBatch(ItemId.Muffin, 4, 95, replacing: 4);
		Assert.Equal(4, stock.CountOf(ItemId.Muffin));  // net change 0
		Assert.Equal(95, stock.QualityOf(ItemId.Muffin), 9);
	}

	[Fact]
	public void Bad_input_is_clamped()
	{
		var stock = new PastryStock();
		stock.AddBatch(ItemId.Cake, 4, 500);
		Assert.Equal(100, stock.QualityOf(ItemId.Cake));
		stock.AddBatch(ItemId.Cake, 0, 0);
		Assert.Equal(4, stock.CountOf(ItemId.Cake));
		stock.AddBatch(ItemId.Cake, 4, double.NaN);
		Assert.Equal((4 * 100 + 4 * 75) / 8.0, stock.QualityOf(ItemId.Cake), 9);
		stock.Clear();
		Assert.Equal(0, stock.CountOf(ItemId.Cake));
	}

	[Fact]
	public void A_batch_fills_free_room_in_the_case()
	{
		var plan = Plan(2, 2, 2); // 6 of 12
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		var r = StockPlanner.ApplyBatch(plan, stock, ItemId.Muffin, BatchBake.BatchSize, 90);
		Assert.Equal(new BatchStocking(4, 0), r);
		Assert.Equal(6, plan.GetStock(ItemId.Muffin));
		Assert.Equal(10, plan.TotalStock);
		Assert.Equal(6, stock.CountOf(ItemId.Muffin));
		// two plain at 75 and four at 90
		Assert.Equal((2 * 75 + 4 * 90) / 6.0, stock.QualityOf(ItemId.Muffin), 9);
	}

	[Fact]
	public void A_batch_into_a_full_case_replaces_older_units_of_the_same_pastry()
	{
		var plan = Plan(4, 4, 4); // 12 of 12
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		var r = StockPlanner.ApplyBatch(plan, stock, ItemId.Cookie, 4, 100);
		Assert.Equal(new BatchStocking(0, 4), r);
		Assert.Equal(12, plan.TotalStock);
		Assert.Equal(4, plan.GetStock(ItemId.Cookie));
		Assert.Equal(100, stock.QualityOf(ItemId.Cookie), 9);
		Assert.Equal(75, stock.QualityOf(ItemId.Muffin));
	}

	[Fact]
	public void A_partly_fitting_batch_adds_then_replaces()
	{
		var plan = Plan(1, 8, 1); // 10 of 12, two free
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		var r = StockPlanner.ApplyBatch(plan, stock, ItemId.Muffin, 4, 100);
		Assert.Equal(new BatchStocking(2, 2), r);
		Assert.Equal(10, plan.GetStock(ItemId.Muffin));
		Assert.Equal(12, plan.TotalStock);
		// six old plain units kept, four fresh at 100
		Assert.Equal((6 * 75 + 4 * 100) / 10.0, stock.QualityOf(ItemId.Muffin), 9);
	}

	[Fact]
	public void A_batch_with_no_room_and_no_stock_of_that_pastry_changes_nothing()
	{
		var plan = Plan(6, 6, 0);
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		Assert.False(StockPlanner.CanStock(plan, ItemId.Cookie));
		Assert.Equal(default, StockPlanner.ApplyBatch(plan, stock, ItemId.Cookie, 4, 100));
		Assert.Equal(12, plan.TotalStock);
		Assert.True(StockPlanner.CanStock(plan, ItemId.Muffin));
	}

	[Fact]
	public void Walk_in_orders_decrement_plan_and_stock_together_and_use_the_batch_quality()
	{
		var plan = Plan(0, 2, 0);
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		StockPlanner.ApplyBatch(plan, stock, ItemId.Muffin, 4, 95);
		Assert.Equal(6, plan.GetStock(ItemId.Muffin));
		for (int i = 0; i < 6; i++)
		{
			Assert.True(plan.TryTakePastry(ItemId.Muffin));
			double q = stock.Take(ItemId.Muffin);
			Assert.InRange(QualityMap.ToAccuracy(q), 0.75, 0.95);
			Assert.Equal(plan.GetStock(ItemId.Muffin), stock.CountOf(ItemId.Muffin));
		}
		Assert.False(plan.TryTakePastry(ItemId.Muffin));
	}

	[Fact]
	public void Sync_makes_counts_equal_after_plus_minus_changes()
	{
		var plan = Plan(4, 4, 4);
		var stock = new PastryStock();
		StockPlanner.Sync(plan, stock);
		plan.TrySetStock(ItemId.Croissant, 2);
		plan.TrySetStock(ItemId.Cookie, 6);
		StockPlanner.Sync(plan, stock);
		foreach (var p in PastryRecipes.Pastries) Assert.Equal(plan.GetStock(p), stock.CountOf(p));
	}

	[Fact]
	public void Plain_stock_tips_less_than_a_perfect_batch_but_the_sale_is_paid()
	{
		var muffin = Menu.Get(ItemId.Muffin);
		var plain = TipCalculator.Calculate(muffin, 1.0, QualityMap.ToAccuracy(PastryStock.DefaultStockQuality), Mood.Cheerful, false);
		var perfect = TipCalculator.Calculate(muffin, 1.0, QualityMap.ToAccuracy(100), Mood.Cheerful, false);
		Assert.True(plain.Tip <= perfect.Tip);
		Assert.Equal(muffin.Price, plain.Sale);
	}

	[Fact]
	public void A_special_pastry_is_bounded_by_stock_and_still_decrements_it()
	{
		// P9: routed to the bakery, but the spawner only orders it while stock remains and the order takes one item.
		var plan = Plan(0, 0, 2);
		plan.Special = ItemId.Cookie;
		Assert.Equal(OrderRoute.BakeryMadeToOrder, OrderRouting.For(ItemId.Cookie, plan.IsSpecial(ItemId.Cookie)));
		Assert.True(plan.TryTakePastry(ItemId.Cookie));
		Assert.Equal(1, plan.GetStock(ItemId.Cookie));
	}
}
