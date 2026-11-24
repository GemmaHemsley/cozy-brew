using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

public class StationCoreTests
{
	// ---- Band
	[Fact] public void Band_contains_edges_inclusive()
	{
		var b = new Band(2, 4);
		Assert.True(b.Contains(2)); Assert.True(b.Contains(4)); Assert.True(b.Contains(3));
		Assert.False(b.Contains(1.999)); Assert.False(b.Contains(4.001));
	}
	[Fact] public void Band_swaps_reversed() { var b = new Band(4, 2); Assert.Equal(2, b.Min); Assert.Equal(4, b.Max); }
	[Fact] public void Band_scale_keeps_centre()
	{
		var s = new Band(10, 20).Scale(0.6);
		Assert.Equal(15, s.Center, 9); Assert.Equal(6, s.Width, 9);
	}
	[Theory] [InlineData(0)] [InlineData(-2)] [InlineData(double.NaN)]
	public void Band_scale_never_inverts(double f)
	{
		var s = new Band(10, 20).Scale(f);
		Assert.Equal(15, s.Min); Assert.Equal(15, s.Max); Assert.Equal(0, s.Width);
	}

	// ---- Meter
	[Fact] public void Meter_hold_rises_at_rate()
	{
		var m = new Meter(0, 22, 2.4); m.Hold(); m.Tick(1);
		Assert.Equal(2.4, m.Value, 9);
	}
	[Fact] public void Meter_slow_zone_slows()
	{
		var m = new Meter(0, 22, 2.4, 16, 0.4); m.Reset(16); m.Hold(); m.Tick(1);
		Assert.Equal(16 + 2.4 * 0.4, m.Value, 9);
	}
	[Fact] public void Meter_below_slow_zone_full_rate()
	{
		var m = new Meter(0, 22, 2.4, 16, 0.4); m.Reset(10); m.Hold(); m.Tick(1);
		Assert.Equal(12.4, m.Value, 9);
	}
	[Fact] public void Meter_clamps_to_max_and_min()
	{
		var m = new Meter(0, 22, 2.4); m.Hold(); m.Tick(100);
		Assert.Equal(22, m.Value); m.Add(-100); Assert.Equal(0, m.Value); m.Add(100); Assert.Equal(22, m.Value);
	}
	[Fact] public void Meter_release_stops_rising()
	{
		var m = new Meter(0, 22, 2.4); m.Hold(); m.Tick(1); var v = m.Stop(); m.Tick(5);
		Assert.Equal(v, m.Value); Assert.False(m.Holding);
	}
	[Fact] public void Meter_not_holding_does_not_rise() { var m = new Meter(0, 1, 1); m.Tick(1); Assert.Equal(0, m.Value); }
	[Fact] public void Meter_tick_dt_zero_is_noop()
	{
		var m = new Meter(0, 22, 2.4); m.Hold(); m.Tick(0); m.Tick(-1); Assert.Equal(0, m.Value);
	}
	[Fact] public void Meter_reset_and_isover()
	{
		var m = new Meter(0, 1, 1); m.Reset(0.7); Assert.Equal(0.7, m.Value); Assert.True(m.IsOver(0.7)); Assert.False(m.IsOver(0.71));
		m.Reset(); Assert.Equal(0, m.Value);
	}
	[Fact] public void Meter_score_in_band_falloff_and_beyond()
	{
		var band = new Band(17.5, 18.5);
		Assert.Equal(100, Meter.ScoreOf(18, band, 4));
		Assert.Equal(100, Meter.ScoreOf(18.5, band, 4));
		Assert.Equal(50, Meter.ScoreOf(20.5, band, 4), 9);
		Assert.Equal(50, Meter.ScoreOf(15.5, band, 4), 9);
		Assert.Equal(0, Meter.ScoreOf(22.5, band, 4), 9);
		Assert.Equal(0, Meter.ScoreOf(30, band, 4));
		Assert.Equal(0, Meter.ScoreOf(18.6, band, 0));
		var m = new Meter(0, 22, 1); m.Reset(18); Assert.Equal(100, m.Score(band, 4));
	}

	// ---- TracePath
	private static List<Pt> Line(int n) { var l = new List<Pt>(); for (int i = 0; i < n; i++) l.Add(new Pt(i / (double)(n - 1), 0)); return l; }

	[Fact] public void Trace_perfect()
	{
		var g = Line(11); var t = new TracePath(g, 0.05, 0.1);
		foreach (var p in g) t.AddSample(p);
		Assert.Equal(1, t.Coverage); Assert.Equal(0, t.Spill); Assert.Equal(0, t.MeanDistance, 9); Assert.Equal(100, t.Score, 9);
	}
	[Fact] public void Trace_empty_is_zero()
	{
		var t = new TracePath(Line(5), 0.05, 0.1);
		Assert.Equal(0, t.Coverage); Assert.Equal(0, t.Spill); Assert.Equal(0, t.MeanDistance); Assert.Equal(0, t.Score);
	}
	[Fact] public void Trace_half_path()
	{
		var g = Line(11); var t = new TracePath(g, 0.05, 0.1);
		for (int i = 0; i < 5; i++) t.AddSample(g[i]);
		Assert.Equal(5 / 11.0, t.Coverage, 9); Assert.Equal(0, t.Spill);
	}
	[Fact] public void Trace_far_samples_spill()
	{
		var g = Line(11); var t = new TracePath(g, 0.05, 0.1);
		foreach (var p in g) t.AddSample(p);
		foreach (var p in g) t.AddSample(new Pt(p.X, 5));
		Assert.Equal(0.5, t.Spill, 9); Assert.Equal(1, t.Coverage); Assert.Equal(50, t.Score, 9); Assert.True(t.MeanDistance > 2);
	}
	[Fact] public void Trace_order_independent_and_clear()
	{
		var g = Line(11); var a = new TracePath(g, 0.05, 0.1); var b = new TracePath(g, 0.05, 0.1);
		var pts = new List<Pt>(g) { new Pt(0.5, 3), new Pt(0.2, 0.01) };
		foreach (var p in pts) a.AddSample(p);
		for (int i = pts.Count - 1; i >= 0; i--) b.AddSample(pts[i]);
		Assert.Equal(a.Score, b.Score, 12); Assert.Equal(a.MeanDistance, b.MeanDistance, 12); Assert.Equal(a.Spill, b.Spill, 12);
		a.Clear(); Assert.Equal(0, a.SampleCount); Assert.Equal(0, a.Score);
	}

	// ---- OrderScore
	private static StepResult R(StepId s, double v) => StepResult.Of(s, v);

	[Fact] public void Order_espresso_worked()
	{
		var req = new[] { StepId.Grind, StepId.Tamp, StepId.Pull };
		var res = new[] { R(StepId.Grind, 100), R(StepId.Tamp, 50), R(StepId.Pull, 80) };
		Assert.Equal((15 * 100 + 20 * 50 + 25 * 80) / 60.0, OrderScore.Compute(req, res), 9);
	}
	[Theory]
	[InlineData(StepId.Grind, 15)] [InlineData(StepId.Tamp, 20)] [InlineData(StepId.Pull, 25)] [InlineData(StepId.Steam, 20)] [InlineData(StepId.Pour, 20)]
	public void Order_latte_each_step_weight(StepId zeroed, double weight)
	{
		// Every step scores 100 except one at 0: the total must lose exactly that step's weight out of 100.
		var req = new[] { StepId.Grind, StepId.Tamp, StepId.Pull, StepId.Steam, StepId.Pour };
		var res = req.Reverse().Select(s => R(s, s == zeroed ? 0 : 100)).ToArray();
		Assert.Equal(100 - weight, OrderScore.Compute(req, res), 9);
	}
	[Fact] public void Order_latte_distinct_scores_any_order()
	{
		var req = new[] { StepId.Grind, StepId.Tamp, StepId.Pull, StepId.Steam, StepId.Pour };
		var res = new[] { R(StepId.Pour, 10), R(StepId.Steam, 30), R(StepId.Pull, 50), R(StepId.Tamp, 70), R(StepId.Grind, 90) };
		Assert.Equal((15 * 90 + 20 * 70 + 25 * 50 + 20 * 30 + 20 * 10) / 100.0, OrderScore.Compute(req, res), 9);
	}
	[Fact] public void Order_throws_on_bad_input()
	{
		var req = new[] { StepId.Grind, StepId.Tamp };
		Assert.Throws<ArgumentException>(() => OrderScore.Compute(Array.Empty<StepId>(), Array.Empty<StepResult>()));
		Assert.Throws<ArgumentException>(() => OrderScore.Compute(req, new[] { R(StepId.Grind, 1) }));
		Assert.Throws<ArgumentException>(() => OrderScore.Compute(req, new[] { R(StepId.Grind, 1), R(StepId.Tamp, 1), R(StepId.Pull, 1) }));
		Assert.Throws<ArgumentException>(() => OrderScore.Compute(req, new[] { R(StepId.Grind, 1), R(StepId.Grind, 1), R(StepId.Tamp, 1) }));
	}
	[Fact] public void StepResult_of_clamps()
	{
		Assert.Equal(100, R(StepId.Mix, 250).Score); Assert.Equal(0, R(StepId.Mix, -5).Score); Assert.Equal(0, R(StepId.Mix, double.NaN).Score);
	}
	[Theory]
	[InlineData(StepId.Grind, 15)] [InlineData(StepId.Tamp, 20)] [InlineData(StepId.Pull, 25)] [InlineData(StepId.Whisk, 20)]
	[InlineData(StepId.Steam, 20)] [InlineData(StepId.Pour, 20)] [InlineData(StepId.Mix, 30)] [InlineData(StepId.Bake, 40)] [InlineData(StepId.Top, 30)]
	public void Weights_match_rules(StepId step, double weight) => Assert.Equal(weight, OrderScore.Weights[step]);
	[Fact] public void Weights_cover_all_nine_and_are_read_only()
	{
		Assert.Equal(9, OrderScore.Weights.Count);
		Assert.False(OrderScore.Weights is Dictionary<StepId, double>);
		Assert.False(OrderScore.Weights is IDictionary<StepId, double> d && !d.IsReadOnly);
	}
	[Fact] public void Trace_empty_ghost_with_samples_is_all_spill()
	{
		var t = new TracePath(Array.Empty<Pt>(), 0.05, 0.1); t.AddSample(new Pt(0, 0));
		Assert.Equal(1, t.Spill); Assert.Equal(0, t.Coverage); Assert.Equal(0, t.MeanDistance);
	}
	[Fact] public void Meter_large_dt_uses_rate_at_start_of_tick()
	{
		var n = new Meter(0, 100, 2.0, 16, 0.5); n.Reset(10); n.Hold(); n.Tick(10);
		Assert.Equal(30, n.Value, 9); // whole tick at the fast rate even though it crosses 16
	}

	// ---- StarRating
	[Theory]
	[InlineData(39, Stars.None)] [InlineData(40, Stars.One)] [InlineData(69, Stars.One)] [InlineData(70, Stars.Two)]
	[InlineData(89, Stars.Two)] [InlineData(90, Stars.Three)] [InlineData(100, Stars.Three)] [InlineData(0, Stars.None)]
	public void Stars_thresholds(double score, Stars expected) => Assert.Equal(expected, StarRating.FromScore(score));

	// ---- Difficulty
	private static readonly Band B = new(10, 20);
	[Fact] public void Difficulty_week0_is_one()
	{
		Assert.Equal(1.0, Difficulty.Default.ScaleFor(StepId.Pull));
		Assert.Equal(1.0, new Difficulty(7, Array.Empty<StationUpgrade>(), false).ScaleFor(StepId.Pull));
	}
	[Fact] public void Difficulty_week_boundaries()
	{
		Assert.Equal(0, Difficulty.WeekOf(7)); Assert.Equal(1, Difficulty.WeekOf(8)); Assert.Equal(2, Difficulty.WeekOf(15)); Assert.Equal(0, Difficulty.WeekOf(0));
		Assert.Equal(0.95, new Difficulty(8, Array.Empty<StationUpgrade>(), false).ScaleFor(StepId.Pull), 9);
		Assert.Equal(0.90, new Difficulty(15, Array.Empty<StationUpgrade>(), false).ScaleFor(StepId.Pull), 9);
		Assert.Equal(9.5, new Difficulty(8, Array.Empty<StationUpgrade>(), false).Apply(StepId.Pull, B).Width, 9);
	}
	[Fact] public void Difficulty_floor_at_06()
	{
		Assert.Equal(0.6, new Difficulty(1 + 8 * 7, Array.Empty<StationUpgrade>(), false).ScaleFor(StepId.Pull), 9);
		Assert.Equal(0.6, new Difficulty(1000, Array.Empty<StationUpgrade>(), false).ScaleFor(StepId.Pull), 9);
	}
	[Fact] public void Difficulty_upgrade_on_its_step_only()
	{
		var d = new Difficulty(1, new[] { StationUpgrade.GrinderScale }, false);
		Assert.Equal(1.25, d.ScaleFor(StepId.Grind)); Assert.Equal(1.0, d.ScaleFor(StepId.Tamp)); Assert.Equal(1.0, d.ScaleFor(StepId.Bake));
		var all = new Difficulty(1, new[] { StationUpgrade.LevellingTamper, StationUpgrade.ThermometerClip, StationUpgrade.OvenLight }, false);
		Assert.Equal(1.0, all.ScaleFor(StepId.Grind)); Assert.Equal(1.25, all.ScaleFor(StepId.Tamp));
		Assert.Equal(1.25, all.ScaleFor(StepId.Steam)); Assert.Equal(1.25, all.ScaleFor(StepId.Bake)); Assert.Equal(1.0, all.ScaleFor(StepId.Pull));
	}
	[Fact] public void Difficulty_relaxed_doubles_after_other_factors()
	{
		var d = new Difficulty(8, new[] { StationUpgrade.GrinderScale }, true);
		Assert.True(d.Relaxed);
		Assert.Equal(0.95 * 1.25 * 2, d.ScaleFor(StepId.Grind), 9);
		Assert.Equal(0.95 * 2, d.ScaleFor(StepId.Pull), 9);
		Assert.Equal(2.0, new Difficulty(1, Array.Empty<StationUpgrade>(), true).Apply(StepId.Pull, B).Width / B.Width, 9);
	}
	[Fact] public void Difficulty_scale_radius()
	{
		var d = new Difficulty(1, new[] { StationUpgrade.LevellingTamper }, false);
		Assert.Equal(3.5 * 1.25, d.ScaleRadius(StepId.Tamp, 3.5), 9);
		Assert.Equal(0.12, d.ScaleRadius(StepId.Pour, 0.12), 9);
	}
}
