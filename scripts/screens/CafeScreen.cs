using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// The Open screen (Open.tscn): the real day. It wires the logic classes (spawner, patience, tips, slots, summary)
/// to the views (room, customers, tickets, dialogue box, brew panel). It adds no rules of its own.
///
/// Per-customer state machine (see docs/ARCHITECTURE.md):
///   Arriving -> Waiting -> Ordering -> Brewing -> Served -> (optional chat) -> Leaving
/// A customer whose patience hits 0 while Waiting/Ordering/Brewing is recorded as a walkout and goes to Leaving.
///
/// Godot notes: _Process runs every frame; a CanvasLayer is a separate drawing layer (used for UI over the world);
/// a Control with MouseFilter=Ignore lets clicks fall through to _UnhandledInput (a Stop control would swallow them).
/// The clock keeps running while brewing (design choice): a long brew just costs patience.
/// </summary>
public partial class CafeScreen : Control
{
	public const double WalkSeconds = 1.0;
	public const double LeaveSeconds = 1.0;
	public const double LingerSeconds = 6.0;     // how long a served customer stays open to a chat
	public const double ChatLineSeconds = 3.0;   // how long the small-talk line stays up
	internal const int TicketWidth = 102;         // OrderTicket panel width (3 x 102 + 2 x 3 = 312 fits 320)
	internal const int TicketGap = 3;
	internal const int HintMargin = 2, HintTop = 23, HintHeight = 18; // first-day hint strip, between the HUD (ends y=23) and the tickets
	internal const int TicketTop = 42;            // below the hint strip; tickets are ~41 px tall so they end above the customers' patience bars (y 86)
	internal const int MaxTickets = 3;
	internal const int OvenIconX = 155, OvenIconY = 6;

	private enum VisitState { Arriving, Waiting, Ordering, Brewing, Served, Leaving }

	private sealed class Visit
	{
		public Arrival Arrival;
		public Customer Node;
		public PatienceMeter Patience;
		public int Slot = -1;
		public VisitState State = VisitState.Arriving;
		public bool Chatted;
		public double Timer;
		public OrderTicket Ticket;
		public int OrderNumber;
		public string OrderLine;
		public MenuItem Item => Menu.Get(Arrival.Item);
		public string Name => Arrival.Customer.Name;
	}

	/// <summary>
	/// True (the default) = drink orders and made-to-order pastries open the station shell (WP-O) and a walk-in pastry is served from stock.
	/// False = the old flow: the BrewPanel timing bars for everything. Kept as the fallback; old smoke suites switch to it.
	/// </summary>
	public bool UseStations { get; set; } = true;

	/// <summary>Test hook: how the screen changes screen. The smoke suite replaces it so no scene change happens.</summary>
	internal Action<Screen> NavigateHook = ScreenKit.GoTo;

	private GameState _gs;
	private DayPlan _plan;
	private DaySummary _summary;
	private IReadOnlyList<Arrival> _schedule = Array.Empty<Arrival>();
	private int _nextArrival;
	private readonly Queue<Arrival> _atDoor = new(); // arrived but no free slot yet; the node is created when one frees
	private readonly List<Visit> _visits = new();
	private readonly List<Visit> _tickets = new();
	private readonly CounterSlots _slots = new(CafeRoom.SlotCount);
	private Random _rng;
	private int _orderCounter;
	private bool _finished;

	private CafeRoom _room;
	private Control _ui;
	private Control _ticketHost;
	private DialogueBox _dialogue;
	private BrewPanel _brew;
	private HintBar _hint;
	private OpenHintStep _hintStep = (OpenHintStep)(-1);
	private Polygon2D _marker;
	private Visit _dialogueOwner;
	private Visit _focus;
	private Visit _brewing;
	private StationSession _session;          // the open station shell (WP-O), or null
	private StationSession _sessionToFree;    // closed, hidden, freed at the start of the next Tick (never inside its own signal)
	private TextureRect _ovenIcon;             // HUD oven indicator (non-interactive), shown when the oven needs attention
	private bool _ovenAlert;
	private bool Modal => _brew != null || _session != null;

	// ---- public surface for the smoke suite (documented test hooks) ----
	public DialogueBox Dialogue => _dialogue;
	public HintBar Hint => _hint;
	public OpenHintStep HintStep => _hintStep;
	public BrewPanel ActiveBrew => _brew;
	public StationSession ActiveSession => _session;
	public CafeRoom Room => _room;
	public DaySummary Summary => _summary;
	public int ScheduleCount => _schedule.Count;
	public int VisitCount => _visits.Count;
	public bool Finished => _finished;
	public int TicketCount => _tickets.Count;
	public int WalkedOutCount => _summary.WalkedOut;

	/// <summary>Test hook: puts a scripted arrival at the door now, so a smoke suite can script exactly which customers order what.</summary>
	public void EnqueueArrivalForTests(Arrival arrival) => _atDoor.Enqueue(arrival);

	public override void _Ready()
	{
		_gs = GameState.Instance;
		_gs.StartDay();
		_plan = _gs.Plan;
		_summary = new DaySummary();
		_gs.LastSummary = _summary;
		_rng = new Random(_gs.Day * 7919 + 13);
		StockPlanner.Sync(_plan, _gs.PastryQuality); // quality record matches today's counts (Prep may have set them directly)
		_gs.DayOven.SpeedMultiplier = 1;            // Prep ran it at 4x

		// "Seed from day": the same day number always gets the same schedule.
		var available = _gs.UnlockedItems.ToList();
		_schedule = new CustomerSpawner(_gs.Day * 31 + 7).BuildSchedule(_gs.Day, _gs.DayLengthSeconds, available, _plan);

		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;

		// PackedScene: a loaded .tscn; Instantiate() makes a fresh copy of its node tree.
		_room = GD.Load<PackedScene>("res://scenes/actors/CafeRoom.tscn").Instantiate<CafeRoom>();
		AddChild(_room);
		// Actors are children of the room so it y-sorts them with the props.
		var barista = GD.Load<PackedScene>("res://scenes/actors/Barista.tscn").Instantiate<Barista>();
		barista.Position = _room.BaristaPosition;
		_room.AddChild(barista);
		var biscuit = GD.Load<PackedScene>("res://scenes/actors/Biscuit.tscn").Instantiate<Biscuit>();
		biscuit.Position = new Vector2(280, 101);
		_room.AddChild(biscuit);

		_marker = new Polygon2D
		{
			Name = "FocusMarker",
			Polygon = new[] { new Vector2(-3, 0), new Vector2(3, 0), new Vector2(0, 3) },
			Color = Palette.Lamplight,
			ZIndex = 10,
			Visible = false,
		};
		_room.AddChild(_marker);

		AddChild(GD.Load<PackedScene>("res://scenes/ui/Hud.tscn").Instantiate());

		// CanvasLayer: UI drawn above the world. The DialogueBox positions itself at (8,115) inside its parent Control.
		var layer = new CanvasLayer { Name = "UiLayer", Layer = 2 };
		AddChild(layer);
		_ui = new Control { Name = "Ui", MouseFilter = MouseFilterEnum.Ignore };
		_ui.SetAnchorsPreset(LayoutPreset.FullRect);
		layer.AddChild(_ui);

		// First-day walkthrough strip (text comes from the Godot-free Hints class; the bar is just a view).
		_hint = new HintBar { Name = "Hint", Position = new Vector2(HintMargin, HintTop), CustomMinimumSize = new Vector2(320 - 2 * HintMargin, HintHeight) };
		_ui.AddChild(_hint);

		// Oven indicator: a 10x10 clock icon (ArtCatalog falls back to a coloured rect if the art is missing) between coins and clock.
		// MouseFilter.Ignore keeps it a pure notification. Visible is only toggled when the state changes (see UpdateOvenIcon).
		_ovenIcon = new TextureRect
		{
			Name = "OvenIcon", Texture = ArtCatalog.Get(ArtKeys.IconClock), Position = new Vector2(OvenIconX, OvenIconY),
			CustomMinimumSize = new Vector2(10, 10), Size = new Vector2(10, 10), MouseFilter = MouseFilterEnum.Ignore,
			Modulate = Palette.Lamplight, Visible = false,
		};
		_ui.AddChild(_ovenIcon);

		_ticketHost = new Control { Name = "Tickets", MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(4, TicketTop) };
		_ui.AddChild(_ticketHost);

		_dialogue = GD.Load<PackedScene>("res://scenes/ui/DialogueBox.tscn").Instantiate<DialogueBox>();
		_ui.AddChild(_dialogue);
		_dialogue.StartBrewingPressed += OnStartBrewing;
		_dialogue.ChatPressed += OnChat;
		_dialogue.Hide();
	}

	public override void _Process(double delta) => Tick(delta);

	/// <summary>
	/// Advances the café by <paramref name="delta"/> seconds: spawns due arrivals, ticks patience, timers, the
	/// focus marker and the end-of-day check. GameState ticks the clock itself; this reads <c>ClockSeconds</c>.
	/// Public so the synchronous smoke suite can drive time.
	/// </summary>
	public void Tick(double delta)
	{
		if (_finished) return;

		FreeClosedSession();
		// One oven for the whole day, ticked here so it keeps baking in the café view and on every station tab.
		StationSession.TickDayOven(_gs, _session, delta, false);
		_session?.Tick(delta);

		while (_nextArrival < _schedule.Count && _schedule[_nextArrival].TimeSeconds <= _gs.ClockSeconds)
			_atDoor.Enqueue(_schedule[_nextArrival++]);
		while (_atDoor.Count > 0 && _slots.HasFree)
			SpawnVisit(_atDoor.Dequeue());

		// Index loop (no per-frame list copy); a visit is only removed later, when its Left signal fires.
		for (int i = _visits.Count - 1; i >= 0; i--)
		{
			if (i >= _visits.Count) continue;
			var v = _visits[i];
			switch (v.State)
			{
				case VisitState.Waiting:
				case VisitState.Ordering:
				case VisitState.Brewing:
					// A special pastry's customer waits while their batter bakes (P9); Mix and Top time still costs patience.
					bool waitingOnBake = v.State == VisitState.Brewing && _brewing == v && _session is { WaitingOnBake: true };
					if (OvenPolicy.PatienceDrains(waitingOnBake)) v.Patience.Tick(delta);
					v.Node.SetPatience(v.Patience.Remaining);
					if (_dialogueOwner == v) _dialogue.SetPatience(v.Patience.Remaining);
					if (v.State == VisitState.Brewing && _brew != null && _brew.StepCount > 0 && v.Ticket != null)
						v.Ticket.SetProgress((double)_brew.StepIndex / _brew.StepCount);
					if (v.State == VisitState.Brewing && _brewing == v && _session != null)
					{
						_session.SetPatience(v.Patience.Remaining); // patience keeps draining while the player works at the stations
						v.Ticket?.SetProgress(_session.Required.Count == 0 ? 0 : (double)_session.Results.Count / _session.Required.Count);
					}
					if (v.Patience.Expired) Walkout(v);
					break;
				case VisitState.Served:
					v.Timer -= delta;
					if (v.Timer <= 0) BeginLeave(v);
					break;
			}
		}

		UpdateFocus();
		UpdateHint();
		UpdateOvenIcon();

		bool timeUp = _gs.ClockSeconds >= _gs.DayLengthSeconds;
		if (timeUp && _nextArrival >= _schedule.Count && _atDoor.Count == 0 && _visits.Count == 0)
			FinishDay();
	}

	/// <summary>Shows the oven icon while a slot is almost done, golden or burnt (so a batter left in the oven is never invisible); only touches the node on change.</summary>
	private void UpdateOvenIcon()
	{
		bool alert = OvenPolicy.NeedsAttention(_gs.DayOven);
		if (alert == _ovenAlert) return;
		_ovenAlert = alert;
		_ovenIcon.Visible = alert;
	}

	public bool OvenIconVisible => _ovenIcon is { Visible: true };

	/// <summary>Derives the walkthrough step from the state machine (nothing is stored) and shows it when it changes.</summary>
	private void UpdateHint()
	{
		bool waiting = false;
		foreach (var v in _visits) if (v.State == VisitState.Waiting) { waiting = true; break; }
		var step = Hints.OpenStep(_gs.Day, Modal, _dialogueOwner is { State: VisitState.Ordering },
			_dialogueOwner is { State: VisitState.Served }, waiting, _summary.Served);
		if (step == _hintStep) return;
		_hintStep = step;
		_hint.SetText(Hints.OpenText(step));
	}

	// ---------------------------------------------------------------- spawning and arrival

	private void SpawnVisit(Arrival arrival)
	{
		var v = new Visit { Arrival = arrival, Slot = _slots.TryOccupy() };
		var node = GD.Load<PackedScene>("res://scenes/actors/Customer.tscn").Instantiate<Customer>();
		node.Setup(arrival.Customer.ArtKey, arrival.Customer.Name);
		node.ShowPatience(false);
		node.Position = _room.DoorPosition;
		v.Node = node;
		// Signals are connected before the node enters the tree. We add it first and only then call WalkTo, so
		// the slide is a real Tween (before entering the tree, WalkTo would snap and emit deferred instead).
		node.Arrived += () => OnArrived(v);
		node.Left += () => OnLeft(v);
		_room.AddChild(node);
		_visits.Add(v);
		AudioHooks.Instance?.PlaySfx(SfxId.DoorBell);
		node.WalkTo(_room.GetSlotPosition(v.Slot), WalkSeconds);
	}

	private void OnArrived(Visit v)
	{
		if (v.State != VisitState.Arriving) return;
		v.State = VisitState.Waiting;
		// Patience starts when the customer reaches the counter.
		v.Patience = new PatienceMeter(PatienceMeter.TotalSeconds(v.Arrival.Customer, v.Arrival.Mood));
		v.Node.SetPatience(1);
		v.Node.ShowPatience(true);
		// (No in-world name label: at 12 px it collides with the order tickets; the ticket and dialogue show the name.)
	}

	private void OnLeft(Visit v)
	{
		_slots.Release(v.Slot);
		_visits.Remove(v);
		RemoveTicket(v);
		if (_focus == v) _focus = null;
		v.Node.QueueFree();
	}

	private void BeginLeave(Visit v)
	{
		if (v.State == VisitState.Leaving) return;
		if (_dialogueOwner == v) CloseDialogue();
		if (_brewing == v) FreeBrew();
		v.State = VisitState.Leaving;
		v.Node.ShowPatience(false);
		v.Node.ShowName(false);
		RemoveTicket(v);
		if (_focus == v) _focus = null;
		v.Node.Leave(_room.DoorPosition, LeaveSeconds);
	}

	private void Walkout(Visit v)
	{
		_summary.RecordWalkout();
		AudioHooks.Instance?.PlaySfx(SfxId.Cancel);
		BeginLeave(v);
	}

	// ---------------------------------------------------------------- ordering, brewing, serving, chat

	/// <summary>Click at a GLOBAL (canvas) position, e.g. the mouse: converted to the room's local space first.</summary>
	public bool ClickAtGlobal(Vector2 globalPoint) => ClickAt(_room.ToLocal(globalPoint));

	/// <summary>Click at a ROOM-LOCAL position (where customers' Position lives): take their order if waiting. True if it did.</summary>
	public bool ClickAt(Vector2 point)
	{
		foreach (var v in _visits)
		{
			if (v.State != VisitState.Waiting) continue;
			var size = ArtCatalog.SizeOf(v.Arrival.Customer.ArtKey);
			var rect = new Rect2(v.Node.Position.X - size.X / 2f, v.Node.Position.Y - size.Y, size.X, size.Y).Grow(2);
			if (rect.HasPoint(point))
			{
				OpenOrder(v);
				return true;
			}
		}
		return false;
	}

	private void OpenOrder(Visit v)
	{
		if (v.State != VisitState.Waiting || Modal) return;
		// Only one conversation at a time: an unfinished order goes back to waiting, a served customer says goodbye.
		if (_dialogueOwner != null)
		{
			if (_dialogueOwner.State == VisitState.Served) BeginLeave(_dialogueOwner);
			else CloseDialogue();
		}
		v.State = VisitState.Ordering;
		v.OrderLine ??= ChatLines.OrderLine(v.Arrival.Customer, v.Arrival.Mood, v.Item, _rng);
		if (v.Ticket == null) AddTicket(v);
		_dialogueOwner = v;
		_dialogue.Show(v.Name, v.OrderLine);
		_dialogue.SetPatience(v.Patience.Remaining);
		_dialogue.SetButtons(true, false);
		AudioHooks.Instance?.PlaySfx(SfxId.Click);
	}

	/// <summary>X / cancel: an unfinished order goes back to waiting; a served customer leaves now. Public for tests.</summary>
	public void DismissDialogue()
	{
		var owner = _dialogueOwner;
		if (owner == null) return;
		if (owner.State == VisitState.Served) BeginLeave(owner); else CloseDialogue();
	}

	private void CloseDialogue()
	{
		var owner = _dialogueOwner;
		_dialogueOwner = null;
		_dialogue.Hide();
		_dialogue.SetButtons(false, false);
		if (owner is { State: VisitState.Ordering }) owner.State = VisitState.Waiting;
	}

	private void OnStartBrewing()
	{
		var v = _dialogueOwner;
		if (v == null || v.State != VisitState.Ordering) return;
		if (v.Item.Kind == ItemKind.Pastry && !_plan.TryTakePastry(v.Item.Id))
		{
			Walkout(v); // out of stock (the schedule never orders more than the stock, so this is a safety net)
			return;
		}
		// A pastry leaves the case now (stock and its quality record stay in step); a special is still bounded by stock (P9).
		double stockQuality = v.Item.Kind == ItemKind.Pastry ? _gs.PastryQuality.Take(v.Item.Id) : PastryStock.DefaultStockQuality;
		OrderRoute? route = UseStations ? OrderRouting.For(v.Item.Id, _plan.IsSpecial(v.Item.Id)) : null;

		_dialogueOwner = null;
		_dialogue.Hide();
		_dialogue.SetButtons(false, false);

		if (route == OrderRoute.FromStock)
		{
			// Walk-in pastry from the case: no minigame; the tip accuracy is the stock quality / 100 (GAME_RULES: supersedes 1.0).
			Serve(v, QualityMap.ToAccuracy(stockQuality), Stars.None);
			return;
		}

		v.State = VisitState.Brewing;
		_brewing = v;
		if (route != null) { StartSession(v, route.Value); return; }

		// BrewPanel is modal while brewing; we free it when it finishes. Add to the tree first, then Begin.
		_brew = GD.Load<PackedScene>("res://scenes/brew/BrewPanel.tscn").Instantiate<BrewPanel>();
		_brew.BrewFinished += accuracy => OnBrewFinished(v, accuracy);
		_ui.AddChild(_brew);
		_brew.Begin(v.Item, _plan.GrindQuality, _gs.Day);
	}

	/// <summary>Opens the station shell for a drink or a made-to-order pastry. The shell is a child of the UI layer like the old BrewPanel.</summary>
	private void StartSession(Visit v, OrderRoute route)
	{
		FreeClosedSession();
		_session = route == OrderRoute.CoffeeStations
			? StationSession.ForDrink(_gs, v.Item.Id, v.Name, _rng)
			: StationSession.ForPastryOrder(_gs, v.Item.Id, v.Name, _rng);
		_session.OrderFinished += outcome => OnSessionFinished(v, outcome);
		_session.Cancelled += () => OnSessionCancelled(v);
		_hint.MouseFilter = MouseFilterEnum.Ignore; // the day-1 hint bar sits under the shell and would swallow clicks (and the grind's hold) in its strip
		_ui.AddChild(_session); // _Ready builds the shell and its screens
		_session.SetPatience(v.Patience.Remaining);
	}

	private void OnSessionFinished(Visit v, OrderOutcome outcome)
	{
		if (v.State != VisitState.Brewing || _brewing != v) return;
		FreeBrew();
		Serve(v, outcome.Accuracy, outcome.Stars);
	}

	/// <summary>"Cancel order": the customer goes back to waiting with their ticket; a pastry taken for a special goes back in the case.</summary>
	private void OnSessionCancelled(Visit v)
	{
		if (v.State != VisitState.Brewing || _brewing != v) return;
		// Put the special's pastry back; if a leftover batch filled the case meanwhile, the lowest-quality unit makes room.
		if (v.Item.Kind == ItemKind.Pastry) StockPlanner.ReturnOne(_plan, _gs.PastryQuality, v.Item.Id);
		v.Ticket?.SetProgress(0);
		FreeBrew();
		v.State = VisitState.Waiting;
	}

	/// <summary>Hides the shell now and frees it at the start of the next Tick (freeing a node inside its own button signal is unsafe).</summary>
	private void CloseSession()
	{
		if (_session == null) return;
		FreeClosedSession();
		_session.Close();
		_hint.MouseFilter = MouseFilterEnum.Stop; // clicking the hint dismisses it again
		_sessionToFree = _session;
		_session = null;
	}

	private void FreeClosedSession()
	{
		if (_sessionToFree == null) return;
		if (IsInstanceValid(_sessionToFree))
		{
			_sessionToFree.GetParent()?.RemoveChild(_sessionToFree);
			_sessionToFree.Free();
		}
		_sessionToFree = null;
	}

	public override void _ExitTree()
	{
		CloseSession();
		FreeClosedSession();
	}

	private void OnBrewFinished(Visit v, double accuracy)
	{
		if (v.State != VisitState.Brewing) return;
		FreeBrew();
		Serve(v, accuracy);
	}

	private void FreeBrew()
	{
		_brewing = null;
		CloseSession();
		if (_brew != null && IsInstanceValid(_brew)) _brew.QueueFree();
		_brew = null;
	}

	private void Serve(Visit v, double accuracy, Stars stars = Stars.None)
	{
		var tip = TipCalculator.Calculate(v.Item, v.Patience.Remaining, accuracy, v.Arrival.Mood, _plan.IsSpecial(v.Item.Id));
		_gs.AddCoins(tip.Total);
		_summary.RecordServed(tip);
		AudioHooks.Instance?.PlaySfx(SfxId.CoinGain);
		// Three stars on a regular's order = +1 chat point (GAME_RULES "Regular bonus", P4). Every customer is a regular for now.
		bool friendBonus = FriendshipRule.EarnsChatPoint(stars, true);
		if (friendBonus) _gs.AddChatPoint(v.Arrival.Customer.Regular);

		v.State = VisitState.Served;
		v.Timer = LingerSeconds;
		v.Node.ShowPatience(false);
		v.Ticket?.SetProgress(1);
		RemoveTicket(v);

		_dialogueOwner = v;
		string thanks = ChatLines.ThanksLine(v.Arrival.Customer, v.Arrival.Mood, _rng);
		string starText = stars switch { Stars.None => "", Stars.One => ", 1 star", _ => $", {(int)stars} stars" };
		_dialogue.Show(v.Name, $"{thanks} (+{tip.Total} coins{starText}){(friendBonus ? " +1 friend point" : "")}");
		_dialogue.SetPatience(v.Patience.Remaining);
		_dialogue.SetButtons(false, true);
	}

	private void OnChat()
	{
		var v = _dialogueOwner;
		if (v == null || v.State != VisitState.Served || v.Chatted) return;
		v.Chatted = true;
		v.Timer = ChatLineSeconds;
		_gs.AddChatPoint(v.Arrival.Customer.Regular);
		_dialogue.Show(v.Name, ChatLines.SmallTalk(v.Arrival.Customer, v.Arrival.Mood, _rng));
		_dialogue.SetButtons(false, false); // once per visit; the line stays up (it has text, so the box stays visible)
	}

	// ---------------------------------------------------------------- tickets

	private void AddTicket(Visit v)
	{
		v.OrderNumber = ++_orderCounter;
		var ticket = GD.Load<PackedScene>("res://scenes/ui/OrderTicket.tscn").Instantiate<OrderTicket>();
		_ticketHost.AddChild(ticket);
		ticket.SetOrder(v.Item, v.Name, v.OrderNumber);
		ticket.SetProgress(0);
		v.Ticket = ticket;
		_tickets.Add(v);
		LayoutTickets();
	}

	private void RemoveTicket(Visit v)
	{
		if (v.Ticket == null) return;
		v.Ticket.QueueFree();
		v.Ticket = null;
		_tickets.Remove(v);
		LayoutTickets();
	}

	/// <summary>Tickets are placed by hand (a container would shrink them to zero width), side by side, whole pixels.</summary>
	private void LayoutTickets()
	{
		for (int i = 0; i < _tickets.Count && i < MaxTickets; i++)
			_tickets[i].Ticket.Position = new Vector2(i * (TicketWidth + TicketGap), 0);
	}

	// ---------------------------------------------------------------- keyboard focus

	private List<Visit> Waiting() => _visits.Where(v => v.State == VisitState.Waiting).OrderBy(v => v.Slot).ToList();

	private void UpdateFocus()
	{
		if (_focus == null || _focus.State != VisitState.Waiting)
		{
			_focus = null;
			foreach (var v in _visits) // leftmost waiting customer (lowest slot), without allocating
				if (v.State == VisitState.Waiting && (_focus == null || v.Slot < _focus.Slot)) _focus = v;
		}
		bool modal = Modal || _dialogueOwner != null;
		_marker.Visible = _focus != null && !modal;
		if (_marker.Visible)
		{
			var size = ArtCatalog.SizeOf(_focus.Arrival.Customer.ArtKey);
			_marker.Position = (_focus.Node.Position + new Vector2(0, -size.Y - 10)).Round();
		}
	}

	/// <summary>Moves the keyboard focus marker to the next/previous waiting customer (left to right by slot).</summary>
	public void MoveFocus(int direction)
	{
		var waiting = Waiting();
		if (waiting.Count == 0) return;
		int i = _focus == null ? -1 : waiting.IndexOf(_focus);
		_focus = waiting[((i + direction) % waiting.Count + waiting.Count) % waiting.Count];
		AudioHooks.Instance?.PlaySfx(SfxId.Click);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_finished || Modal || SceneRouter.Instance?.IsTransitioning == true) return;

		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
		{
			if (ClickAtGlobal(GetGlobalMousePosition())) GetViewport().SetInputAsHandled();
			return;
		}

		if (@event.IsActionPressed("ui_left") && _dialogueOwner == null) { MoveFocus(-1); GetViewport().SetInputAsHandled(); }
		else if (@event.IsActionPressed("ui_right") && _dialogueOwner == null) { MoveFocus(1); GetViewport().SetInputAsHandled(); }
		else if (@event.IsActionPressed("cancel") && _dialogueOwner != null)
		{
			DismissDialogue();
			GetViewport().SetInputAsHandled();
		}
		else if (@event.IsActionPressed("cancel") && _hint.Showing && !@event.IsEcho())
		{
			_hint.Dismiss(); // X / Esc with nothing else to cancel hides the hint
			GetViewport().SetInputAsHandled();
		}
		else if (@event.IsActionPressed("confirm") && !@event.IsEcho())
		{
			// Buttons in the dialogue box handle their own Enter/Z. We get here when nothing focusable is left.
			if (_dialogueOwner is { State: VisitState.Served } served) BeginLeave(served);
			else if (_dialogueOwner == null && _focus != null) OpenOrder(_focus);
			else ScreenKit.HandleConfirm(this, @event);
			GetViewport().SetInputAsHandled();
		}
	}

	// ---------------------------------------------------------------- end of day

	private void FinishDay()
	{
		_finished = true;
		_marker.Visible = false;
		_gs.SetClockRunning(false);
		// AdvanceDay() resets LastSummary, so the finished day's summary is stored and completed here, before it.
		_summary.NewUnlocksTomorrow.AddRange(Menu.All.Where(i => i.UnlockDay == _gs.Day + 1).Select(i => i.Id));
		_gs.LastSummary = _summary;
		NavigateHook(Screen.Close);
	}
}
