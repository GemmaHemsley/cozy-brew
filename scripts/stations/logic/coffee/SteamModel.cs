using System;
using System.Collections.Generic;

/// <summary>
/// Hold to steam milk while steering the wand depth. Shallow = stretch (adds foam), too shallow = bubbly,
/// deep = roll (silky, no new foam). Score = half temperature, half foam.
/// </summary>
public sealed class SteamModel
{
	public const double SteamStartTempC = 5;
	public const double SteamTempRate = 3.2;
	public const double SteamBandMin = 55, SteamBandMax = 65;
	public const double SteamScaldC = 75;
	public const double SteamMaxTempC = 100;
	public const double SteamTempFalloff = 15;
	public const double StretchDepth = 0.2, BubblyDepth = 0.05;
	public const double StretchFoamCmPerSecond = 0.12;
	public const double BubblyFoamFactor = 0.5;
	public const double FoamFalloffCm = 0.5;
	public const double FoamToleranceCm = 0.1;        // half-width of the green foam band around the target
	public const double ExtraFoamCm = 0.5;
	public const double SteamTempWeight = 0.5, SteamFoamWeight = 0.5;
	public const double SteamStartDepth = 0.5;
	public const double LatteFoamCm = 1.0, MatchaFoamCm = 1.0, CocoaFoamCm = 0.5, FlatWhiteFoamCm = 0.5, CappuccinoFoamCm = 2.0;

	public static readonly IReadOnlyDictionary<ItemId, double> FoamTargetCm = new Dictionary<ItemId, double>
	{
		[ItemId.Latte] = LatteFoamCm, [ItemId.Matcha] = MatchaFoamCm, [ItemId.Cocoa] = CocoaFoamCm,
	};

	private readonly Band _foamBand;
	private bool _holding, _bubbly;

	public SteamModel(Difficulty d, ItemId drink, bool extraFoam)
	{
		if (!FoamTargetCm.TryGetValue(drink, out var target))
			throw new ArgumentException($"{drink} has no steam step.", nameof(drink));
		TargetFoamCm = target + (extraFoam ? ExtraFoamCm : 0);
		TempBand = d.Apply(StepId.Steam, new Band(SteamBandMin, SteamBandMax));
		_foamBand = d.Apply(StepId.Steam, new Band(TargetFoamCm - FoamToleranceCm, TargetFoamCm + FoamToleranceCm));
		Depth = SteamStartDepth;
		TempC = SteamStartTempC;
	}

	public double Depth { get; private set; }
	public double TempC { get; private set; }
	public double FoamCm { get; private set; }
	public double TargetFoamCm { get; }
	public bool Holding => _holding;
	public Band TempBand { get; }

	/// <summary>Scald above 75 C; Bubbly once any foam was made too close to the surface; Stretch while
	/// holding in the foam zone; Cold below the green temperature band; otherwise Silky.</summary>
	public SteamState State
	{
		get
		{
			if (TempC > SteamScaldC) return SteamState.Scald;
			if (_bubbly) return SteamState.Bubbly;
			if (_holding && Depth < StretchDepth) return SteamState.Stretch;
			if (TempC < TempBand.Min) return SteamState.Cold;
			return SteamState.Silky;
		}
	}

	public void Hold() => _holding = true;
	public void Release() => _holding = false;
	public void SetDepth(double depth01) => Depth = Math.Clamp(depth01, 0, 1);

	public void Tick(double dt)
	{
		if (!(dt > 0) || !_holding) return;
		TempC = Math.Min(SteamMaxTempC, TempC + SteamTempRate * dt);
		if (Depth < StretchDepth)
		{
			FoamCm += StretchFoamCmPerSecond * dt;
			if (Depth < BubblyDepth) _bubbly = true;
		}
	}

	/// <summary>Releases and scores: 50% temperature, 50% foam (foam score halved when Bubbly).</summary>
	public StepResult Finish()
	{
		_holding = false;
		var temp = Meter.ScoreOf(TempC, TempBand, SteamTempFalloff);
		var foam = Meter.ScoreOf(FoamCm, _foamBand, FoamFalloffCm) * (_bubbly ? BubblyFoamFactor : 1);
		return StepResult.Of(StepId.Steam, SteamTempWeight * temp + SteamFoamWeight * foam);
	}
}
