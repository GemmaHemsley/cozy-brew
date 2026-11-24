using System;

/// <summary>Turns a station order score (0..100) into the 0..1 "accuracy" the existing TipCalculator expects. No tip formula change.</summary>
public static class QualityMap
{
	public static double ToAccuracy(double orderScore) =>
		double.IsNaN(orderScore) ? 0 : Math.Clamp(orderScore / 100.0, 0, 1);
}
