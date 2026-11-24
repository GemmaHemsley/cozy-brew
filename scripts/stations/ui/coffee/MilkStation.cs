using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// The Milk screen: Whisk (matcha only), Steam and Pour (scenes/stations/coffee/MilkStation.tscn).
/// Whisk: click to start, stir the pointer in circles round the cup, click to finish. Steam: hold to steam; the wand follows the pointer height
/// (or the up/down arrows), near the top makes foam, deeper rolls it; let go when the thermometer is in the green. Pour: hold and trace the ghost
/// pattern over the cup; milk only shows after the cup is half full; the pour ends when you let go or the cup is full.
/// The screen reads whichever of Whisk/Steam/Pour the run has, so a drink without milk (Espresso, Iced coffee) shows "nothing to do here".
/// </summary>
public partial class MilkStation : CoffeeStationBase
{
	public const int CupRadiusPx = 30;                 // unit radius 1 of the pour ghost = this many pixels
	public const int WhiskRingRadiusPx = 18;
	public const double KeyDepthPerSecond = 0.6;       // up/down arrows change the wand depth this fast
	public const double PourSpoutOffsetX = -2, PourSpoutOffsetY = -8;   // pour pitcher sprite position relative to the pointer (spout at its left edge)

	private PitcherView _pitcher;
	private SteamPuffs _puffs;
	private MeterView _thermo;
	private PourCupView _cup;
	private TraceView _trace;
	private TextureRect _whiskSprite, _pourPitcher;
	private Rect2I _cupRect, _pourRect;
	private bool _whisking;
	private bool _trailFlushed, _revealed;
	private double _pourScore;
	private static Dictionary<PourPattern, IReadOnlyList<Pt>> _ghosts;
	private readonly List<Vector2> _pendingTrail = new();

	protected override string ScreenKey => "milk";
	protected override StepId[] MySteps { get; } = { StepId.Whisk, StepId.Steam, StepId.Pour };

	/// <summary>Pixel position of the cup centre (game pixels).</summary>
	public Vector2 CupCentre => new(_cupRect.Position.X + _cupRect.Size.X / 2, _cupRect.Position.Y + _cupRect.Size.Y / 2);
	public string CupKey => _cup.Key;
	public bool MilkTrailShown => _trailFlushed;
	public int TrailPointCount => _trace.PlayerCount;
	public bool SteamPuffsActive => _puffs.Active;
	public bool PourPitcherVisible => _pourPitcher.Visible;

	public MilkStation()
	{
		_cupRect = Layout.Part(ScreenKey, "cup_top_r34");
		_pourRect = Layout.Part(ScreenKey, "pour_pitcher");
		_pitcher = AddAtPart("pitcher_cutaway", new PitcherView());
		_puffs = AddAtPart("steam_puffs", new SteamPuffs());
		_thermo = AddAtPart("thermometer", new MeterView { Vertical = true });
		_cup = AddAtPart("cup_top_r34", new PourCupView());
		_trace = new TraceView { MouseFilter = MouseFilterEnum.Ignore, Position = _cup.Position, Size = _cup.Size };
		AddChild(_trace);
		_whiskSprite = AddSprite("cup_top_r34", StationArtKeys.PartMixWhisk);
		_pourPitcher = AddSprite("pour_pitcher", StationArtKeys.PartMilkPourPitcher);
		HideParts();
	}

	protected override void OnSetup()
	{
		_whisking = false;
		_trailFlushed = _revealed = false;
		_pendingTrail.Clear();
		_trace.ClearPlayer();
		_trace.SetGhost(null);
		Pointer = CupCentre;
	}

	/// <summary>Pour model coordinates (unit circle) for a pixel position, and back.</summary>
	public Pt PxToUnit(Vector2 px) => new((px.X - CupCentre.X) / CupRadiusPx, (px.Y - CupCentre.Y) / CupRadiusPx);
	public Vector2 UnitToPx(Pt u) => CupCentre + new Vector2((float)u.X, (float)u.Y) * CupRadiusPx;

	/// <summary>Game-pixel y of the wand tip for a depth (the pitcher's foam surface moves with the foam).</summary>
	public float TipPixelY(double depth) => _pitcher.Position.Y + _pitcher.TipY(depth);

	protected override void OnHoldPressed()
	{
		switch (Stage)
		{
			case StepId.Whisk:
				if (!_whisking) { _whisking = true; Pointer = CupCentre + new Vector2(WhiskRingRadiusPx, 0); }
				else { _whisking = false; Submit(Run.Whisk.Finish()); }
				break;
			case StepId.Steam:
				Run.Steam.Hold(); Held = true;
				AudioHooks.Instance?.PlaySfx(SfxId.MilkSteam);
				break;
			case StepId.Pour:
				Held = true;
				break;
		}
	}

	protected override void OnHoldReleased()
	{
		if (!Held) return;
		Held = false;
		switch (Stage)
		{
			case StepId.Steam:
				if (Run.Steam.TempC > SteamModel.SteamStartTempC) Submit(Run.Steam.Finish()); else Run.Steam.Release();
				break;
			case StepId.Pour:
				if (Run.Pour.Fill > 0) FinishPour();
				break;
		}
	}

	protected override void OnCancelHold()
	{
		if (Stage == StepId.Steam) Run.Steam.Release();
	}

	protected override void OnTick(double dt)
	{
		switch (Stage)
		{
			case StepId.Whisk:
				if (_whisking)
				{
					KeepPointerNearCup();
					Run.Whisk.Sample(new Pt(Pointer.X, Pointer.Y), new Pt(CupCentre.X, CupCentre.Y));
				}
				break;
			case StepId.Steam:
				var m = Run.Steam;
				if (Held)
				{
					// The wand follows the pointer height once the pointer has moved; arrows nudge it.
					// Arrow keys own the depth while pressed and keep it when released; only a real mouse move hands it back to the pointer.
					if (Steer.Y != 0) { m.SetDepth(m.Depth + Steer.Y * KeyDepthPerSecond * dt); PointerFromMouse = false; }
					else if (PointerFromMouse) m.SetDepth(_pitcher.DepthAtY(Pointer.Y - _pitcher.Position.Y));
				}
				m.Tick(dt);
				break;
			case StepId.Pour:
				var p = Run.Pour;
				if (Held)
				{
					KeepPointerNearCup();
					p.Pour(PxToUnit(Pointer), dt);
					var local = Pointer - _cup.Position;
					if (_trailFlushed) _trace.AddPlayerPoint(local);
					else
					{
						_pendingTrail.Add(local);   // the milk is invisible until the cup is half full; then the whole trail appears
						if (p.MilkVisible)
						{
							foreach (var q in _pendingTrail) _trace.AddPlayerPoint(q);
							_pendingTrail.Clear();
							_trailFlushed = true;
						}
					}
					if (p.IsFull) { Held = false; FinishPour(); }
				}
				break;
		}
		_puffs.Advance(dt, Stage == StepId.Steam && Run.Steam.Holding);
	}

	private void FinishPour()
	{
		var result = Run.Pour.Finish();
		if (!_trailFlushed)
		{
			foreach (var q in _pendingTrail) _trace.AddPlayerPoint(q);
			_pendingTrail.Clear();
			_trailFlushed = true;
		}
		_revealed = Run.Drink == ItemId.Latte;
		_pourScore = result.Score;
		Submit(result);
	}

	private void KeepPointerNearCup()
	{
		var min = CupCentre - new Vector2(CupRadiusPx + 8, CupRadiusPx + 8);
		var max = CupCentre + new Vector2(CupRadiusPx + 8, CupRadiusPx + 8);
		Pointer = Pointer.Clamp(min, max);
	}

	protected override void Render()
	{
		var st = Run.Steam; var pour = Run.Pour; var whisk = Run.Whisk;
		bool work = HasWork;
		bool matcha = Run.Drink == ItemId.Matcha;
		var stage = Stage;

		// Pitcher: milk and foam follow the steam model; the wand is shown while steaming.
		_pitcher.Set(st?.FoamCm ?? 0, st?.Depth ?? SteamModel.SteamStartDepth, st?.State ?? SteamState.Cold, st?.BubblyFraction ?? 0, stage == StepId.Steam);
		if (st != null) _thermo.Set(0, SteamModel.SteamMaxTempC, st.TempC, st.TempBand.Min, st.TempBand.Max, SteamModel.SteamScaldC);
		else if (whisk != null) _thermo.Set(0, 1, whisk.Value, whisk.Band.Min, whisk.Band.Max, WhiskModel.ClumpedFrom);
		else _thermo.Set(0, SteamModel.SteamMaxTempC, SteamModel.SteamStartTempC, SteamModel.SteamBandMin, SteamModel.SteamBandMax, SteamModel.SteamScaldC);

		// Cup: matcha is whisked in an empty cup; other drinks pour onto the crema. A finished latte pour reveals its pattern art.
		string key = matcha ? StationArtKeys.PartMilkCupTopR34None : StationArtKeys.PartMilkCupTopR34Crema;
		if (_revealed) key = PatternKey(_pourScore >= StarRating.TwoStarMin ? PatternOf(Run) : PourPattern.Blob);
		_cup.Set(key, matcha && work, stage == StepId.Whisk ? WhiskRingRadiusPx : 0);

		if (pour != null && _trace.GhostCount == 0 && !_revealed)
		{
			var pts = new List<Vector2>();
			foreach (var g in pour.Ghost) pts.Add(UnitToPx(g) - _cup.Position);
			_trace.SetGhost(pts);
		}
		if (_revealed && _trace.GhostCount > 0) { _trace.SetGhost(null); _trace.ClearPlayer(); }
		_trace.Visible = stage == StepId.Pour || (pour != null && !_revealed);

		_whiskSprite.Visible = stage == StepId.Whisk && _whisking;
		if (_whiskSprite.Visible) _whiskSprite.Position = (Pointer - new Vector2(5, 24)).Round();   // sprite 10x26: the tip at the pointer
		_pourPitcher.Visible = stage == StepId.Pour;
		_pourPitcher.Position = stage == StepId.Pour && Held
			? (Pointer + new Vector2((float)PourSpoutOffsetX, (float)PourSpoutOffsetY)).Round()
			: new Vector2(_pourRect.Position.X, _pourRect.Position.Y);
	}

	/// <summary>CoffeeOrderRun does not expose its pattern, so it is recognised by comparing the run's ghost with each pattern's ghost
	/// (same model code, so it stays correct even if the point counts change).</summary>
	private static PourPattern PatternOf(CoffeeOrderRun run)
	{
		var ghost = run.Pour?.Ghost;
		if (ghost == null) return PourPattern.Blob;
		_ghosts ??= new Dictionary<PourPattern, IReadOnlyList<Pt>>();
		foreach (PourPattern p in Enum.GetValues(typeof(PourPattern)))
		{
			if (!_ghosts.TryGetValue(p, out var g)) _ghosts[p] = g = new PourModel(Difficulty.Default, p).Ghost;
			if (g.Count != ghost.Count) continue;
			bool same = true;
			for (int i = 0; i < g.Count && same; i++) same = g[i].X == ghost[i].X && g[i].Y == ghost[i].Y;
			if (same) return p;
		}
		return PourPattern.Blob;
	}

	public static string PatternKey(PourPattern p) => p switch
	{
		PourPattern.Heart => StationArtKeys.PartMilkCupTopR34Heart,
		PourPattern.Tulip => StationArtKeys.PartMilkCupTopR34Tulip,
		PourPattern.Rosetta => StationArtKeys.PartMilkCupTopR34Rosetta,
		_ => StationArtKeys.PartMilkCupTopR34Blob,
	};

	protected override (string key, string name, string sentence, string[] chips) HudText()
	{
		switch (Stage)
		{
			case StepId.Whisk:
				return _whisking
					? ("whisk-run", "Whisk", "Stir round the ring in steady circles. Click again when the meter is green.", new[] { "Mouse", "Arrows" })
					: ("whisk", "Whisk", "Click to start whisking the matcha, then stir in circles.", new[] { "Space", "Mouse" });
			case StepId.Steam:
				return ("steam-" + Run.Steam.State, "Steam", Run.Steam.State switch
				{
					SteamState.Stretch => "Stretching: foam is growing. Go a little deeper when you have enough.",
					SteamState.Bubbly => "Too shallow: big bubbles! Dip the wand a little deeper.",
					SteamState.Scald => "Too hot! Let go now.",
					SteamState.Silky => "Rolling silky milk. Let go in the green zone.",
					_ => "Hold to steam. Wand near the top makes foam, deeper rolls it. Let go in the green.",
				}, new[] { "Space", "Up/Down" });
			case StepId.Pour:
				return ("pour", "Pour", "Hold to pour and trace the dotted pattern. Milk shows once the cup is half full.", new[] { "Space", "Mouse" });
		}
		if (!HasWork) return ("none", "Milk", "No milk in this drink. Try the Espresso tab.", Array.Empty<string>());
		if (Run.IsDone) return ("done", "Milk", "All done. Serve the order.", Array.Empty<string>());
		return ("wait", "Milk", "Finish the espresso shot first, then come back.", Array.Empty<string>());
	}
}
