using System;
using Xunit;

public class StationCoreStirTests
{
	private static readonly Pt C = new(0, 0);

	// Walks n full circles at angular step `step`, radius r(i); returns the tracker.
	private static StirTracker Circles(double circles, double step, Func<int, double> r, double dir = 1, double perCircle = 0.1)
	{
		var t = new StirTracker(perCircle);
		int n = (int)Math.Ceiling(circles * 2 * Math.PI / step) + 1;
		for (int i = 0; i <= n; i++)
		{
			double a = dir * i * step;
			t.Sample(new Pt(r(i) * Math.Cos(a), r(i) * Math.Sin(a)), C);
		}
		return t;
	}

	[Fact] public void Perfect_circles_count_and_value()
	{
		var t = Circles(3, 0.2, _ => 10);
		Assert.Equal(3, t.FullCircles); Assert.Equal(1.0, t.Roundness, 6); Assert.Equal(0.3, t.Value, 6);
	}
	[Fact] public void Either_direction_counts()
	{
		var t = Circles(2, 0.2, _ => 10, dir: -1);
		Assert.Equal(2, t.FullCircles);
	}
	[Fact] public void Wobbly_radius_lowers_roundness()
	{
		var round = Circles(1, 0.1, _ => 10);
		var wobble = Circles(1, 0.1, i => i % 2 == 0 ? 5 : 15);
		Assert.True(wobble.Roundness < 0.3); Assert.True(wobble.Value < round.Value);
	}
	[Fact] public void Back_and_forth_does_not_count()
	{
		var t = new StirTracker(0.1);
		for (int k = 0; k < 20; k++)
			for (int i = 0; i < 10; i++)
			{ double a = (k % 2 == 0 ? i : 10 - i) * 0.2; t.Sample(new Pt(10 * Math.Cos(a), 10 * Math.Sin(a)), C); }
		Assert.Equal(0, t.FullCircles);
	}
	[Fact] public void Teleport_jump_is_ignored()
	{
		var t = new StirTracker(0.1);
		t.Sample(new Pt(10, 0), C); t.Sample(new Pt(-10, 0), C); // pi jump > maxStep
		Assert.Equal(0, t.FullCircles);
	}
	[Fact] public void Value_clamped_and_reset()
	{
		var t = Circles(20, 0.2, _ => 10, perCircle: 0.2);
		Assert.Equal(1.0, t.Value);
		t.Reset(); Assert.Equal(0, t.Value); Assert.Equal(0, t.FullCircles); Assert.Equal(0, t.Roundness);
	}
	[Fact] public void Centre_samples_ignored()
	{
		var t = new StirTracker(0.1); t.Sample(C, C); t.Sample(C, C);
		Assert.Equal(0, t.FullCircles);
	}
}
