using System;
using Xunit;

public class BakeryOvenTests
{
	private static Oven NewOven() => new(Difficulty.Default);
	// A croissant bakes 60 s, so seconds == fraction x 60.
	private static Oven With(double fraction)
	{
		var o = NewOven(); o.Insert(0, ItemId.Croissant, 80); o.Tick(fraction * 60); return o;
	}

	[Theory]
	[InlineData(0.0, BakeStage.Raw)] [InlineData(0.34, BakeStage.Raw)] [InlineData(0.35, BakeStage.Under)]
	[InlineData(0.63, BakeStage.Under)] [InlineData(0.64, BakeStage.Golden)] [InlineData(0.92, BakeStage.Golden)]
	[InlineData(0.93, BakeStage.Burnt)] [InlineData(1.0, BakeStage.Burnt)]
	public void Stage_thresholds(double f, BakeStage s) => Assert.Equal(s, With(f).Slots[0].Stage);

	[Theory]
	[InlineData(0.20, 0)] [InlineData(0.64, 100)] [InlineData(0.70, 100)] [InlineData(0.82, 100)]
	[InlineData(0.93, 10)] [InlineData(1.0, 10)]
	public void Scores(double f, double expected)
	{
		var o = With(f);
		var r = o.Pull(0, out _);
		Assert.Equal(StepId.Bake, r.Value.Step);
		Assert.Equal(expected, r.Value.Score, 6);
	}

	[Fact] public void Under_ramp_and_overdone_ramp()
	{
		Assert.Equal(20, NewOven().ScoreAt(0.35), 6);
		Assert.Equal(60, NewOven().ScoreAt(0.495), 3);
		double mid = NewOven().ScoreAt((0.82 + 0.93) / 2);
		Assert.Equal(75, mid, 6);
		Assert.Equal(50, NewOven().ScoreAt(0.9299999), 3);
	}

	[Fact] public void Three_slots_independent()
	{
		var o = NewOven();
		Assert.Equal(3, o.Slots.Count);
		Assert.True(o.Insert(0, ItemId.Cookie, 50));
		o.Tick(10);
		Assert.True(o.Insert(2, ItemId.Cake, 90));
		o.Tick(10);
		Assert.Equal(20, o.Slots[0].Elapsed, 6);
		Assert.Equal(10, o.Slots[2].Elapsed, 6);
		Assert.Null(o.Slots[1]);
		o.Pull(0, out _);
		Assert.NotNull(o.Slots[2]);
	}

	[Fact] public void Insert_rules()
	{
		var o = NewOven();
		Assert.True(o.Insert(1, ItemId.Cookie, 50));
		Assert.False(o.Insert(1, ItemId.Cookie, 50));
		Assert.False(o.Insert(-1, ItemId.Cookie, 50));
		Assert.False(o.Insert(3, ItemId.Cookie, 50));
		Assert.False(o.Insert(0, ItemId.Latte, 50));
		o.Insert(0, ItemId.Cookie, 50); o.Insert(2, ItemId.Cookie, 50);
		Assert.False(o.Insert(0, ItemId.Cookie, 50));
	}

	[Fact] public void Pull_empty_is_harmless()
	{
		var o = NewOven(); int fired = 0; o.Pulled += (_, _) => fired++;
		Assert.Null(o.Pull(0, out var s)); Assert.Null(s);
		Assert.Null(o.Pull(9, out _));
		Assert.Equal(0, fired);
	}

	[Fact] public void Pulled_event_carries_order_id()
	{
		var o = NewOven(); BakeSlot got = null; StepResult res = default;
		o.Pulled += (s, r) => { got = s; res = r; };
		o.Insert(1, ItemId.Cookie, 70, orderId: 42); o.Tick(40 * 0.7);
		o.Pull(1, out var pulled);
		Assert.Same(pulled, got); Assert.Equal(42, got.OrderId); Assert.Equal(70, got.Quality); Assert.Equal(100, res.Score, 6);
		Assert.Null(o.Slots[1]);
	}

	[Fact] public void Paused_stops_time_and_speed_multiplies()
	{
		var o = NewOven(); o.Insert(0, ItemId.Croissant, 50);
		o.Paused = true; o.Tick(30); Assert.Equal(0, o.Slots[0].Elapsed);
		o.Paused = false; o.SpeedMultiplier = Oven.PrepOvenSpeed; o.Tick(5);
		Assert.Equal(20, o.Slots[0].Elapsed, 6);
		o.Tick(0); o.Tick(-3); Assert.Equal(20, o.Slots[0].Elapsed, 6);
	}

	[Fact] public void AnyAlmostDone_flips_at_060()
	{
		var o = NewOven(); Assert.False(o.AnyAlmostDone);
		o.Insert(0, ItemId.Croissant, 50);
		o.Tick(0.59 * 60); Assert.False(o.AnyAlmostDone);
		o.Tick(0.01 * 60 + 1e-9); Assert.True(o.AnyAlmostDone);
		o.Pull(0, out _); Assert.False(o.AnyAlmostDone);
	}

	[Fact] public void Large_dt_ends_burnt_not_beyond()
	{
		var o = NewOven(); o.Insert(0, ItemId.Cookie, 50);
		o.Tick(100000);
		Assert.Equal(BakeStage.Burnt, o.Slots[0].Stage);
		Assert.Equal(1.0, o.Slots[0].Fraction);
		Assert.Equal(10, o.Pull(0, out _).Value.Score);
	}

	[Fact] public void Waiting_list_flow()
	{
		var o = NewOven();
		o.Enqueue(ItemId.Muffin, 80, 7); o.Enqueue(ItemId.Cake, 60, 8);
		Assert.Equal(2, o.Waiting.Count);
		Assert.True(o.InsertFromWaiting(1, 2));
		Assert.Equal(ItemId.Cake, o.Slots[2].Pastry); Assert.Equal(8, o.Slots[2].OrderId); Assert.Equal(60, o.Slots[2].Quality);
		Assert.Single(o.Waiting);
		Assert.False(o.InsertFromWaiting(0, 2));   // occupied: stays waiting
		Assert.Single(o.Waiting);
		Assert.False(o.InsertFromWaiting(5, 0));
		Assert.Throws<ArgumentException>(() => o.Enqueue(ItemId.Latte, 1));
	}

	[Fact] public void Oven_light_widens_golden_band_and_Clear_empties()
	{
		var plain = NewOven();
		var lit = new Oven(new Difficulty(1, new[] { StationUpgrade.OvenLight }, false));
		Assert.Equal(plain.GoldenBand.Center, lit.GoldenBand.Center, 6);
		Assert.Equal(plain.GoldenBand.Width * 1.25, lit.GoldenBand.Width, 6);
		Assert.True(lit.ScoreAt(0.84) == 100 && plain.ScoreAt(0.84) < 100);
		lit.Insert(0, ItemId.Cookie, 1); lit.Enqueue(ItemId.Cookie, 1); lit.Clear();
		Assert.Null(lit.Slots[0]); Assert.Empty(lit.Waiting);
	}

	[Fact] public void Extreme_band_stays_inside_stages()
	{
		var o = new Oven(new Difficulty(1, new[] { StationUpgrade.OvenLight }, true));
		Assert.True(o.GoldenBand.Max <= Oven.BurntFrom && o.GoldenBand.Min >= Oven.UnderFrom);
		Assert.Equal(10, o.ScoreAt(0.95));
	}

	[Fact] public void Tick_handles_infinity_nan_and_huge_dt()
	{
		var o = NewOven(); o.Insert(0, ItemId.Croissant, 80);
		o.Tick(double.NaN); Assert.Equal(0, o.Slots[0].Elapsed);
		o.Tick(double.NegativeInfinity); Assert.Equal(0, o.Slots[0].Elapsed);
		o.Tick(double.PositiveInfinity);
		Assert.Equal(60, o.Slots[0].Elapsed); Assert.Equal(BakeStage.Burnt, o.Slots[0].Stage);
		var p = NewOven(); p.Insert(0, ItemId.Cake, 80);
		p.Tick(1e300); Assert.Equal(120, p.Slots[0].Elapsed);
		var q = NewOven(); q.Insert(0, ItemId.Cake, 80);
		q.SpeedMultiplier = double.PositiveInfinity; q.Tick(1); Assert.Equal(120, q.Slots[0].Elapsed);
		q.Clear(); q.Insert(0, ItemId.Cake, 80);
		q.SpeedMultiplier = double.NaN; q.Tick(1); Assert.Equal(0, q.Slots[0].Elapsed);
	}

	[Fact] public void Stage_follows_oven_light_band()
	{
		var lit = new Oven(new Difficulty(1, new[] { StationUpgrade.OvenLight }, false));
		double min = lit.GoldenBand.Min;
		Assert.True(min < Oven.GoldenFrom);
		lit.Insert(0, ItemId.Croissant, 80);
		lit.Tick((min - 0.001) * 60); Assert.Equal(BakeStage.Under, lit.Slots[0].Stage);
		lit.Tick(0.002 * 60); Assert.Equal(BakeStage.Golden, lit.Slots[0].Stage);
		Assert.Equal(100, lit.ScoreAt(lit.Slots[0].Fraction));
	}

	[Fact] public void Stage_follows_relaxed_light_band_and_Golden_never_scores_below_100_start()
	{
		var o = new Oven(new Difficulty(1, new[] { StationUpgrade.OvenLight }, true));
		foreach (double f in new[] { 0.0, 0.2, 0.34, 0.35, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 0.92, 0.93, 1.0 })
		{
			var x = new Oven(new Difficulty(1, new[] { StationUpgrade.OvenLight }, true));
			x.Insert(0, ItemId.Croissant, 80); x.Tick(f * 60);
			if (x.ScoreAt(f) == 100) Assert.Equal(BakeStage.Golden, x.Slots[0].Stage);
			if (x.Slots[0].Stage is BakeStage.Raw or BakeStage.Under) Assert.True(f < o.GoldenBand.Min);
		}
		Assert.True(o.GoldenBand.Min >= Oven.UnderFrom);   // clamp keeps the band inside the stages
	}
}
