using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Bakery step 2: the day's shared <see cref="Oven"/>. Mixed batters wait at the left (drag or click one into a free slot), each slot
/// shows its pastry (swapped by stage) and a ring timer, and clicking a slot pulls it out onto the cooling rack.
/// The screen never creates or ticks the Oven (the host does, so it keeps baking while this tab is hidden); <c>Tick</c> only
/// refreshes the pictures. Pulls are reported ONLY by <c>oven.Pulled</c> (BakeSlot.OrderId says whose order). The inherited
/// <c>Finished</c> event is kept for contract compatibility but this screen never raises it (it would carry no order id).
/// </summary>
public partial class OvenStation : BakeryStationBase
{
	private const int WaitingShown = 2, RackSpots = 4;
	private static readonly string[] RackParts = { "rack_top_0", "rack_top_1", "rack_top_2", "rack_low_0" };

	private readonly TextureRect[] _slotSprites = new TextureRect[Oven.SlotCount];
	private readonly RingTimerView[] _timers = new RingTimerView[Oven.SlotCount];
	private readonly TextureRect[] _waitSprites = new TextureRect[WaitingShown];
	private readonly TextureRect[] _rackSprites = new TextureRect[RackSpots];
	private readonly List<(ItemId Pastry, string State)> _rack = new();
	private readonly Label _more = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly TextureRect _dragSprite;
	private Oven _oven;
	private int _dragIndex = -1;
	private Vector2 _dragFrom;
	private bool _dragMoved;

	protected override string LayoutScreen => "oven";
	public Oven Oven => _oven;
	public bool IsDragging => _dragIndex >= 0;
	public int RackCount => _rack.Count;
	public Rect2 SlotRect(int slot) => Part($"slot_{slot}_pastry");
	public Rect2 WaitingRect(int i) => Part($"waiting_{i}");
	public RingTimerView TimerOf(int slot) => _timers[slot];
	public string SlotKey(int slot) => _slotKeys[slot];
	public string WaitingKey(int i) => _waitKeys[i];
	public string RackKey(int i) => i < _rack.Count ? PastryKey(_rack[i].Pastry, _rack[i].State) : null;
	public bool RackShown(int i) => _rackSprites[i].Visible;
	public bool SlotShown(int slot) => _slotSprites[slot].Visible;
	public bool MoreShown => _more.Visible;
	public string MoreText => _more.Text;
	private readonly string[] _slotKeys = new string[Oven.SlotCount];
	private readonly string[] _waitKeys = new string[WaitingShown];

	public OvenStation()
	{
		for (int s = 0; s < Oven.SlotCount; s++)
		{
			_timers[s] = new RingTimerView { CustomMinimumSize = Vector2.Zero };
			var t = Part($"slot_{s}_timer");
			_timers[s].Position = t.Position; _timers[s].Size = t.Size;
			AddChild(_timers[s]);
			_slotSprites[s] = AddSprite(StationArtKeys.PastryMuffinRaw, SlotRect(s).Position);
			_slotSprites[s].Visible = false;
		}
		for (int i = 0; i < WaitingShown; i++)
		{
			_waitSprites[i] = AddSprite(StationArtKeys.PastryMuffinRaw, WaitingRect(i).Position);
			_waitSprites[i].Visible = false;
		}
		for (int i = 0; i < RackSpots; i++)
		{
			_rackSprites[i] = AddSprite(StationArtKeys.PastryMuffinGolden, Part(RackParts[i]).Position);
			_rackSprites[i].Visible = false;
		}
		var w = WaitingRect(WaitingShown - 1);
		_more.Position = new Vector2(w.End.X + 2, w.Position.Y);
		_more.Visible = false;
		_more.AddThemeColorOverride("font_color", Palette.Espresso);
		AddChild(_more);
		_dragSprite = AddSprite(StationArtKeys.PastryMuffinRaw, Vector2.Zero);
		_dragSprite.Visible = false;
	}

	/// <summary>Use the day's shared oven. Safe to call again with another oven (the old subscription is dropped).</summary>
	public void Setup(Oven oven)
	{
		if (_oven != null) _oven.Pulled -= OnPulled;
		_oven = oven ?? throw new ArgumentNullException(nameof(oven));
		_oven.Pulled += OnPulled;
		_rack.Clear();
		_dragIndex = -1; StopBounce(); _dragSprite.Visible = false;
		Refresh();
	}

	public override void _ExitTree()
	{
		if (_oven != null) _oven.Pulled -= OnPulled; // the oven outlives this screen, so drop the event subscription
		base._ExitTree();
	}

	public override void _EnterTree()
	{
		base._EnterTree();
		if (_oven != null) { _oven.Pulled -= OnPulled; _oven.Pulled += OnPulled; }
	}

	protected override void OnEnter() { Refresh(); UpdateHud(); }

	protected override void OnExit() { CancelDrag(); }

	private void UpdateHud() => SetHud(1, "Drag batter in, pull it when golden", "Drag", "Click");

	private void OnPulled(BakeSlot slot, StepResult result)
	{
		_rack.Add((slot.Pastry, StateName(slot.Stage)));
		while (_rack.Count > RackSpots) _rack.RemoveAt(0);
		Refresh();
		// Deliberately no RaiseFinished: a pull may belong to any order (or a prep batch), so bake results come only from
		// oven.Pulled / BakeSlot.OrderId.
	}

	private static string StateName(BakeStage s) => s switch
	{
		BakeStage.Raw => "raw", BakeStage.Under => "under", BakeStage.Golden => "golden", _ => "burnt",
	};

	protected override void OnTick(double dt, bool pressed, bool released)
	{
		if (_oven == null) return;
		if (IsActive)
		{
			if (pressed && _dragIndex < 0) HandlePress();
			if (_dragIndex >= 0)
			{
				_dragSprite.Position = (Pointer - _dragSprite.Size / 2).Floor();
				if (Pointer.DistanceTo(_dragFrom) > 3) _dragMoved = true;
				if (released) DropWaiting();
			}
		}
		Refresh();
	}

	private Rect2 SlotHit(int s) => SlotRect(s).Grow(9);

	private void HandlePress()
	{
		for (int i = 0; i < Math.Min(WaitingShown, _oven.Waiting.Count); i++)
		{
			if (!WaitingRect(i).Grow(2).HasPoint(Pointer)) continue;
			_dragIndex = i; _dragFrom = Pointer; _dragMoved = false;
			StopBounce();
			SetTexture(_dragSprite, PastryKey(_oven.Waiting[i].Pastry, "raw"));
			_dragSprite.Visible = true;
			AudioHooks.Instance?.PlaySfx(SfxId.Click);
			return;
		}
		for (int s = 0; s < Oven.SlotCount; s++)
		{
			if (_oven.Slots[s] == null || !SlotHit(s).HasPoint(Pointer)) continue;
			_oven.Pull(s, out _); // raises Pulled -> OnPulled puts it on the rack
			AudioHooks.Instance?.PlaySfx(SfxId.Confirm);
			return;
		}
	}

	private void DropWaiting()
	{
		int idx = _dragIndex;
		_dragIndex = -1;
		bool ok = false;
		if (!_dragMoved)
		{
			for (int s = 0; s < Oven.SlotCount && !ok; s++)
				if (_oven.Slots[s] == null) ok = _oven.InsertFromWaiting(idx, s); // a plain click: first free slot
		}
		else
		{
			for (int s = 0; s < Oven.SlotCount; s++)
				if (SlotHit(s).HasPoint(Pointer)) { ok = _oven.InsertFromWaiting(idx, s); break; }
		}
		if (ok) { _dragSprite.Visible = false; AudioHooks.Instance?.PlaySfx(SfxId.Confirm); }
		else
		{
			AudioHooks.Instance?.PlaySfx(SfxId.Cancel);
			var home = WaitingRect(idx);
			BounceHome(_dragSprite, home.Position + (home.Size - _dragSprite.Size) / 2);
		}
	}

	private void CancelDrag() { _dragIndex = -1; _dragSprite.Visible = false; }

	private void Refresh()
	{
		if (_oven == null) return;
		double gFrom = _oven.GoldenBand.Min, gTo = _oven.GoldenBand.Max;
		for (int s = 0; s < Oven.SlotCount; s++)
		{
			var slot = _oven.Slots[s];
			_slotSprites[s].Visible = slot != null;
			_slotKeys[s] = null;
			if (slot != null)
			{
				_slotKeys[s] = PastryKey(slot.Pastry, StateName(slot.Stage));
				SetTexture(_slotSprites[s], _slotKeys[s]);
				_slotSprites[s].Position = SitIn(SlotRect(s), _slotSprites[s].Size);
			}
			_timers[s].Modulate = slot != null ? Colors.White : new Color(Palette.Milk, 0.45f);
			_timers[s].Set(slot?.Fraction ?? 0, gFrom, gTo, Oven.BurntFrom);
		}
		for (int i = 0; i < WaitingShown; i++)
		{
			bool has = i < _oven.Waiting.Count && i != _dragIndex;
			_waitSprites[i].Visible = has;
			_waitKeys[i] = null;
			if (i < _oven.Waiting.Count)
			{
				_waitKeys[i] = PastryKey(_oven.Waiting[i].Pastry, "raw");
				SetTexture(_waitSprites[i], _waitKeys[i]);
				_waitSprites[i].Position = SitIn(WaitingRect(i), _waitSprites[i].Size);
			}
		}
		int extra = _oven.Waiting.Count - WaitingShown;
		_more.Visible = extra > 0;
		if (extra > 0) _more.Text = $"+{extra}";
		for (int i = 0; i < RackSpots; i++)
		{
			_rackSprites[i].Visible = i < _rack.Count;
			if (i < _rack.Count)
			{
				SetTexture(_rackSprites[i], RackKey(i));
				_rackSprites[i].Position = SitIn(Part(RackParts[i]), _rackSprites[i].Size);
			}
		}
	}
}
