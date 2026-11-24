using Godot;

/// <summary>
/// The frame every station screen lives in (320x180 base): a background slot, a screen slot, and the HUD from the design mockups
/// (ticket top-left, step tracker top-right, instruction strip and tabs along the bottom).
///
/// Screens (Espresso, Milk, Mix, Oven, Top) are Controls implementing <see cref="IStationScreen"/>. All of them stay alive in the
/// screen slot; only the current tab's is visible, but every screen is ticked every frame so background work (an oven baking)
/// keeps going. The Order tab has no station screen: WP-O puts its own panel in that slot.
///
/// Godot notes: _Process(delta) is called once per frame while the node is in the tree; Control.Size/Position are in the parent's
/// pixels (the whole game renders at 320x180 and the project's viewport stretch scales that by a whole number, so every position here
/// is a whole pixel and textures use Nearest filtering).
/// </summary>
public partial class StationShell : Control
{
	public enum Tab { Order, Espresso, Milk, Mix, Oven, Top }
	public const int TabCount = 6;
	public const int BaseWidth = 320;
	public const int BaseHeight = 180;

	private static bool _artRegistered;

	private readonly IStationScreen[] _screens = new IStationScreen[TabCount];
	private readonly Control[] _slots = new Control[TabCount];
	private readonly TextureRect _background = new() { MouseFilter = MouseFilterEnum.Ignore, StretchMode = TextureRect.StretchModeEnum.KeepCentered };
	private readonly ColorRect _orderBackground = new() { Color = Palette.Latte, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _screenSlot = new() { MouseFilter = MouseFilterEnum.Ignore };

	public TicketPanel Ticket { get; } = new();
	public StepTracker Steps { get; } = new();
	public InstructionPanel Instructions { get; } = new();
	public TabsBar Tabs { get; } = new();
	public Tab Current { get; private set; } = Tab.Order;
	/// <summary>Holds one child Control per tab that has a screen (parent of every screen).</summary>
	public Control ScreenSlot => _screenSlot;
	public TextureRect Background => _background;

	/// <summary>Largest whole-number scale at which a 320x180 frame fits in the given pixel area (never below 1).</summary>
	public static int IntegerScaleFor(Vector2 available) =>
		Mathf.Max(1, Mathf.Min(Mathf.FloorToInt(available.X / BaseWidth), Mathf.FloorToInt(available.Y / BaseHeight)));

	/// <summary>Where the instruction strip sits on a tab (1x pixels). Mix gets a one-row strip so the stir meter (y132..144) stays visible.</summary>
	public static Rect2I InstructionsRectFor(Tab tab) => tab == Tab.Mix ? new Rect2I(2, 146, BaseWidth - 4, 18) : new Rect2I(2, 119, BaseWidth - 4, 45);

	/// <summary>Largest ticket rectangle (x2,y2, 84x32) and tracker height (12) the HUD uses; kept clear of every layout part.</summary>
	public const int TicketMaxWidth = 84, TicketMaxHeight = 32, TrackerMaxHeight = 12;

	/// <summary>Background art key for a tab (null for Order, which gets a flat colour).</summary>
	public static string BackgroundKeyFor(Tab tab) => tab switch
	{
		Tab.Espresso => StationArtKeys.StationBgEspresso,
		Tab.Milk => StationArtKeys.StationBgMilk,
		Tab.Mix => StationArtKeys.StationBgMix,
		Tab.Oven => StationArtKeys.StationBgOven,
		Tab.Top => StationArtKeys.StationBgTop,
		_ => null,
	};

	public StationShell()
	{
		if (!_artRegistered)
		{
			StationArt.RegisterAll();
			_artRegistered = true;
		}
		CustomMinimumSize = new Vector2(BaseWidth, BaseHeight);
		Size = new Vector2(BaseWidth, BaseHeight);
		TextureFilter = TextureFilterEnum.Nearest;
		ClipContents = true;

		_orderBackground.SetAnchorsPreset(LayoutPreset.FullRect);
		_background.SetAnchorsPreset(LayoutPreset.FullRect);
		_screenSlot.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_orderBackground);
		AddChild(_background);
		AddChild(_screenSlot);
		for (int i = 0; i < TabCount; i++)
		{
			var slot = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
			slot.SetAnchorsPreset(LayoutPreset.FullRect);
			_screenSlot.AddChild(slot);
			_slots[i] = slot;
		}

		// HUD on top of the screens. Whole-pixel positions on the 320x180 base.
		Ticket.Position = new Vector2(2, 2);
		AddChild(Ticket);
		Steps.Position = new Vector2(BaseWidth - 2, 2);
		Steps.Resized += () => Steps.Position = new Vector2(BaseWidth - 2 - Steps.Size.X, 2); // keep it right-aligned as it grows
		AddChild(Steps);
		AddChild(Instructions);
		Tabs.Position = new Vector2(2, 164);
		Tabs.CustomMinimumSize = new Vector2(BaseWidth - 4, 14);
		Tabs.Size = new Vector2(BaseWidth - 4, 14);
		AddChild(Tabs);

		ShowTab(Tab.Order);
	}

	// _EnterTree/_ExitTree are a symmetric pair (they run each time the node enters or leaves the tree), so a shell that is
	// removed and re-added stays connected. -= before += keeps a double enter from subscribing twice.
	public override void _EnterTree()
	{
		Tabs.TabPressed -= OnTabPressed;
		Tabs.TabPressed += OnTabPressed;
	}

	public override void _ExitTree()
	{
		// Disconnect so a freed shell never receives a late signal.
		Tabs.TabPressed -= OnTabPressed;
	}

	private void OnTabPressed(int tab) => SelectTab((Tab)tab);

	/// <summary>The screen on a tab, or null (Order, or nothing added yet).</summary>
	public IStationScreen ScreenOf(Tab tab) => InRange(tab) ? _screens[(int)tab] : null;

	/// <summary>
	/// Puts a screen in the tab's slot and calls its Bind. Station tabs need an <see cref="IStationScreen"/>;
	/// the Order tab accepts any Control (WP-O's order panel), and Bind is called only if it implements the interface.
	/// </summary>
	public void AddScreen(Tab tab, Control screen)
	{
		if (!InRange(tab)) throw new System.ArgumentOutOfRangeException(nameof(tab));
		if (screen == null) throw new System.ArgumentNullException(nameof(screen), $"AddScreen: screen for tab {tab} must not be null.");
		if (screen is not IStationScreen station && tab != Tab.Order)
			throw new System.ArgumentException($"{screen.GetType().Name} must implement IStationScreen to be added to tab {tab}.", nameof(screen));
		if (_slots[(int)tab].GetChildCount() > 0)
			throw new System.InvalidOperationException($"Tab {tab} already has a screen.");
		_slots[(int)tab].AddChild(screen);
		screen.SetAnchorsPreset(LayoutPreset.FullRect);
		_screens[(int)tab] = screen as IStationScreen;
		(screen as IStationScreen)?.Bind(this);
	}

	/// <summary>Switch tabs: the old screen's Exit runs first, then the new screen's Enter. Invalid tab = no-op.</summary>
	public void SelectTab(Tab tab)
	{
		if (!InRange(tab)) return;
		if (tab != Current)
		{
			_screens[(int)Current]?.Exit();
			Current = tab;
			_screens[(int)Current]?.Enter();
		}
		ShowTab(tab);
	}

	/// <summary>Next / previous enabled tab, wrapping. Used by the Q/E input actions.</summary>
	public void CycleTab(int direction)
	{
		for (int step = 1; step <= TabCount; step++)
		{
			var candidate = (Tab)(((int)Current + direction * step % TabCount + TabCount) % TabCount);
			if (Tabs.IsEnabled(candidate))
			{
				SelectTab(candidate);
				return;
			}
		}
	}

	public override void _Process(double delta)
	{
		for (int i = 0; i < TabCount; i++)
			_screens[i]?.Tick(delta);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("station_tab_next")) { CycleTab(1); AcceptEvent(); }
		else if (@event.IsActionPressed("station_tab_prev")) { CycleTab(-1); AcceptEvent(); }
	}

	private void ShowTab(Tab tab)
	{
		for (int i = 0; i < TabCount; i++)
			_slots[i].Visible = i == (int)tab;
		string key = BackgroundKeyFor(tab);
		_background.Texture = key == null ? null : ArtCatalog.Get(key);
		_background.Visible = key != null;
		_orderBackground.Visible = key == null;
		Tabs.SetSelected(tab);
		var rect = InstructionsRectFor(tab);
		Instructions.SetCompact(tab == Tab.Mix);
		Instructions.CustomMinimumSize = new Vector2(rect.Size.X, rect.Size.Y);
		Instructions.Position = new Vector2(rect.Position.X, rect.Position.Y);
		Instructions.Size = new Vector2(rect.Size.X, rect.Size.Y);
	}

	private static bool InRange(Tab tab) => (int)tab >= 0 && (int)tab < TabCount;
}
