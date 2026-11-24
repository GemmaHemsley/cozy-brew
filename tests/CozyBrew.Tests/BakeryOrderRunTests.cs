using System;
using Xunit;

public class BakeryOrderRunTests
{
	[Fact] public void Steps_run_in_order_and_final_score_is_weighted()
	{
		var r = new BakeryOrderRun(ItemId.Muffin, Difficulty.Default, new Random(1));
		Assert.Equal(new[] { StepId.Mix, StepId.Bake, StepId.Top }, r.Steps);
		Assert.Equal(StepId.Mix, r.Current);
		Assert.False(r.Submit(StepResult.Of(StepId.Bake, 100)));   // out of order
		Assert.True(r.Submit(StepResult.Of(StepId.Mix, 100)));
		Assert.Equal(StepId.Bake, r.Current);
		Assert.True(r.Submit(StepResult.Of(StepId.Bake, 50)));
		Assert.False(r.IsDone);
		Assert.True(r.Submit(StepResult.Of(StepId.Top, 0)));
		Assert.True(r.IsDone);
		Assert.False(r.Submit(StepResult.Of(StepId.Top, 0)));
		Assert.Equal((30 * 100 + 40 * 50 + 30 * 0) / 100.0, r.FinalScore, 6);   // 50
	}

	[Fact] public void FinalScore_before_done_throws()
	{
		var r = new BakeryOrderRun(ItemId.Cookie, Difficulty.Default, new Random(1));
		Assert.Throws<InvalidOperationException>(() => r.FinalScore);
	}

	[Fact] public void Default_and_chosen_topping()
	{
		Assert.Equal(ToppingKind.Drizzle, new BakeryOrderRun(ItemId.Muffin, Difficulty.Default, new Random(1)).Topping.Kind);
		Assert.Equal(ToppingKind.Streusel, new BakeryOrderRun(ItemId.Muffin, Difficulty.Default, new Random(1), ToppingKind.Streusel).Topping.Kind);
		Assert.Equal(ToppingKind.Dust, new BakeryOrderRun(ItemId.Croissant, Difficulty.Default, new Random(1)).Topping.Kind);
		Assert.NotNull(new BakeryOrderRun(ItemId.Cake, Difficulty.Default, new Random(1)).Mix);
	}

	[Fact] public void BatchBake_quality_and_count()
	{
		var b = new BatchBake(ItemId.Cookie, Difficulty.Default, new Random(1));
		Assert.Equal(4, b.Count);
		Assert.False(b.SubmitBake(StepResult.Of(StepId.Bake, 50)));   // mix first
		Assert.False(b.SubmitMix(StepResult.Of(StepId.Bake, 50)));
		Assert.Null(b.MixQuality);
		Assert.True(b.SubmitMix(StepResult.Of(StepId.Mix, 100)));
		Assert.False(b.SubmitMix(StepResult.Of(StepId.Mix, 100)));
		Assert.Equal(100, b.MixQuality);
		Assert.False(b.IsDone);
		Assert.Throws<InvalidOperationException>(() => b.Quality);
		Assert.True(b.SubmitBake(StepResult.Of(StepId.Bake, 50)));
		Assert.True(b.IsDone);
		Assert.Equal((30 * 100 + 40 * 50) / 70.0, b.Quality, 6);
		Assert.Equal(ItemId.Cookie, b.Pastry);
	}

	[Fact] public void Batch_occupies_one_oven_slot()
	{
		var b = new BatchBake(ItemId.Cookie, Difficulty.Default, new Random(1));
		Assert.Equal(BatchBake.BatchSize, b.Count);
		Assert.True(b.SubmitMix(StepResult.Of(StepId.Mix, 90)));
		var o = new Oven(Difficulty.Default);
		Assert.True(o.Insert(0, b.Pastry, b.MixQuality.Value));   // the whole batch goes in as one slot
		Assert.NotNull(o.Slots[0]); Assert.Null(o.Slots[1]); Assert.Null(o.Slots[2]);
		Assert.Equal(90, o.Slots[0].Quality);
	}
}
