using System;
using Xunit;

public class CoffeeOrderRunTests
{
	private static CoffeeOrderRun Make(ItemId d) => new(d, Difficulty.Default, new Random(3));

	[Fact] public void Espresso_runs_three_steps_then_done()
	{
		var r = Make(ItemId.Espresso);
		Assert.False(r.IsDone); Assert.Equal(StepId.Grind, r.Current);
		Assert.True(r.Submit(StepResult.Of(StepId.Grind, 100)));
		Assert.True(r.Submit(StepResult.Of(StepId.Tamp, 100)));
		Assert.False(r.IsDone);
		Assert.True(r.Submit(StepResult.Of(StepId.Pull, 100)));
		Assert.True(r.IsDone); Assert.Equal(3, r.Results.Count);
	}
	[Fact] public void Latte_has_five_steps_and_rejects_out_of_order()
	{
		var r = Make(ItemId.Latte);
		Assert.Equal(5, r.Steps.Count);
		Assert.False(r.Submit(StepResult.Of(StepId.Pull, 100)));   // not current
		Assert.Empty(r.Results);
		Assert.Equal(StepId.Grind, r.Current);
		foreach (var s in r.Steps) Assert.True(r.Submit(StepResult.Of(s, 80)));
		Assert.True(r.IsDone);
		Assert.False(r.Submit(StepResult.Of(StepId.Pour, 80)));    // already done
		Assert.Equal(5, r.Results.Count);
	}
	[Fact] public void Models_are_created_lazily_and_only_for_used_steps()
	{
		var r = Make(ItemId.Latte);
		Assert.NotNull(r.Grind); Assert.Null(r.Tamp); Assert.Null(r.Shot); Assert.Null(r.Steam); Assert.Null(r.Pour); Assert.Null(r.Whisk);
		r.Submit(StepResult.Of(StepId.Grind, 100));
		Assert.NotNull(r.Tamp);
		var m = Make(ItemId.Matcha);
		Assert.NotNull(m.Whisk); Assert.Null(m.Grind);
		var c = Make(ItemId.Cocoa);
		Assert.NotNull(c.Steam); Assert.Null(c.Grind);
	}
	[Fact] public void Dose_and_tamp_quality_feed_the_shot()
	{
		var r = Make(ItemId.Latte);
		r.Grind.Hold(); while (r.Grind.Grams < 16) r.Grind.Tick(0.01);
		var g = r.Grind.Finish();
		r.Submit(g);
		Assert.Equal(r.Grind.Grams, r.DoseGrams);
		r.Submit(StepResult.Of(StepId.Tamp, 50));   // Uneven
		Assert.NotNull(r.Shot);
		Assert.Equal(25 + (r.DoseGrams - 18) * 1.5 - 3, r.Shot.Window.Min, 6);
	}
	[Fact] public void Final_score_matches_worked_example()
	{
		// Espresso weights 15/20/25: (15x100 + 20x50 + 25x80) / 60 = 75.
		var r = Make(ItemId.Espresso);
		r.Submit(StepResult.Of(StepId.Grind, 100)); r.Submit(StepResult.Of(StepId.Tamp, 50)); r.Submit(StepResult.Of(StepId.Pull, 80));
		Assert.Equal(75, r.FinalScore, 9);
		Assert.Throws<InvalidOperationException>(() => Make(ItemId.Latte).FinalScore);
	}
	[Fact] public void Pastries_are_rejected()
	{
		Assert.Throws<ArgumentException>(() => Make(ItemId.Croissant));
	}
	[Fact] public void Full_playthrough_with_real_models_scores_well()
	{
		var r = Make(ItemId.Espresso);
		r.Grind.Hold(); while (r.Grind.Grams < 18) r.Grind.Tick(0.01);
		r.Submit(r.Grind.Finish());
		r.Tamp.Hold();
		for (int i = 0; i < 170; i++) { r.Tamp.Steer(-r.Tamp.Bubble.X, -r.Tamp.Bubble.Y); r.Tamp.Tick(0.01); }
		r.Submit(r.Tamp.Finish());
		r.Shot.Start(); for (int i = 0; i < 2750; i++) r.Shot.Tick(0.01);
		r.Submit(r.Shot.Stop());
		Assert.True(r.IsDone); Assert.Equal(100, r.FinalScore, 6);
	}
}
