using System;
using System.Linq;
using Xunit;

public class CoffeeMilkModelsTests
{
	private static readonly Difficulty D = Difficulty.Default;

	// ---- Steam
	[Fact] public void Steam_temperature_rises_at_rate_only_while_held()
	{
		var s = new SteamModel(D, ItemId.Latte, false);
		s.Tick(5); Assert.Equal(5, s.TempC, 9);
		s.Hold(); s.Tick(10);
		Assert.Equal(5 + 3.2 * 10, s.TempC, 9);
		Assert.Equal(SteamState.Cold, s.State);   // 37 C: deep, below the green band
	}
	[Fact] public void Steam_state_cold_stretch_silky_scald()
	{
		var s = new SteamModel(D, ItemId.Latte, false);
		Assert.Equal(SteamState.Cold, s.State);
		s.Hold(); s.SetDepth(0.1); s.Tick(0.1);
		Assert.Equal(SteamState.Stretch, s.State);
		s.SetDepth(0.5);
		while (s.TempC < 60) s.Tick(0.1);
		Assert.Equal(SteamState.Silky, s.State);
		while (s.TempC <= 75) s.Tick(0.1);
		Assert.Equal(SteamState.Scald, s.State);
	}
	[Fact] public void Steam_stretch_adds_foam_roll_does_not()
	{
		var s = new SteamModel(D, ItemId.Latte, false); s.Hold();
		s.SetDepth(0.1); s.Tick(5);
		Assert.Equal(0.6, s.FoamCm, 9);
		s.SetDepth(0.6); s.Tick(5);
		Assert.Equal(0.6, s.FoamCm, 9);
	}
	[Fact] public void Steam_targets_cocoa_half_extra_foam_adds_half()
	{
		Assert.Equal(1.0, new SteamModel(D, ItemId.Latte, false).TargetFoamCm);
		Assert.Equal(0.5, new SteamModel(D, ItemId.Cocoa, false).TargetFoamCm);
		Assert.Equal(1.5, new SteamModel(D, ItemId.Latte, true).TargetFoamCm);
		Assert.Throws<ArgumentException>(() => new SteamModel(D, ItemId.Espresso, false));
	}
	private static SteamModel Perfect(bool bubbly)
	{
		var s = new SteamModel(D, ItemId.Latte, false); s.Hold();
		s.SetDepth(bubbly ? 0.02 : 0.1);
		while (s.FoamCm < 1.0) s.Tick(0.01);   // foam 1.0 at ~8.3 s -> ~31.6 C
		s.SetDepth(0.6);
		while (s.TempC < 60) s.Tick(0.01);
		return s;
	}
	[Fact] public void Steam_perfect_scores_100_and_bubbly_halves_foam_score()
	{
		Assert.Equal(100, Perfect(false).Finish().Score, 6);
		var b = Perfect(true);
		Assert.Equal(1.0, b.BubblyFraction, 6);
		Assert.Equal(75, b.Finish().Score, 6);   // 50 temp + 50 foam x 0.5
	}
	[Fact] public void Steam_state_is_bubbly_only_while_currently_too_shallow()
	{
		var s = new SteamModel(D, ItemId.Latte, false); s.Hold(); s.SetDepth(0.02); s.Tick(0.1);
		Assert.Equal(SteamState.Bubbly, s.State);
		s.SetDepth(0.1);
		Assert.Equal(SteamState.Stretch, s.State);
		s.Release();
		Assert.NotEqual(SteamState.Bubbly, s.State);
		Assert.Equal(SteamState.Cold, new SteamModel(D, ItemId.Latte, false).State);   // zero foam, not Silky
	}
	[Fact] public void Steam_single_frame_dip_costs_almost_nothing()
	{
		var s = new SteamModel(D, ItemId.Latte, false); s.Hold();
		s.SetDepth(0.1);
		while (s.FoamCm < 0.5) s.Tick(0.01);
		s.SetDepth(0.04); s.Tick(0.01);          // one brief dip
		s.SetDepth(0.1);
		while (s.FoamCm < 1.0) s.Tick(0.01);
		s.SetDepth(0.6);
		while (s.TempC < 60) s.Tick(0.01);
		Assert.True(s.BubblyFraction < 0.01);
		Assert.True(s.Finish().Score > 99);
	}
	[Fact] public void Steam_cold_flat_milk_scores_low()
	{
		var s = new SteamModel(D, ItemId.Latte, false);
		Assert.True(s.Finish().Score < 10);
	}

	// ---- Whisk
	private static void Circle(WhiskModel w, int circles, double r)
	{
		var c = new Pt(0, 0);
		for (int i = 0; i <= circles * 100; i++) { double a = i * 2 * Math.PI / 100; w.Sample(new Pt(r * Math.Cos(a), r * Math.Sin(a)), c); }
	}
	[Fact] public void Whisk_circles_fill_the_meter_and_score_in_band()
	{
		var w = new WhiskModel(D);
		Circle(w, 8, 10);   // 8 x 0.08 = 0.64
		Assert.Equal(0.64, w.Value, 2);
		Assert.Equal(100, w.Finish().Score);
		Assert.False(w.Clumped);
	}
	[Fact] public void Whisk_no_stirring_scores_0_and_overwhisk_clumps()
	{
		Assert.Equal(0, new WhiskModel(D).Finish().Score);
		var w = new WhiskModel(D); Circle(w, 12, 10);
		Assert.True(w.Clumped);
		Assert.True(w.Finish().Score < 100);
	}

	// ---- Pour
	private static void Trace(PourModel p, double dt = 0.02) { foreach (var g in p.Ghost) p.Pour(g, dt); }

	[Fact] public void Pour_ghosts_fit_the_unit_circle_for_every_pattern()
	{
		foreach (PourPattern pat in Enum.GetValues<PourPattern>())
		{
			var p = new PourModel(D, pat);
			Assert.NotEmpty(p.Ghost);
			Assert.All(p.Ghost, g => Assert.True(Math.Sqrt(g.X * g.X + g.Y * g.Y) <= 1.0, pat.ToString()));
		}
	}
	[Fact] public void Pour_tracing_the_ghost_scores_high()
	{
		foreach (PourPattern pat in Enum.GetValues<PourPattern>())
		{
			var p = new PourModel(D, pat);
			Trace(p);
			Assert.True(p.Finish().Score >= 90, $"{pat} {p.Finish().Score}");
		}
	}
	[Fact] public void Pour_nothing_is_0_and_spilling_lowers_the_score()
	{
		Assert.Equal(0, new PourModel(D, PourPattern.Heart).Finish().Score);
		var p = new PourModel(D, PourPattern.Heart);
		Trace(p);
		var clean = p.Finish().Score;
		var q = new PourModel(D, PourPattern.Heart);
		Trace(q, 0.005);
		for (int i = 0; i < 30; i++) q.Pour(new Pt(0.95, -0.95 + i * 0.001), 0.005);   // far outside the heart
		Assert.True(q.Finish().Score < clean);
	}
	[Fact] public void Pour_milk_visible_from_half_fill_and_fill_caps()
	{
		var p = new PourModel(D, PourPattern.Blob);
		Assert.False(p.MilkVisible);
		p.Pour(new Pt(0, 0), 2.4); Assert.False(p.MilkVisible);   // 0.48
		p.Pour(new Pt(0, 0), 0.2); Assert.True(p.MilkVisible);
		p.Pour(new Pt(0, 0), 100); Assert.Equal(1, p.Fill);
		p.Pour(new Pt(0, 0), 1); Assert.Equal(1, p.Fill);
	}
	[Fact] public void Pour_radii_scale_with_difficulty()
	{
		static double Score(Difficulty d)
		{
			var p = new PourModel(d, PourPattern.Blob);
			foreach (var g in p.Ghost) p.Pour(new Pt(g.X + 0.15, g.Y), 0.02);   // 0.15 off: past 0.12 hit, inside 0.24
			return p.Finish().Score;
		}
		var relaxed = new Difficulty(1, Array.Empty<StationUpgrade>(), true);
		Assert.True(Score(relaxed) > Score(D));
	}
}
