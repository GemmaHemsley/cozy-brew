using System;
using System.Linq;
using Xunit;

public class BakeryToppingTests
{
	private static ToppingModel Make(ItemId p, ToppingKind k, int seed = 1, Difficulty d = null) =>
		new(d ?? Difficulty.Default, p, k, new Random(seed));

	[Fact] public void Perfect_drizzle_scores_high_and_none_scores_zero()
	{
		var t = Make(ItemId.Cookie, ToppingKind.Drizzle);
		Assert.Equal(ToppingModel.DrizzleGhostPoints, t.Ghost.Count);
		Assert.Equal(0, t.Finish().Score);
		foreach (var g in t.Ghost) t.DrizzleSample(g);
		Assert.True(t.Finish().Score >= 95);
		Assert.Equal(StepId.Top, t.Finish().Step);
	}

	[Fact] public void Drizzle_spill_costs_points()
	{
		var t = Make(ItemId.Cookie, ToppingKind.Drizzle);
		foreach (var g in t.Ghost) t.DrizzleSample(g);
		for (int i = 0; i < 24; i++) t.DrizzleSample(new Pt(0.02, 0.02));
		Assert.True(t.Finish().Score < 80);
	}

	[Fact] public void Ghost_is_inside_unit_square_for_all_shapes_and_seeded()
	{
		for (int s = 0; s < 10; s++)
			foreach (var p in Make(ItemId.Cookie, ToppingKind.Drizzle, s).Ghost) { Assert.InRange(p.X, 0, 1); Assert.InRange(p.Y, 0, 1); }
		Assert.Equal(Make(ItemId.Cookie, ToppingKind.Drizzle, 5).Ghost, Make(ItemId.Cookie, ToppingKind.Drizzle, 5).Ghost);
	}

	[Fact] public void Dust_in_band_is_full_and_above_loses_points()
	{
		var t = Make(ItemId.Croissant, ToppingKind.Dust);
		Assert.Equal(0, t.Finish().Score);
		for (int i = 0; i < 12; i++) t.DustAdd(0.25);  // 0.75
		Assert.Equal(0.75, t.Coverage, 6);
		Assert.Equal(100, t.Finish().Score);
		for (int i = 0; i < 12; i++) t.DustAdd(0.25);
		Assert.Equal(1.0, t.Coverage);
		Assert.True(t.Finish().Score < 100 && t.Finish().Score > 0);
		t.DustAdd(-5); t.DustAdd(0); Assert.Equal(1.0, t.Coverage);
	}

	[Theory]
	[InlineData(ToppingKind.Streusel, ItemId.Muffin, 5)]
	[InlineData(ToppingKind.Berries, ItemId.Cake, 6)]
	public void Place_all_spots_hit_is_100(ToppingKind k, ItemId p, int n)
	{
		var t = Make(p, k); Assert.Equal(n, t.Spots.Count);
		foreach (var s in t.Spots) { Assert.InRange(s.X, 0, 1); t.Click(s); }
		Assert.Equal(100, t.Finish().Score);
		Assert.Equal(0, t.ExtraClicks);
	}

	[Fact] public void Place_misses_and_extra_clicks_reduce_score()
	{
		var t = Make(ItemId.Muffin, ToppingKind.Streusel);
		for (int i = 0; i < 4; i++) t.Click(t.Spots[i]);
		Assert.Equal(80, t.Finish().Score, 6);
		t.Click(new Pt(-5, -5));          // off any spot
		Assert.Equal(75, t.Finish().Score, 6);
		t.Click(t.Spots[4]);              // last hit
		t.Click(t.Spots[4]);              // spot already used: extra
		Assert.Equal(90, t.Finish().Score, 6);
	}

	[Fact] public void Place_score_floors_at_zero_and_no_clicks_is_zero()
	{
		var t = Make(ItemId.Cake, ToppingKind.Berries);
		Assert.Equal(0, t.Finish().Score);
		for (int i = 0; i < 30; i++) t.Click(new Pt(9, 9));
		Assert.Equal(0, t.Finish().Score);
	}

	[Fact] public void Wrong_topping_for_pastry_throws()
	{
		Assert.Throws<ArgumentException>(() => Make(ItemId.Croissant, ToppingKind.Drizzle));
		Assert.Throws<ArgumentException>(() => Make(ItemId.Cake, ToppingKind.Dust));
	}

	[Fact] public void Relaxed_enlarges_place_radius()
	{
		var rel = new Difficulty(1, Array.Empty<StationUpgrade>(), true);
		var t = Make(ItemId.Cake, ToppingKind.Berries, 1, rel);
		var s = t.Spots[0];
		t.Click(new Pt(s.X + 0.4, s.Y));   // 0.4 away: outside 0.25 but inside 0.5
		Assert.Equal(0, t.ExtraClicks);
	}
}
