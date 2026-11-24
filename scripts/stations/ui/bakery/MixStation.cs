using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Bakery step 1: drag the recipe's ingredients from the shelf into the bowl (wrong or duplicate ones bounce home, no penalty),
/// then stir the cursor round the dotted ring until the meter is in the green, and press Done.
/// Drives a <see cref="MixModel"/> passed to <see cref="Setup"/>. <see cref="Mixed"/> carries the pastry and the Mix score
/// (WP-O hands it to Oven.Enqueue). Godot note: positions come from art/stations/stations/layout.json (1x pixels, top-left rects).
/// </summary>
public partial class MixStation : BakeryStationBase
{
	private const double StepPx = 3;            // pointer paths are re-sampled every ~3 px so a fast flick still counts as a circle
	private static readonly Ingredient[] Shelf = (Ingredient[])Enum.GetValues(typeof(Ingredient));

	private readonly TextureRect[] _shelfSprites = new TextureRect[9];
	private readonly ColorRect[] _pips = new ColorRect[9];
	private readonly List<TextureRect> _added = new();
	private readonly Control _addedLayer = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly TextureRect _bowl, _whisk, _dragSprite;
	private readonly DotRingView _ring = new();
	private readonly MeterView _meter = new();
	private MixModel _mix;
	private Ingredient? _drag;
	private Vector2 _lastStir;
	private bool _hasLastStir, _finished;
	private int _shownAdded = -1;
	private double _shownValue = -1;

	public event Action<ItemId, double> Mixed;

	protected override string LayoutScreen => "mix";
	public MixModel Model => _mix;
	public bool IsDragging => _drag.HasValue;
	public bool IsFinished => _finished;
	public int AddedSpriteCount => _added.Count;
	public string BowlKey { get; private set; } = StationArtKeys.PartMixBowlW104Empty;
	public Rect2 BowlRect => Part("bowl_w104");
	public Vector2 StirCentre => StirRing.GetCenter();
	public Rect2 StirRing => Part("stir_ring");
	public Rect2 ShelfRect(Ingredient i) => Part("shelf_" + i.ToString().ToLowerInvariant());
	public bool PipShown(Ingredient i) => _pips[(int)i].Visible;
	public TextureRect WhiskSprite => _whisk;
	public TextureRect BowlSprite => _bowl;
	public MeterView Meter => _meter;

	public MixStation()
	{
		for (int i = 0; i < Shelf.Length; i++)
		{
			var r = ShelfRect(Shelf[i]);
			_shelfSprites[i] = AddSprite(IngredientKey(Shelf[i]), CentreIn(r, new Vector2(14, 14)));
			_pips[i] = new ColorRect { Color = Palette.Lamplight, Size = new Vector2(3, 3), Position = new Vector2(r.Position.X + 5, r.Position.Y - 5), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
			AddChild(_pips[i]);
		}
		AddChild(_addedLayer); // under the bowl so a long row can tuck behind its curve
		_bowl = AddSprite(BowlKey, BowlRect.Position);
		_ring.Position = StirRing.Position; _ring.Size = StirRing.Size;
		AddChild(_ring);
		var m = Part("stir_meter");
		_meter.CustomMinimumSize = Vector2.Zero;
		_meter.Position = m.Position; _meter.Size = m.Size;
		_meter.Visible = false;
		AddChild(_meter);
		_whisk = AddSprite(StationArtKeys.PartMixWhisk, Part("whisk").Position);
		_dragSprite = AddSprite(IngredientKey(Ingredient.Flour), Vector2.Zero);
		_dragSprite.Visible = false;
		DoneButton.Position = new Vector2(258, 124); // on the counter front, clear of the meter and the instruction strip
	}

	/// <summary>Start (or restart) a mix with this model. Call before Enter.</summary>
	public void Setup(MixModel mix)
	{
		_mix = mix ?? throw new ArgumentNullException(nameof(mix));
		_finished = false; _drag = null; _hasLastStir = false;
		StopBounce(); _dragSprite.Visible = false;
		foreach (var a in _added) a.Free();
		_added.Clear();
		_shownAdded = -1; _shownValue = -1;
		_whisk.Position = Part("whisk").Position;
		Refresh();
	}

	protected override void OnEnter() { Refresh(); UpdateHud(); }

	private Vector2 AddedPos(int i)
	{
		var r = Part("added_" + Math.Min(i, 2));
		var p = CentreIn(r, new Vector2(14, 14));
		if (i > 2) p.X += (i - 2) * 15;
		return p;
	}

	private int ShelfIndexAt(Vector2 p)
	{
		for (int i = 0; i < Shelf.Length; i++)
			if (ShelfRect(Shelf[i]).Grow(1).HasPoint(p)) return i;
		return -1;
	}

	protected override void OnTick(double dt, bool pressed, bool released)
	{
		if (_mix == null) return;
		if (IsActive && !_finished)
		{
			if (pressed && !_drag.HasValue)
			{
				int i = ShelfIndexAt(Pointer);
				if (i >= 0)
				{
					_drag = Shelf[i];
					StopBounce();
					SetTexture(_dragSprite, IngredientKey(Shelf[i]));
					_dragSprite.Visible = true;
					AudioHooks.Instance?.PlaySfx(SfxId.Click);
				}
			}
			if (_drag.HasValue)
			{
				_dragSprite.Position = (Pointer - _dragSprite.Size / 2).Floor();
				if (released) DropIngredient();
				_hasLastStir = false;
			}
			else StirWithPointer();
		}
		Refresh();
	}

	private void DropIngredient()
	{
		var ing = _drag.Value;
		_drag = null;
		bool inBowl = BowlRect.HasPoint(Pointer);
		if (inBowl && _mix.TryAdd(ing))
		{
			_dragSprite.Visible = false;
			var s = AddSprite(IngredientKey(ing), AddedPos(_mix.Added.Count - 1), _addedLayer);
			_added.Add(s);
			AudioHooks.Instance?.PlaySfx(SfxId.Confirm);
		}
		else
		{
			if (inBowl) AudioHooks.Instance?.PlaySfx(SfxId.Cancel); // wrong or already added: just bounce home
			BounceHome(_dragSprite, ShelfRect(ing).Position + (ShelfRect(ing).Size - new Vector2(14, 14)) / 2);
		}
	}

	private void StirWithPointer()
	{
		if (!_mix.IsReady || !BowlRect.HasPoint(Pointer)) { _hasLastStir = false; return; }
		if (_hasLastStir)
		{
			var d = Pointer - _lastStir;
			int steps = Math.Max(1, (int)Math.Ceiling(d.Length() / StepPx));
			for (int s = 1; s <= steps; s++)
				SampleStir(_lastStir + d * (s / (float)steps));
		}
		else SampleStir(Pointer);
		_lastStir = Pointer; _hasLastStir = true;
	}

	/// <summary>The ring is an ellipse on screen; squash its height so a circle drawn along the dots counts as a round one.</summary>
	private void SampleStir(Vector2 p)
	{
		var ring = StirRing;
		var c = ring.GetCenter();
		double k = ring.Size.X / Math.Max(1.0, ring.Size.Y);
		_mix.StirSample(new Pt(p.X, c.Y + (p.Y - c.Y) * k), new Pt(c.X, c.Y));
	}

	private void Refresh()
	{
		if (_mix == null) return;
		int added = _mix.Added.Count;
		if (added != _shownAdded)
		{
			_shownAdded = added;
			var need = PastryRecipes.IngredientsFor(_mix.Pastry);
			for (int i = 0; i < Shelf.Length; i++)
				_pips[i].Visible = !_finished && need.Contains(Shelf[i]) && !_mix.Added.Contains(Shelf[i]);
			_ring.Lit = _mix.IsReady;
			_meter.Visible = _mix.IsReady;
			ShowDone(_mix.IsReady && !_finished);
			UpdateHud();
		}
		string key = added == 0 ? StationArtKeys.PartMixBowlW104Empty : _mix.Bowl switch
		{
			BowlState.Dry => StationArtKeys.PartMixBowlW104Dry,
			BowlState.Streaky => StationArtKeys.PartMixBowlW104Streaky,
			BowlState.Smooth => StationArtKeys.PartMixBowlW104Smooth,
			_ => StationArtKeys.PartMixBowlW104Tough,
		};
		if (key != BowlKey) { BowlKey = key; SetTexture(_bowl, key); }
		if (_mix.Value != _shownValue)
		{
			_shownValue = _mix.Value;
			double warn = Math.Max(MixModel.ToughFrom, _mix.Band.Max);
			_meter.Set(0, 1, _mix.Value, _mix.Band.Min, _mix.Band.Max, warn);
		}
		if (IsActive && !_finished && _mix.IsReady && !_drag.HasValue && BowlRect.HasPoint(Pointer))
			_whisk.Position = (Pointer - new Vector2(5, 24)).Floor(); // tip of the whisk at the cursor
	}

	private void UpdateHud()
	{
		if (_mix == null) return;
		if (_finished) SetHud(0, "Mixed! Off to the oven", "Oven tab");
		else if (_mix.IsReady) SetHud(0, "Stir round the ring, then Done", "Circle", "Done");
		else SetHud(0, "Drag the lit ingredients in", "Drag");
	}

	protected override void OnExit() { _drag = null; _dragSprite.Visible = false; _hasLastStir = false; }

	public override void Done()
	{
		if (_mix == null || _finished || !IsActive || !_mix.IsReady || _mix.Value <= 0) return;
		var r = _mix.Finish();
		_finished = true;
		_shownAdded = -1; // force the HUD / pips to refresh
		Refresh();
		AudioHooks.Instance?.PlaySfx(SfxId.Confirm);
		Mixed?.Invoke(_mix.Pastry, r.Score);
		RaiseFinished(r);
	}
}
