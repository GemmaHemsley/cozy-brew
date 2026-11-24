using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>What a <see cref="StationSession"/> is making.</summary>
public enum SessionKind
{
	/// <summary>A drink at the coffee bar (Espresso, Milk tabs).</summary>
	Drink,
	/// <summary>A pastry made to order (Mix, Oven, Top): today's special.</summary>
	PastryToOrder,
	/// <summary>A Prep batch of 4 (Mix, Oven): fills the pastry case.</summary>
	PrepBatch,
}

/// <summary>
/// One trip to the stations (WP-O). Builds a <see cref="StationShell"/> with the right screens for one order, wires the screens'
/// <c>Finished</c> events and the shared oven's <c>Pulled</c> event into a list of step results, and when every step is done computes
/// the OrderScore, stars and tip accuracy (<see cref="OrderEvaluator"/>) and raises <see cref="OrderFinished"/> after the player presses Serve.
///
/// Owner (CafeScreen or PrepScreen) creates it with one of the static factories, adds it to the tree, calls <see cref="Tick"/> every frame
/// (alerts, patience bar, tab bookkeeping) and ticks the shared day oven with <see cref="TickDayOven"/>. The shell ticks its own screens
/// from its _Process. The session never ticks the oven itself.
///
/// Godot notes: a Node is the plain scene-tree object without a screen position; this one only owns child nodes (the shell) and C#
/// events. _Ready runs once when the node first enters the tree (children exist by then); _ExitTree runs when it leaves, where we drop
/// event subscriptions on objects that outlive us (the day oven lives on GameState).
/// </summary>
public partial class StationSession : Node
{
	/// <summary>Text of the leave button on the Order tab (an order, or a Prep batch).</summary>
	public const string BackTextOrder = "Cancel order", BackTextBatch = "Leave";

	private static int _nextOrderId = 1;

	private GameState _gs;
	private Oven _oven;
	private Random _rng;
	private string _who;
	private bool _built;
	private readonly bool[] _alerts = new bool[StationShell.TabCount];
	private StationShell.Tab _lastTab = (StationShell.Tab)(-1);
	private bool _served;
	private bool _mixed;   // this session's batter has been queued for the oven
	private bool _bakePulled; // this session's own pastry has been pulled from the oven
	private static readonly StationShell.Tab[] AlertTabs = { StationShell.Tab.Milk, StationShell.Tab.Top };

	private CoffeeOrderRun _coffee;
	private BakeryOrderRun _bakery;
	private BatchBake _batch;
	private readonly List<StepResult> _results = new();
	private StepId[] _required = Array.Empty<StepId>();

	/// <summary>Raised once when the player presses Serve (or Done for a batch) after every step is finished.</summary>
	public event Action<OrderOutcome> OrderFinished;
	/// <summary>Raised when the player presses Cancel order / Leave. The owner closes the session.</summary>
	public event Action Cancelled;
	/// <summary>Raised when a batch pulled from the oven was put in the pastry case (Prep, or a leftover batch during the day).</summary>
	public event Action<ItemId, double, BatchStocking> BatchStocked;

	public SessionKind Kind { get; private set; }
	public ItemId Item { get; private set; }
	/// <summary>Links an oven slot back to this order. 0 means a Prep batch (the oven's own convention).</summary>
	public int OrderId { get; private set; }
	public StationShell Shell { get; private set; }
	public OrderTab Order { get; private set; }
	public PatienceStrip Patience { get; private set; }
	public EspressoStation Espresso { get; private set; }
	public MilkStation Milk { get; private set; }
	public MixStation Mix { get; private set; }
	public OvenStation OvenScreen { get; private set; }
	public TopStation Top { get; private set; }
	public CoffeeOrderRun CoffeeRun => _coffee;
	public BakeryOrderRun BakeryRun => _bakery;
	public BatchBake Batch => _batch;
	public IReadOnlyList<StepId> Required => _required;
	public IReadOnlyList<StepResult> Results => _results;
	public bool IsComplete { get; private set; }
	public OrderOutcome Outcome { get; private set; }
	public bool OnOvenTab => Shell != null && Shell.Current == StationShell.Tab.Oven;
	public bool Served => _served;
	/// <summary>True for a made-to-order pastry whose batter is mixed but not yet pulled: the oven runs 4x and the customer's patience waits (P9).</summary>
	public bool WaitingOnBake => Kind == SessionKind.PastryToOrder && _mixed && !_bakePulled && !_closed;
	private bool _closed;

	// ---------------------------------------------------------------- factories

	public static StationSession ForDrink(GameState gs, ItemId drink, string customerName, Random rng) =>
		new() { _gs = gs, Kind = SessionKind.Drink, Item = drink, _who = customerName, OrderId = _nextOrderId++, _rng = rng ?? new Random() };

	public static StationSession ForPastryOrder(GameState gs, ItemId pastry, string customerName, Random rng) =>
		new() { _gs = gs, Kind = SessionKind.PastryToOrder, Item = pastry, _who = customerName, OrderId = _nextOrderId++, _rng = rng ?? new Random() };

	public static StationSession ForBatch(GameState gs, ItemId pastry, Random rng) =>
		new() { _gs = gs, Kind = SessionKind.PrepBatch, Item = pastry, _who = "Batch", OrderId = 0, _rng = rng ?? new Random() };

	/// <summary>
	/// The one place the shared day oven is ticked: applies Relaxed (pause off the Oven tab) and the Prep 4x speed, then ticks.
	/// <paramref name="active"/> is the open session, or null when no shell is open.
	/// </summary>
	public static void TickDayOven(GameState gs, StationSession active, double dt, bool prep)
	{
		var oven = gs.DayOven;
		if (oven == null) return;
		OvenPolicy.Apply(oven, gs.RelaxedMode, active != null && active.OnOvenTab, prep, active != null && active.WaitingOnBake);
		oven.Tick(dt);
	}

	// ---------------------------------------------------------------- build

	public override void _Ready()
	{
		if (_built) return;
		_built = true;
		_oven = _gs.DayOven;
		var difficulty = _gs.CurrentDifficulty();

		Shell = ResourceLoader.Load<PackedScene>("res://scenes/stations/StationShell.tscn").Instantiate<StationShell>();
		// The shell root defaults to MouseFilter.Stop, which would swallow the left click before the screens' _UnhandledInput sees it
		// (station_hold includes the left mouse button). Ignore lets clicks through; buttons and tab buttons still take theirs.
		Shell.MouseFilter = Control.MouseFilterEnum.Ignore;
		AddChild(Shell);

		Order = new OrderTab();
		Shell.AddScreen(StationShell.Tab.Order, Order);
		Order.ServePressed += Serve;
		Order.BackPressed += () => Cancelled?.Invoke();

		switch (Kind)
		{
			case SessionKind.Drink: BuildDrink(difficulty); break;
			case SessionKind.PastryToOrder: BuildBakery(difficulty); break;
			default: BuildBatch(difficulty); break;
		}

		// The oven tab is always there (a leftover batch can be pulled during any order).
		OvenScreen = Load<OvenStation>("res://scenes/stations/bakery/OvenStation.tscn");
		Shell.AddScreen(StationShell.Tab.Oven, OvenScreen);
		OvenScreen.Setup(_oven);
		_oven.Pulled -= OnPulled;
		_oven.Pulled += OnPulled;

		Patience = new PatienceStrip { Visible = Kind != SessionKind.PrepBatch };
		Shell.AddChild(Patience);

		var item = Menu.Get(Item);
		string line1 = Kind == SessionKind.PrepBatch ? $"Batch x{BatchBake.BatchSize}" : TicketText.NameShort(_who);
		string line2 = TicketText.ItemShort(Item);
		Shell.Ticket.Set("", item.ArtKey, line1, line2);

		Order.Begin(OrderTitle(), _required, Kind == SessionKind.PrepBatch ? "Done" : "Serve", Kind == SessionKind.PrepBatch ? BackTextBatch : BackTextOrder);

		// Tabs: only the ones this order needs (plus Order and Oven).
		bool drink = Kind == SessionKind.Drink;
		bool bakery = !drink;
		Shell.Tabs.SetEnabled(StationShell.Tab.Espresso, drink && Espresso.HasWork);
		Shell.Tabs.SetEnabled(StationShell.Tab.Milk, drink && Milk.HasWork);
		Shell.Tabs.SetEnabled(StationShell.Tab.Mix, bakery);
		Shell.Tabs.SetEnabled(StationShell.Tab.Top, false); // opens after the bake is pulled (PastryToOrder only)
		var first = drink ? (Espresso.HasWork ? StationShell.Tab.Espresso : StationShell.Tab.Milk) : StationShell.Tab.Mix;
		Shell.SelectTab(first);
		Tick(0);
	}

	private static T Load<T>(string scene) where T : Node => ResourceLoader.Load<PackedScene>(scene).Instantiate<T>();

	private string OrderTitle() => Kind switch
	{
		SessionKind.PrepBatch => $"Bake {Menu.Get(Item).Name} x{BatchBake.BatchSize}",
		_ => $"{Menu.Get(Item).Name} for {_who}",
	};

	private void BuildDrink(Difficulty d)
	{
		int maxHearts = Enum.GetValues<RegularId>().Max(_gs.GetHearts);
		_coffee = new CoffeeOrderRun(Item, d, _rng, false, PourUnlocks.BestPattern(maxHearts));
		_required = _coffee.Steps.ToArray();
		Espresso = Load<EspressoStation>("res://scenes/stations/coffee/EspressoStation.tscn");
		Milk = Load<MilkStation>("res://scenes/stations/coffee/MilkStation.tscn");
		Shell.AddScreen(StationShell.Tab.Espresso, Espresso);
		Shell.AddScreen(StationShell.Tab.Milk, Milk);
		Espresso.Setup(_coffee);   // both screens share the one run; each ignores the steps it does not own
		Milk.Setup(_coffee);
		Espresso.Finished += scores => OnCoffeeFinished(scores, StationShell.Tab.Milk);
		Milk.Finished += scores => OnCoffeeFinished(scores, null);
	}

	private void BuildBakery(Difficulty d)
	{
		_bakery = new BakeryOrderRun(Item, d, _rng);
		_required = _bakery.Steps.ToArray();
		AddMixTop(_bakery.Mix);
		Top = Load<TopStation>("res://scenes/stations/bakery/TopStation.tscn");
		Shell.AddScreen(StationShell.Tab.Top, Top);
		Top.Setup(_bakery.Topping, Item);
		Top.Finished += OnBakeryFinished;
	}

	private void BuildBatch(Difficulty d)
	{
		_batch = new BatchBake(Item, d, _rng);
		_required = new[] { StepId.Mix, StepId.Bake };
		AddMixTop(_batch.Mix);
	}

	private void AddMixTop(MixModel model)
	{
		Mix = Load<MixStation>("res://scenes/stations/bakery/MixStation.tscn");
		Shell.AddScreen(StationShell.Tab.Mix, Mix);
		Mix.Setup(model);
		Mix.Mixed += OnMixed;
		Mix.Finished += OnBakeryFinished;
	}

	public override void _ExitTree()
	{
		if (_oven != null) _oven.Pulled -= OnPulled; // the day oven outlives this session
	}

	// ---------------------------------------------------------------- per frame

	/// <summary>Call every frame (CafeScreen/PrepScreen do): alert dots, Order-tab HUD when it becomes current.</summary>
	public void Tick(double dt)
	{
		if (Shell == null) return;
		var current = Shell.Current;
		if (current != _lastTab)
		{
			_lastTab = current;
			_alerts[(int)current] = false;
			if (current == StationShell.Tab.Order) RefreshOrderHud();
		}
		Shell.Tabs.SetAlert(StationShell.Tab.Oven, current != StationShell.Tab.Oven && (_alerts[(int)StationShell.Tab.Oven] || _oven.AnyAlmostDone));
		foreach (var tab in AlertTabs)
			Shell.Tabs.SetAlert(tab, _alerts[(int)tab] && current != tab && Shell.Tabs.IsEnabled(tab));
	}

	/// <summary>The customer's patience 0..1, shown as a thin bar on every tab.</summary>
	public void SetPatience(double remaining) => Patience?.SetValue(remaining);

	private void RefreshOrderHud()
	{
		int done = _results.Count;
		Shell.Steps.Set(_required.Select(s => s.ToString()).ToList(), done);
		string sentence = IsComplete ? (Kind == SessionKind.PrepBatch ? "The batch is in the case. Press Done." : "All steps done. Press Serve.")
			: Kind == SessionKind.Drink ? "Work through the tabs, then come back to serve."
			: Kind == SessionKind.PrepBatch ? "Mix the batter, bake it in the Oven tab, then pull it out."
			: "Mix, bake in the Oven tab, then top it, then serve.";
		Shell.Instructions.Set(IsComplete ? "Done" : "Order", sentence, new[] { "Q/E" });
	}

	// ---------------------------------------------------------------- results

	private void OnCoffeeFinished(IReadOnlyList<StationStepScore> scores, StationShell.Tab? next)
	{
		foreach (var s in scores) Record(OrderEvaluator.ToResult(s.Step, s.Score));
		if (!IsComplete && next is { } tab && Shell.Tabs.IsEnabled(tab)) _alerts[(int)tab] = true; // the drink continues on the next screen
		CheckComplete();
	}

	private void OnMixed(ItemId pastry, double quality)
	{
		// The player drags the batter into a slot on the Oven tab (no auto insert): queue it with this order's id and alert the tab.
		_oven.Enqueue(pastry, quality, OrderId);
		_mixed = true;
		_alerts[(int)StationShell.Tab.Oven] = true;
	}

	private void OnBakeryFinished(IReadOnlyList<StationStepScore> scores)
	{
		foreach (var s in scores)
		{
			var r = OrderEvaluator.ToResult(s.Step, s.Score);
			if (r.Step == StepId.Mix) { _bakery?.Submit(r); _batch?.SubmitMix(r); }
			else if (r.Step == StepId.Top) _bakery?.Submit(r);
			Record(r);
		}
		CheckComplete();
	}

	/// <summary>The oven's Pulled event: bake results come from here, never from OvenStation.Finished (it is never raised).</summary>
	private void OnPulled(BakeSlot slot, StepResult result)
	{
		if (slot.OrderId == 0)
		{
			// A Prep batch (this session's or a leftover one): into the case with its quality.
			double quality = BatchQuality.Of(slot.Quality, result.Score);
			var stocking = StockPlanner.ApplyBatch(_gs.Plan, _gs.PastryQuality, slot.Pastry, BatchBake.BatchSize, quality);
			bool mine = Kind == SessionKind.PrepBatch && slot.Pastry == Item && _mixed && !IsComplete; // a leftover batch of another pastry is not this session's bake
			if (mine) _batch.SubmitBake(result);
			BatchStocked?.Invoke(slot.Pastry, quality, stocking);
			if (mine) { Record(result); CheckComplete(); }
		}
		else if (slot.OrderId == OrderId && Kind == SessionKind.PastryToOrder)
		{
			_bakePulled = true;
			_bakery.Submit(result);
			Record(result);
			Shell.Tabs.SetEnabled(StationShell.Tab.Top, true);
			_alerts[(int)StationShell.Tab.Top] = true;
			CheckComplete();
		}
		// else: a pastry of an order that was cancelled or served elsewhere; it simply comes out of the oven.
	}

	private void Record(StepResult r)
	{
		if (Array.IndexOf(_required, r.Step) < 0 || _results.Any(x => x.Step == r.Step)) return;
		_results.Add(r);
		Order.SetStepScore(r.Step, r.Score);
	}

	private void CheckComplete()
	{
		if (IsComplete || _results.Count != _required.Length) return;
		Outcome = OrderEvaluator.Evaluate(_required, _results);
		IsComplete = true;
		string stars = Outcome.Stars == Stars.None ? "no stars" : Outcome.Stars == Stars.One ? "1 star" : $"{(int)Outcome.Stars} stars";
		Order.ShowResult(Kind == SessionKind.PrepBatch ? $"Batch quality {(int)Math.Round(Outcome.Score)}" : $"Score {(int)Math.Round(Outcome.Score)}: {stars}");
		Shell.SelectTab(StationShell.Tab.Order);
		_lastTab = (StationShell.Tab)(-1); // force the HUD refresh in the next Tick
		RefreshOrderHud();
	}

	/// <summary>Serve (or Done): raises <see cref="OrderFinished"/> once, if every step is finished.</summary>
	public void Serve()
	{
		if (!IsComplete || _served) return;
		_served = true;
		Order.Lock();
		OrderFinished?.Invoke(Outcome);
	}

	/// <summary>Test hook: what pressing Cancel order does.</summary>
	public void Cancel() => Cancelled?.Invoke();

	/// <summary>Stops everything and hides the shell; the owner frees the node later (never inside one of its own signals).</summary>
	public void Close()
	{
		_closed = true;
		if (_oven != null) _oven.Pulled -= OnPulled;
		ProcessMode = ProcessModeEnum.Disabled;
		if (Shell != null) Shell.Visible = false;
	}
}
