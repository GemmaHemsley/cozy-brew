using System;
using System.Linq;
using Xunit;

public class BakeryMixTests
{
	private static readonly Pt C = new(0, 0);

	private static MixModel Ready(ItemId p = ItemId.Croissant, Difficulty d = null)
	{
		var m = new MixModel(d ?? Difficulty.Default, p);
		foreach (var i in PastryRecipes.IngredientsFor(p)) Assert.True(m.TryAdd(i));
		return m;
	}

	private static void Circles(MixModel m, double circles, Func<int, double> r = null)
	{
		r ??= _ => 10;
		int n = (int)Math.Ceiling(circles * 2 * Math.PI / 0.2) + 1;
		for (int i = 0; i <= n; i++) { double a = i * 0.2; double rr = r(i); m.StirSample(new Pt(rr * Math.Cos(a), rr * Math.Sin(a)), C); }
	}

	[Fact] public void Recipes_present_with_times_and_toppings()
	{
		Assert.Equal(new[] { ItemId.Croissant, ItemId.Muffin, ItemId.Cookie, ItemId.Cake }, PastryRecipes.Pastries);
		Assert.Equal(60, PastryRecipes.BakeSeconds(ItemId.Croissant));
		Assert.Equal(75, PastryRecipes.BakeSeconds(ItemId.Muffin));
		Assert.Equal(40, PastryRecipes.BakeSeconds(ItemId.Cookie));
		Assert.Equal(120, PastryRecipes.BakeSeconds(ItemId.Cake));
		Assert.Equal(new[] { ToppingKind.Dust }, PastryRecipes.ToppingsFor(ItemId.Croissant));
		Assert.Equal(new[] { ToppingKind.Drizzle, ToppingKind.Streusel }, PastryRecipes.ToppingsFor(ItemId.Muffin));
		Assert.Equal(new[] { ToppingKind.Drizzle }, PastryRecipes.ToppingsFor(ItemId.Cookie));
		Assert.Equal(new[] { ToppingKind.Berries }, PastryRecipes.ToppingsFor(ItemId.Cake));
	}

	[Fact] public void Ingredient_lists_match_rules()
	{
		Assert.Equal(4, PastryRecipes.IngredientsFor(ItemId.Croissant).Count);
		Assert.Equal(6, PastryRecipes.IngredientsFor(ItemId.Muffin).Count);
		Assert.Contains(Ingredient.Choc, PastryRecipes.IngredientsFor(ItemId.Cookie));
		Assert.Equal(5, PastryRecipes.IngredientsFor(ItemId.Cake).Count);
	}

	[Fact] public void Non_pastry_throws()
	{
		Assert.Throws<ArgumentException>(() => PastryRecipes.IngredientsFor(ItemId.Latte));
		Assert.Throws<ArgumentException>(() => PastryRecipes.BakeSeconds(ItemId.Latte));
		Assert.Throws<ArgumentException>(() => PastryRecipes.ToppingsFor(ItemId.Latte));
	}

	[Fact] public void Wrong_and_duplicate_ingredients_rejected()
	{
		var m = new MixModel(Difficulty.Default, ItemId.Croissant);
		Assert.False(m.TryAdd(Ingredient.Egg));
		Assert.True(m.TryAdd(Ingredient.Flour));
		Assert.False(m.TryAdd(Ingredient.Flour));
		Assert.Single(m.Added);
		Assert.False(m.IsReady);
	}

	[Fact] public void Ready_when_all_added()
	{
		Assert.True(Ready(ItemId.Muffin).IsReady);
	}

	[Fact] public void Stirring_before_ready_does_nothing()
	{
		var m = new MixModel(Difficulty.Default, ItemId.Croissant);
		m.TryAdd(Ingredient.Flour);
		Circles(m, 5);
		Assert.Equal(0, m.Value);
		Assert.Equal(0, m.Finish().Score);
	}

	[Fact] public void Perfect_circle_beats_scribble()
	{
		var good = Ready(); Circles(good, 3);
		var bad = Ready(); Circles(bad, 3, i => i % 2 == 0 ? 4 : 16);
		Assert.True(good.Value > bad.Value);
		Assert.Equal(0.18, good.Value, 6);
	}

	[Fact] public void Bowl_state_thresholds()
	{
		var m = Ready();
		Assert.Equal(BowlState.Dry, m.Bowl);
		Circles(m, 4);   // 0.24
		Assert.Equal(BowlState.Streaky, m.Bowl);
		Circles(m, 5);   // ~0.54 still streaky
		Assert.Equal(BowlState.Streaky, m.Bowl);
		Circles(m, 2);
		Assert.Equal(BowlState.Smooth, m.Bowl);
		Assert.Equal(100, m.Finish().Score);
		Circles(m, 8);
		Assert.Equal(BowlState.Tough, m.Bowl);
	}

	[Fact] public void Overmixing_scores_low()
	{
		var m = Ready(); Circles(m, 20);
		Assert.Equal(1.0, m.Value, 6);
		Assert.Equal(BowlState.Tough, m.Bowl);
		Assert.True(m.Finish().Score <= MixModel.ToughMaxScore);
	}

	[Fact] public void Under_mixed_scores_by_falloff()
	{
		var m = Ready(); Circles(m, 6);   // 0.36, 0.19 under 0.55 => 100*(1-0.19/0.25)
		Assert.Equal(StepId.Mix, m.Finish().Step);
		Assert.Equal(24, m.Finish().Score, 0);
	}

	[Fact] public void Relaxed_widens_band()
	{
		var m = Ready(d: new Difficulty(1, Array.Empty<StationUpgrade>(), true));
		Assert.True(m.Band.Width > MixModel.StirBandMax - MixModel.StirBandMin);
	}

	// Value only moves in whole circles (0.06 x roundness), so step one circle at a time and check the
	// state flips exactly when Value first reaches the threshold.
	private static void AssertFlipsAt(Difficulty d, double threshold, BowlState before, BowlState after)
	{
		var m = Ready(ItemId.Croissant, d);
		for (int i = 0; i < 100; i++)
		{
			double prev = m.Value; var prevState = m.Bowl;
			Circles(m, 1);
			if (m.Value >= threshold && prev < threshold)
			{
				Assert.Equal(before, prevState);
				Assert.Equal(after, m.Bowl);
				return;
			}
		}
		Assert.Fail("threshold never crossed");
	}

	[Fact] public void Bowl_state_boundaries_0_20_0_55_0_78_0_90()
	{
		var d = Difficulty.Default;
		AssertFlipsAt(d, 0.20, BowlState.Dry, BowlState.Streaky);
		AssertFlipsAt(d, 0.55, BowlState.Streaky, BowlState.Smooth);
		AssertFlipsAt(d, 0.78, BowlState.Smooth, BowlState.Smooth);   // above the band max it stays Smooth
		AssertFlipsAt(d, 0.90, BowlState.Smooth, BowlState.Tough);
	}

	[Fact] public void Tough_starts_at_band_max_under_Relaxed()
	{
		var d = new Difficulty(1, Array.Empty<StationUpgrade>(), true);
		double start = Math.Max(MixModel.ToughFrom, Ready(ItemId.Croissant, d).Band.Max);
		Assert.True(start < 1);
		AssertFlipsAt(d, start, BowlState.Smooth, BowlState.Tough);
	}
}
