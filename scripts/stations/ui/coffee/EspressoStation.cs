using System;
using Godot;

/// <summary>
/// The Espresso screen: Grind, Tamp and Pull on one picture (scenes/stations/coffee/EspressoStation.tscn). It places the layout.json parts
/// and drives the run's GrindModel, TampModel and ShotModel.
/// Grind: hold (Space / left mouse), release in the green dose zone. Tamp: hold to press, keep the bubble in the ring (arrows, or the mouse
/// while the mouse button is held), release in the green. Pull: click to start, click to stop.
/// Steps the drink does not use are skipped: the screen reads whichever of Grind/Tamp/Pull the run has, so a run without them shows
/// "nothing to do here" and never raises Finished.
/// </summary>
public partial class EspressoStation : CoffeeStationBase
{
	public const double PullLockSeconds = 0.6;       // ignore the start click for a moment after the tamp so a double click does not start the shot
	public const double PullTotalExtraSeconds = 6;   // the ring runs to the tiger end + this, then the shot stops itself
	public const double MouseSteerGainPxPerUnit = 4; // distance from the bubble to the pointer (px) that equals full steer

	private TextureRect _portaGrinder, _portaLocked, _basket, _tamper, _levelSprite, _cup, _stream;
	private MeterView _dose, _pressure;
	private RingTimerView _timer;
	private TampBubbleView _bubble;
	private Rect2I _levelRect;
	private double _pullLock, _pullTotal = 36;

	/// <summary>Catalog key of the basket sprite now shown (empty / loose / tamped / uneven / channel / spent).</summary>
	public string BasketKey { get; private set; } = StationArtKeys.PartEspressoBasketR30Empty;
	/// <summary>Catalog key of the shot stream frame now shown, or null while no shot is running.</summary>
	public string StreamKey { get; private set; }
	public bool StreamVisible => _stream.Visible;
	public bool TamperVisible => _tamper.Visible;
	public bool PortafilterAtGrinderVisible => _portaGrinder.Visible;
	public string CupKey { get; private set; }

	protected override string ScreenKey => "espresso";
	protected override StepId[] MySteps { get; } = { StepId.Grind, StepId.Tamp, StepId.Pull };

	public EspressoStation()
	{
		_basket = AddSprite("basket_r30", StationArtKeys.PartEspressoBasketR30Empty);
		_tamper = AddSprite("tamper_top_r23", StationArtKeys.PartEspressoTamperTopR23);
		_levelSprite = AddSprite("bubble_level", StationArtKeys.PartEspressoBubbleLevel);
		_bubble = AddAtPart("bubble_level", new TampBubbleView());
		_levelRect = Layout.Part(ScreenKey, "bubble_level");
		_portaGrinder = AddSprite("portafilter_at_grinder", StationArtKeys.PartEspressoPortafilterAtGrinder);
		_portaLocked = AddSprite("portafilter_locked", StationArtKeys.PartEspressoPortafilterLocked);
		_cup = AddSprite("cup", StationArtKeys.PartEspressoCupFill0);
		_stream = AddSprite("shot_stream", StationArtKeys.StreamDark0);
		_dose = AddAtPart("dose_meter", new MeterView { Vertical = true });
		_pressure = AddAtPart("pressure_meter", new MeterView { Vertical = true });
		_timer = AddAtPart("shot_timer", new RingTimerView());
	}

	protected override void OnSetup()
	{
		_pullLock = 0;
	}

	protected override void OnHoldPressed()
	{
		switch (Stage)
		{
			case StepId.Grind:
				Run.Grind.Hold(); Held = true;
				break;
			case StepId.Tamp:
				Run.Tamp.Hold(); Held = true;
				break;
			case StepId.Pull:
				if (_pullLock > 0) break;
				if (!Run.Shot.Running)
				{
					Run.Shot.Start();
					_pullTotal = Run.Shot.TigerEnd + PullTotalExtraSeconds;
					AudioHooks.Instance?.PlaySfx(SfxId.ShotPull);
				}
				else Submit(Run.Shot.Stop());
				break;
		}
	}

	protected override void OnHoldReleased()
	{
		if (!Held) return;
		Held = false;
		switch (Stage)
		{
			case StepId.Grind:
				if (Run.Grind.Grams > 0) Submit(Run.Grind.Finish()); else Run.Grind.Release(); // a bare click is not a dose
				break;
			case StepId.Tamp:
				Submit(Run.Tamp.Finish());   // the model has no separate Release: letting go is the end of the press
				_pullLock = PullLockSeconds;
				break;
		}
	}

	protected override void OnCancelHold()
	{
		if (Stage == StepId.Grind) Run.Grind.Release();
		else if (Stage == StepId.Tamp) { Submit(Run.Tamp.Finish()); _pullLock = PullLockSeconds; }   // leaving the tab mid-press counts as letting go
	}

	protected override void OnTick(double dt)
	{
		if (_pullLock > 0) _pullLock -= dt;
		switch (Stage)
		{
			case StepId.Grind:
				Run.Grind.Tick(dt);
				break;
			case StepId.Tamp:
				if (Held)
				{
					var steer = Steer;
					if (steer == Vector2.Zero && HeldByMouse && PointerMoved)
					{
						// The bubble chases the mouse: pointer offset from the bubble, in steer units.
						var centre = new Vector2(_levelRect.Position.X + _levelRect.Size.X / 2f, _levelRect.Position.Y + _levelRect.Size.Y / 2f);
						var bubble = centre + new Vector2((float)Run.Tamp.Bubble.X, (float)Run.Tamp.Bubble.Y);
						steer = ((Pointer - bubble) / (float)MouseSteerGainPxPerUnit).Clamp(-Vector2.One, Vector2.One);
					}
					Run.Tamp.Steer(steer.X, steer.Y);
				}
				Run.Tamp.Tick(dt);
				break;
			case StepId.Pull:
				Run.Shot.Tick(dt);
				if (Run.Shot.Running && Run.Shot.Elapsed >= _pullTotal) Submit(Run.Shot.Stop());   // forgot to stop: the model scores it
				break;
		}
	}

	protected override void Render()
	{
		var g = Run.Grind; var t = Run.Tamp; var s = Run.Shot;
		bool tampDone = Run.Results.Has(StepId.Tamp), pullDone = Run.Results.Has(StepId.Pull);
		bool work = HasWork;
		_basket.Visible = work;
		_portaGrinder.Visible = g != null && t == null;
		_portaLocked.Visible = s != null;
		_tamper.Visible = _levelSprite.Visible = _bubble.Visible = Stage == StepId.Tamp;
		_stream.Visible = s != null && s.Running;

		// Basket: empty -> loose (tamping) -> tamped/uneven/channel (tamp result) -> spent (after the shot).
		string basket = StationArtKeys.PartEspressoBasketR30Empty;
		if (t != null) basket = StationArtKeys.PartEspressoBasketR30Loose;
		if (tampDone) basket = BasketFor(t.Quality);
		if (pullDone) basket = StationArtKeys.PartEspressoBasketR30Spent;
		BasketKey = basket;
		SetTexture(_basket, basket);

		_dose.Set(0, GrindModel.GrindMaxGrams, g?.Grams ?? 0, g?.Band.Min ?? GrindModel.GrindBandMin, g?.Band.Max ?? GrindModel.GrindBandMax);
		_pressure.Set(0, 1, t?.Pressure ?? 0, t?.PressureBand.Min ?? TampModel.TampBandMin, t?.PressureBand.Max ?? TampModel.TampBandMax);
		if (t != null) _bubble.Set(new Vector2((float)t.Bubble.X, (float)t.Bubble.Y), t.RingRadius, !tampDone);

		if (s != null)
		{
			StreamKey = s.Running ? StreamKeyFor(s.Stage, s.StreamFrame) : null;
			if (StreamKey != null) SetTexture(_stream, StreamKey);
			CupKey = CupKeyFor(s.CupFill);
			SetTexture(_cup, CupKey);
			double total = Math.Max(_pullTotal, 1);
			_timer.Set(s.Elapsed / total, s.Window.Min / total, s.Window.Max / total, s.TigerEnd / total);
		}
		else
		{
			CupKey = StationArtKeys.PartEspressoCupFill0;
			SetTexture(_cup, CupKey);
			_timer.Set(0, ShotModel.PullBandMin / _pullTotal, ShotModel.PullBandMax / _pullTotal, ShotModel.TigerEndSeconds / _pullTotal);
		}
	}

	public static string BasketFor(TampQuality q) => q switch
	{
		TampQuality.Uneven => StationArtKeys.PartEspressoBasketR30Uneven,
		TampQuality.Channel => StationArtKeys.PartEspressoBasketR30Channel,
		_ => StationArtKeys.PartEspressoBasketR30Tamped,
	};

	/// <summary>The 1x stream frame for a stage (dark, tiger, blonde) and animation frame 0..3.</summary>
	public static string StreamKeyFor(StreamStage stage, int frame) => (stage, Math.Clamp(frame, 0, 3)) switch
	{
		(StreamStage.Dark, 0) => StationArtKeys.StreamDark0, (StreamStage.Dark, 1) => StationArtKeys.StreamDark1,
		(StreamStage.Dark, 2) => StationArtKeys.StreamDark2, (StreamStage.Dark, _) => StationArtKeys.StreamDark3,
		(StreamStage.Tiger, 0) => StationArtKeys.StreamTiger0, (StreamStage.Tiger, 1) => StationArtKeys.StreamTiger1,
		(StreamStage.Tiger, 2) => StationArtKeys.StreamTiger2, (StreamStage.Tiger, _) => StationArtKeys.StreamTiger3,
		(_, 0) => StationArtKeys.StreamBlonde0, (_, 1) => StationArtKeys.StreamBlonde1,
		(_, 2) => StationArtKeys.StreamBlonde2, _ => StationArtKeys.StreamBlonde3,
	};

	public static string CupKeyFor(int fill) => Math.Clamp(fill, 0, 4) switch
	{
		0 => StationArtKeys.PartEspressoCupFill0, 1 => StationArtKeys.PartEspressoCupFill1, 2 => StationArtKeys.PartEspressoCupFill2,
		3 => StationArtKeys.PartEspressoCupFill3, _ => StationArtKeys.PartEspressoCupFill4,
	};

	protected override (string key, string name, string sentence, string[] chips) HudText()
	{
		switch (Stage)
		{
			case StepId.Grind:
				return ("grind", "Grind", "Hold to grind the beans. Let go when the dose reaches the green zone.", new[] { "Space", "Mouse" });
			case StepId.Tamp:
				return ("tamp", "Tamp", "Hold to press. Keep the bubble inside the ring and let go in the green.", new[] { "Space", "Arrows" });
			case StepId.Pull:
				return Run.Shot.Running
					? ("pull-run", "Pull", "Stop the shot while the stream is still striped, in the green.", new[] { "Space", "Mouse" })
					: ("pull", "Pull", "Click to start the shot, click again to stop it.", new[] { "Space", "Mouse" });
		}
		if (!HasWork) return ("none", "Espresso", "No espresso in this drink. Try the Milk tab.", Array.Empty<string>());
		if (Run.IsDone) return ("done", "Espresso", "Shot pulled. Serve the order.", Array.Empty<string>());
		return ("next", "Espresso", "Shot pulled. On to the Milk tab.", Array.Empty<string>());
	}
}

/// <summary>Small helper for "does the results list contain this step".</summary>
internal static class CoffeeResultsExtensions
{
	public static bool Has(this System.Collections.Generic.IReadOnlyList<StepResult> results, StepId step)
	{
		foreach (var r in results) if (r.Step == step) return true;
		return false;
	}
}
