using System;
using Xunit;

public class CoffeeEspressoModelsTests
{
	private static readonly Difficulty D = Difficulty.Default;

	// ---- Grind
	[Fact] public void Grind_release_in_band_is_100()
	{
		var g = new GrindModel(D); g.Hold();
		while (g.Grams < 18) g.Tick(0.01);
		Assert.InRange(g.Grams, 17.5, 18.5);
		Assert.Equal(100, g.Finish().Score);
	}
	[Fact] public void Grind_slows_above_threshold()
	{
		var g = new GrindModel(D); g.Hold();
		g.Tick(1);
		Assert.Equal(GrindModel.GrindRateGramsPerSecond, g.Grams, 9);
		while (g.Grams < GrindModel.GrindSlowFromGrams) g.Tick(0.001);
		var before = g.Grams; g.Tick(1);
		Assert.Equal(GrindModel.GrindRateGramsPerSecond * GrindModel.GrindSlowFactor, g.Grams - before, 6);
	}
	[Fact] public void Grind_caps_at_22g_and_far_miss_scores_partial()
	{
		var g = new GrindModel(D); g.Hold();
		for (int i = 0; i < 2000; i++) g.Tick(0.05);
		Assert.Equal(22, g.Grams);
		Assert.Equal(12.5, g.Finish().Score, 9);   // 3.5 g over the band, 4 g falloff
		Assert.False(g.Holding);
	}
	[Fact] public void Grind_band_follows_difficulty()
	{
		var relaxed = new GrindModel(new Difficulty(1, Array.Empty<StationUpgrade>(), true));
		Assert.Equal(2.0, relaxed.Band.Width, 9);
	}

	// ---- Tamp
	private static StepResult PlayTamp(TampModel t, Func<TampModel, (double, double)> steer, double holdSeconds)
	{
		t.Hold();
		for (double s = 0; s < holdSeconds; s += 0.01) { var (x, y) = steer(t); t.Steer(x, y); t.Tick(0.01); }
		return t.Finish();
	}
	private static (double, double) Centre(TampModel t) => (-t.Bubble.X, -t.Bubble.Y);   // strong pull back to centre

	[Fact] public void Tamp_centred_and_green_is_tamped_100()
	{
		var t = new TampModel(D, new Random(1));
		var r = PlayTamp(t, Centre, 1.7);   // 1.7 s x 0.45 = 0.765 pressure
		Assert.InRange(t.Pressure, 0.62, 0.80);
		Assert.Equal(100, r.Score);
		Assert.Equal(TampQuality.Tamped, t.Quality);
	}
	[Fact] public void Tamp_tilted_is_uneven()
	{
		var t = new TampModel(D, new Random(1));
		var r = PlayTamp(t, _ => (1, 1), 1.7);   // pinned in the corner: 6.36 px from centre, 2.86 beyond the 3.5 ring
		Assert.Equal(TampQuality.Uneven, t.Quality);
		Assert.InRange(r.Score, 40, 69.99);
	}
	[Fact] public void Tamp_both_bad_is_channel()
	{
		var t = new TampModel(D, new Random(1));
		var r = PlayTamp(t, _ => (1, 1), 0.2);   // barely pressed and tilted
		Assert.Equal(TampQuality.Channel, t.Quality);
		Assert.True(r.Score < 40);
	}
	[Fact] public void Tamp_quality_boundaries()
	{
		Assert.Equal(TampQuality.Tamped, TampModel.QualityOf(70));
		Assert.Equal(TampQuality.Uneven, TampModel.QualityOf(69.99));
		Assert.Equal(TampQuality.Uneven, TampModel.QualityOf(40));
		Assert.Equal(TampQuality.Channel, TampModel.QualityOf(39.99));
	}
	[Fact] public void Tamp_null_rng_throws() => Assert.Throws<ArgumentNullException>(() => new TampModel(D, null!));
	[Fact] public void Tamp_same_seed_same_wobble_different_seed_differs()
	{
		Pt Run(int seed) { var t = new TampModel(D, new Random(seed)); t.Hold(); for (int i = 0; i < 100; i++) t.Tick(0.02); return t.Bubble; }
		Assert.Equal(Run(5), Run(5));
		Assert.NotEqual(Run(5), Run(6));
	}
	[Fact] public void Tamp_bubble_stays_on_the_level_and_ring_scales_with_difficulty()
	{
		var t = new TampModel(D, new Random(2));
		for (int i = 0; i < 500; i++) { t.Steer(1, -1); t.Tick(0.05); }
		Assert.Equal(t.LevelHalfSize, t.Bubble.X); Assert.Equal(-t.LevelHalfSize, t.Bubble.Y);
		var wide = new TampModel(new Difficulty(1, new[] { StationUpgrade.LevellingTamper }, false), new Random(2));
		Assert.Equal(TampModel.TampRingRadiusPx * 1.25, wide.RingRadius, 9);
	}

	// ---- Shot
	private static ShotModel Shot(double dose = 18, TampQuality q = TampQuality.Tamped) => new(D, dose, q);
	private static void Run(ShotModel s, double seconds) { for (double t = 0; t < seconds - 1e-9; t += 0.01) s.Tick(0.01); }

	[Fact] public void Shot_stage_changes_at_8s_and_tiger_end()
	{
		var s = Shot(); s.Start();
		Run(s, 7.9); Assert.Equal(StreamStage.Dark, s.Stage);
		Run(s, 0.2); Assert.Equal(StreamStage.Tiger, s.Stage);
		Run(s, 21.8); Assert.Equal(StreamStage.Tiger, s.Stage);   // ~29.9
		Run(s, 0.3); Assert.Equal(StreamStage.Blonde, s.Stage);
		var u = Shot(18, TampQuality.Uneven); u.Start();
		Run(u, 26.9); Assert.Equal(StreamStage.Tiger, u.Stage);
		Run(u, 0.2); Assert.Equal(StreamStage.Blonde, u.Stage);   // tiger end 27
	}
	[Fact] public void Shot_window_shifts_with_dose_and_tamp()
	{
		var n = Shot();
		Assert.Equal(25, n.Window.Min, 9); Assert.Equal(30, n.Window.Max, 9); Assert.Equal(30, n.TigerEnd, 9);
		var under = Shot(16);   // -2 g x 1.5
		Assert.Equal(22, under.Window.Min, 9); Assert.Equal(27, under.TigerEnd, 9);
		var over = Shot(20);
		Assert.Equal(28, over.Window.Min, 9);
		var uneven = Shot(18, TampQuality.Uneven);
		Assert.Equal(22, uneven.Window.Min, 9); Assert.Equal(27, uneven.TigerEnd, 9);
		var chan = Shot(16, TampQuality.Channel);   // -3 -6
		Assert.Equal(16, chan.Window.Min, 9); Assert.Equal(21, chan.TigerEnd, 9);
	}
	[Fact] public void Shot_window_scales_about_its_centre_but_tiger_end_does_not()
	{
		var s = new ShotModel(new Difficulty(1, Array.Empty<StationUpgrade>(), true), 18, TampQuality.Tamped);
		Assert.Equal(27.5, s.Window.Center, 9); Assert.Equal(10, s.Window.Width, 9);
		Assert.Equal(30, s.TigerEnd, 9);
	}
	[Fact] public void Shot_channel_flickers_from_12s()
	{
		var s = Shot(18, TampQuality.Channel); s.Start();
		Run(s, 11.9); Assert.False(s.Flickering);
		bool sawBlonde = false;
		Run(s, 0.2); Assert.True(s.Flickering);
		for (int i = 0; i < 100; i++) { s.Tick(0.01); if (s.Stage == StreamStage.Blonde && s.Elapsed < s.TigerEnd) sawBlonde = true; }
		Assert.True(sawBlonde);
		Assert.False(Shot().Flickering);
	}
	[Fact] public void Shot_flicker_is_one_frame_in_four_and_stream_frame_cycles()
	{
		var s = Shot(18, TampQuality.Channel); s.Start();
		Run(s, 12.01);
		int blonde = 0, total = 0, last = -1;
		var seen = new System.Collections.Generic.HashSet<int>();
		for (int i = 0; i < 800; i++)   // 8 s = 64 frames at 8 fps, still inside the tiger window
		{
			s.Tick(0.01);
			seen.Add(s.StreamFrame);
			Assert.InRange(s.StreamFrame, 0, ShotModel.StreamFrameCount - 1);
			if (s.StreamFrame != last) { last = s.StreamFrame; total++; if (s.Stage == StreamStage.Blonde) blonde++; }
		}
		Assert.Equal(ShotModel.StreamFrameCount, seen.Count);
		Assert.InRange((double)blonde / total, 0.23, 0.27);
		var clean = Shot(); clean.Start(); Run(clean, 13);
		for (int i = 0; i < 100; i++) { clean.Tick(0.01); Assert.Equal(StreamStage.Tiger, clean.Stage); }
	}
	[Fact] public void Shot_stopping_in_window_is_100_before_tiger_is_0()
	{
		var s = Shot(); s.Start(); Run(s, 27); Assert.Equal(100, s.Stop().Score);
		Assert.False(s.Running);
		var early = Shot(); early.Start(); Run(early, 5); Assert.Equal(0, early.Stop().Score);
		var late = Shot(); late.Start(); Run(late, 33); Assert.Equal(50, late.Stop().Score, 6);
	}
	[Fact] public void Shot_cup_fill_is_monotonic_0_to_4()
	{
		var s = Shot(); s.Start();
		int prev = 0; Assert.Equal(0, s.CupFill);
		for (int i = 0; i < 4500; i++) { s.Tick(0.01); Assert.True(s.CupFill >= prev); prev = s.CupFill; }
		Assert.Equal(4, s.CupFill);
	}
	[Fact] public void Shot_tick_before_start_does_nothing()
	{
		var s = Shot(); s.Tick(5); Assert.Equal(0, s.Elapsed);
	}
}
