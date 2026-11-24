using System;
using Xunit;

public class BlinkTimerTests
{
	[Fact]
	public void NoBlinkBeforeThreeSeconds()
	{
		var blink = new BlinkTimer(new Random(1));
		for (int i = 0; i < 29; i++)
		{
			blink.Update(0.1);
			Assert.False(blink.Blinking);
		}
	}

	[Fact]
	public void BlinksByFiveSeconds()
	{
		var blink = new BlinkTimer(new Random(1));
		bool saw = false;
		for (int i = 0; i < 50; i++)
		{
			blink.Update(0.1);
			saw |= blink.Blinking;
		}
		Assert.True(saw);
	}

	[Fact]
	public void UpdateReturnsTrueOnlyOnChange()
	{
		var blink = new BlinkTimer(new Random(2));
		Assert.True(blink.Update(100));                         // huge delta toggles once
		Assert.True(blink.Blinking);
		Assert.False(blink.Update(BlinkTimer.BlinkSeconds / 2)); // still blinking
		Assert.True(blink.Blinking);
	}

	[Fact]
	public void BlinkLastsAboutBlinkSecondsThenWaitsMinInterval()
	{
		var blink = new BlinkTimer(new Random(2));
		blink.Update(100);
		blink.Update(BlinkTimer.BlinkSeconds / 2);
		Assert.True(blink.Update(BlinkTimer.BlinkSeconds));      // blink ends
		Assert.False(blink.Blinking);
		Assert.False(blink.Update(BlinkTimer.MinInterval - 0.1)); // next blink waits at least 3 s
		Assert.False(blink.Blinking);
	}
}
