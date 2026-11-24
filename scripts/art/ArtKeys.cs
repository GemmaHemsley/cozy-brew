using System.Collections.Generic;

/// <summary>
/// String keys for <see cref="ArtCatalog"/>. Each key is the PNG's file name without ".png",
/// so a typo is a compile error instead of a runtime surprise.
/// </summary>
public static class ArtKeys
{
	// Characters
	public const string BaristaIdle = "barista_idle";
	public const string BaristaBob = "barista_bob";
	public const string BaristaBlink = "barista_blink";
	public const string CatIdle = "cat_idle";
	public const string CatBlink = "cat_blink";
	public const string CustBeanie = "cust_beanie";
	public const string CustDusk = "cust_dusk";
	public const string CustFox = "cust_fox";
	public const string CustRose = "cust_rose";
	public const string CustSage = "cust_sage";

	// Menu items
	public const string Latte = "latte";
	public const string Espresso = "espresso";
	public const string Matcha = "matcha";
	public const string Cocoa = "cocoa";
	public const string IcedCoffee = "iced_coffee";
	public const string Croissant = "croissant";
	public const string Muffin = "muffin";
	public const string Cookie = "cookie";
	public const string Cake = "cake";

	// Tiles
	public const string FloorWood = "floor_wood";
	public const string FloorChecker = "floor_checker";
	public const string Wallpaper = "wallpaper";
	public const string Wainscot = "wainscot";
	public const string Brick = "brick";
	public const string CounterTop = "counter_top";
	public const string CounterFront = "counter_front";

	// Props
	public const string EspressoMachine = "espresso_machine";
	public const string Window = "window";
	public const string Chalkboard = "chalkboard";
	public const string Shelf = "shelf";
	public const string Plant = "plant";
	public const string Table = "table";
	public const string Chair = "chair";
	public const string Lamp = "lamp";

	// Icons
	public const string IconCoin = "icon_coin";
	public const string IconHeart = "icon_heart";
	public const string IconStar = "icon_star";
	public const string IconClock = "icon_clock";

	// UI 9-slice sources
	public const string UiPanel = "ui_panel";
	public const string UiButton = "ui_button";
	public const string UiButtonPressed = "ui_button_pressed";
}

/// <summary>
/// Phase 2 (stations): keys for art/stations/. A separate class on purpose: FoundationSmoke checks that every
/// <see cref="ArtKeys"/> constant is registered with ArtCatalog at its manifest size, and station art is registered
/// later by WP-L (StationArt.RegisterAll) from <see cref="Assets"/>. Keys are file stems.
/// </summary>
public static class StationArtKeys
{
	// WP-L registers every Assets entry with ArtCatalog.Register at startup (ArtEntry file = path relative to res://art/).

	// bar_tools
	public const string BarBeans = "bar_tools__beans";
	public const string BarBubbleLevel = "bar_tools__bubble_level";
	public const string BarGrinder = "bar_tools__grinder";
	public const string BarPortafilter = "bar_tools__portafilter";
	public const string BarPortafilterFull = "bar_tools__portafilter_full";
	public const string BarTamper = "bar_tools__tamper";

	// basket
	public const string BasketChannel = "basket__channel";
	public const string BasketEmpty = "basket__empty";
	public const string BasketLoose = "basket__loose";
	public const string BasketSpent = "basket__spent";
	public const string BasketTamped = "basket__tamped";
	public const string BasketUneven = "basket__uneven";

	// bowl
	public const string BowlDry = "bowl__dry";
	public const string BowlEmpty = "bowl__empty";
	public const string BowlSmooth = "bowl__smooth";
	public const string BowlStreaky = "bowl__streaky";
	public const string BowlTough = "bowl__tough";

	// cup_side
	public const string CupFill0 = "cup_side__fill_0";
	public const string CupFill1 = "cup_side__fill_1";
	public const string CupFill2 = "cup_side__fill_2";
	public const string CupFill3 = "cup_side__fill_3";
	public const string CupFill4 = "cup_side__fill_4";

	// hero_muffin
	public const string HeroMuffinDrizzled = "hero_muffin__drizzled";
	public const string HeroMuffinPath = "hero_muffin__path";

	// ingredients
	public const string IngredientBerries = "ingredients__berries";
	public const string IngredientButter = "ingredients__butter";
	public const string IngredientChoc = "ingredients__choc";
	public const string IngredientCinnamon = "ingredients__cinnamon";
	public const string IngredientEgg = "ingredients__egg";
	public const string IngredientFlour = "ingredients__flour";
	public const string IngredientHoney = "ingredients__honey";
	public const string IngredientMilk = "ingredients__milk";
	public const string IngredientSugar = "ingredients__sugar";

	// latte_art
	public const string LatteArtBlob = "latte_art__blob";
	public const string LatteArtCrema = "latte_art__crema";
	public const string LatteArtHeart = "latte_art__heart";
	public const string LatteArtNone = "latte_art__none";
	public const string LatteArtRosetta = "latte_art__rosetta";
	public const string LatteArtTulip = "latte_art__tulip";

	// meters
	public const string MeterBar = "meters__meter_bar";
	public const string Thermometer = "meters__thermometer";
	public const string MeterTimerQuarter = "meters__timer_25";
	public const string MeterTimerBurnt = "meters__timer_burnt";
	public const string MeterTimerGolden = "meters__timer_golden";

	// pastries
	public const string PastryCakeBurnt = "pastries__cake_burnt";
	public const string PastryCakeGolden = "pastries__cake_golden";
	public const string PastryCakeRaw = "pastries__cake_raw";
	public const string PastryCakeTopped = "pastries__cake_topped";
	public const string PastryCakeUnder = "pastries__cake_under";
	public const string PastryCookieBurnt = "pastries__cookie_burnt";
	public const string PastryCookieGolden = "pastries__cookie_golden";
	public const string PastryCookieRaw = "pastries__cookie_raw";
	public const string PastryCookieTopped = "pastries__cookie_topped";
	public const string PastryCookieUnder = "pastries__cookie_under";
	public const string PastryCroissantBurnt = "pastries__croissant_burnt";
	public const string PastryCroissantGolden = "pastries__croissant_golden";
	public const string PastryCroissantRaw = "pastries__croissant_raw";
	public const string PastryCroissantTopped = "pastries__croissant_topped";
	public const string PastryCroissantUnder = "pastries__croissant_under";
	public const string PastryMuffinBurnt = "pastries__muffin_burnt";
	public const string PastryMuffinGolden = "pastries__muffin_golden";
	public const string PastryMuffinRaw = "pastries__muffin_raw";
	public const string PastryMuffinTopped = "pastries__muffin_topped";
	public const string PastryMuffinUnder = "pastries__muffin_under";

	// pitcher
	public const string PitcherBubbly = "pitcher__bubbly";
	public const string PitcherCold = "pitcher__cold";
	public const string PitcherScald = "pitcher__scald";
	public const string PitcherSilky = "pitcher__silky";
	public const string PitcherSteam = "pitcher__steam";

	// stream
	public const string StreamBlonde0 = "stream__blonde_0";
	public const string StreamBlonde1 = "stream__blonde_1";
	public const string StreamBlonde2 = "stream__blonde_2";
	public const string StreamBlonde3 = "stream__blonde_3";
	public const string StreamDark0 = "stream__dark_0";
	public const string StreamDark1 = "stream__dark_1";
	public const string StreamDark2 = "stream__dark_2";
	public const string StreamDark3 = "stream__dark_3";
	public const string StreamTiger0 = "stream__tiger_0";
	public const string StreamTiger1 = "stream__tiger_1";
	public const string StreamTiger2 = "stream__tiger_2";
	public const string StreamTiger3 = "stream__tiger_3";

	// top_tools
	public const string TopToolBerries = "top_tools__berries";
	public const string TopToolIcing = "top_tools__icing";
	public const string TopToolSifter = "top_tools__sifter";
	public const string TopToolSprinkles = "top_tools__sprinkles";
	public const string TopToolStreusel = "top_tools__streusel";
	public const string TopToolTray = "top_tools__tray";
	public const string TopToolWhisk = "top_tools__whisk";

	// screens
	public const string StationBgEspresso = "station_bg_espresso";
	public const string StationBgMilk = "station_bg_milk";
	public const string StationBgMix = "station_bg_mix";
	public const string StationBgOven = "station_bg_oven";
	public const string StationBgTop = "station_bg_top";

	// Art the phase-2 prompts assume but the pack does not contain yet (see docs/reports/WP-H.md):
	// (hero_muffin__plain, pitcher_shell_56x72, cup_top_r34__crema, pour_pitcher, basket_r30__*, tamper_top_r23 and layout.json are all missing.)

	/// <summary>Pitcher interior rectangle (x, y, w, h) and wand x for the 56x72 pitcher shell. The shipped pitcher__*.png sprites are 42x48, so these only apply once a 56x72 shell exists.</summary>
	public const int PitcherShellWidth = 56;
	public const int PitcherShellHeight = 72;
	public const int PitcherInteriorX = 5, PitcherInteriorY = 12, PitcherInteriorW = 50, PitcherInteriorH = 68;
	public const int PitcherWandX = 9;

	/// <summary>Path (relative to res://art/) and native pixel size of one station sprite or screen background.</summary>
	public readonly record struct StationAsset(string Path, int Width, int Height);

	/// <summary>Every station key to its file. Godot-free so tests can check the files exist.</summary>
	public static IReadOnlyDictionary<string, StationAsset> Assets { get; } = new Dictionary<string, StationAsset>
	{
		[BarBeans] = new StationAsset("stations/1x/bar_tools__beans.png", 12, 12),
		[BarBubbleLevel] = new StationAsset("stations/1x/bar_tools__bubble_level.png", 20, 20),
		[BarGrinder] = new StationAsset("stations/1x/bar_tools__grinder.png", 30, 50),
		[BarPortafilter] = new StationAsset("stations/1x/bar_tools__portafilter.png", 36, 12),
		[BarPortafilterFull] = new StationAsset("stations/1x/bar_tools__portafilter_full.png", 36, 12),
		[BarTamper] = new StationAsset("stations/1x/bar_tools__tamper.png", 14, 22),
		[BasketChannel] = new StationAsset("stations/1x/basket__channel.png", 40, 40),
		[BasketEmpty] = new StationAsset("stations/1x/basket__empty.png", 40, 40),
		[BasketLoose] = new StationAsset("stations/1x/basket__loose.png", 40, 40),
		[BasketSpent] = new StationAsset("stations/1x/basket__spent.png", 40, 40),
		[BasketTamped] = new StationAsset("stations/1x/basket__tamped.png", 40, 40),
		[BasketUneven] = new StationAsset("stations/1x/basket__uneven.png", 40, 40),
		[BowlDry] = new StationAsset("stations/1x/bowl__dry.png", 42, 28),
		[BowlEmpty] = new StationAsset("stations/1x/bowl__empty.png", 42, 28),
		[BowlSmooth] = new StationAsset("stations/1x/bowl__smooth.png", 42, 28),
		[BowlStreaky] = new StationAsset("stations/1x/bowl__streaky.png", 42, 28),
		[BowlTough] = new StationAsset("stations/1x/bowl__tough.png", 42, 28),
		[CupFill0] = new StationAsset("stations/1x/cup_side__fill_0.png", 22, 18),
		[CupFill1] = new StationAsset("stations/1x/cup_side__fill_1.png", 22, 18),
		[CupFill2] = new StationAsset("stations/1x/cup_side__fill_2.png", 22, 18),
		[CupFill3] = new StationAsset("stations/1x/cup_side__fill_3.png", 22, 18),
		[CupFill4] = new StationAsset("stations/1x/cup_side__fill_4.png", 22, 18),
		[HeroMuffinDrizzled] = new StationAsset("stations/1x/hero_muffin__drizzled.png", 70, 66),
		[HeroMuffinPath] = new StationAsset("stations/1x/hero_muffin__path.png", 70, 66),
		[IngredientBerries] = new StationAsset("stations/1x/ingredients__berries.png", 14, 14),
		[IngredientButter] = new StationAsset("stations/1x/ingredients__butter.png", 14, 14),
		[IngredientChoc] = new StationAsset("stations/1x/ingredients__choc.png", 14, 14),
		[IngredientCinnamon] = new StationAsset("stations/1x/ingredients__cinnamon.png", 14, 14),
		[IngredientEgg] = new StationAsset("stations/1x/ingredients__egg.png", 14, 14),
		[IngredientFlour] = new StationAsset("stations/1x/ingredients__flour.png", 14, 14),
		[IngredientHoney] = new StationAsset("stations/1x/ingredients__honey.png", 14, 14),
		[IngredientMilk] = new StationAsset("stations/1x/ingredients__milk.png", 14, 14),
		[IngredientSugar] = new StationAsset("stations/1x/ingredients__sugar.png", 14, 14),
		[LatteArtBlob] = new StationAsset("stations/1x/latte_art__blob.png", 38, 38),
		[LatteArtCrema] = new StationAsset("stations/1x/latte_art__crema.png", 38, 38),
		[LatteArtHeart] = new StationAsset("stations/1x/latte_art__heart.png", 38, 38),
		[LatteArtNone] = new StationAsset("stations/1x/latte_art__none.png", 38, 38),
		[LatteArtRosetta] = new StationAsset("stations/1x/latte_art__rosetta.png", 38, 38),
		[LatteArtTulip] = new StationAsset("stations/1x/latte_art__tulip.png", 38, 38),
		[MeterBar] = new StationAsset("stations/1x/meters__meter_bar.png", 64, 12),
		[Thermometer] = new StationAsset("stations/1x/meters__thermometer.png", 14, 68),
		[MeterTimerQuarter] = new StationAsset("stations/1x/meters__timer_25%.png", 24, 24),
		[MeterTimerBurnt] = new StationAsset("stations/1x/meters__timer_burnt.png", 24, 24),
		[MeterTimerGolden] = new StationAsset("stations/1x/meters__timer_golden.png", 24, 24),
		[PastryCakeBurnt] = new StationAsset("stations/1x/pastries__cake_burnt.png", 18, 16),
		[PastryCakeGolden] = new StationAsset("stations/1x/pastries__cake_golden.png", 18, 16),
		[PastryCakeRaw] = new StationAsset("stations/1x/pastries__cake_raw.png", 18, 16),
		[PastryCakeTopped] = new StationAsset("stations/1x/pastries__cake_topped.png", 18, 16),
		[PastryCakeUnder] = new StationAsset("stations/1x/pastries__cake_under.png", 18, 16),
		[PastryCookieBurnt] = new StationAsset("stations/1x/pastries__cookie_burnt.png", 16, 14),
		[PastryCookieGolden] = new StationAsset("stations/1x/pastries__cookie_golden.png", 16, 14),
		[PastryCookieRaw] = new StationAsset("stations/1x/pastries__cookie_raw.png", 16, 14),
		[PastryCookieTopped] = new StationAsset("stations/1x/pastries__cookie_topped.png", 16, 14),
		[PastryCookieUnder] = new StationAsset("stations/1x/pastries__cookie_under.png", 16, 14),
		[PastryCroissantBurnt] = new StationAsset("stations/1x/pastries__croissant_burnt.png", 18, 14),
		[PastryCroissantGolden] = new StationAsset("stations/1x/pastries__croissant_golden.png", 18, 14),
		[PastryCroissantRaw] = new StationAsset("stations/1x/pastries__croissant_raw.png", 18, 14),
		[PastryCroissantTopped] = new StationAsset("stations/1x/pastries__croissant_topped.png", 18, 14),
		[PastryCroissantUnder] = new StationAsset("stations/1x/pastries__croissant_under.png", 18, 14),
		[PastryMuffinBurnt] = new StationAsset("stations/1x/pastries__muffin_burnt.png", 16, 16),
		[PastryMuffinGolden] = new StationAsset("stations/1x/pastries__muffin_golden.png", 16, 16),
		[PastryMuffinRaw] = new StationAsset("stations/1x/pastries__muffin_raw.png", 16, 16),
		[PastryMuffinTopped] = new StationAsset("stations/1x/pastries__muffin_topped.png", 16, 16),
		[PastryMuffinUnder] = new StationAsset("stations/1x/pastries__muffin_under.png", 16, 16),
		[PitcherBubbly] = new StationAsset("stations/1x/pitcher__bubbly.png", 42, 48),
		[PitcherCold] = new StationAsset("stations/1x/pitcher__cold.png", 42, 48),
		[PitcherScald] = new StationAsset("stations/1x/pitcher__scald.png", 42, 48),
		[PitcherSilky] = new StationAsset("stations/1x/pitcher__silky.png", 42, 48),
		[PitcherSteam] = new StationAsset("stations/1x/pitcher__steam.png", 42, 48),
		[StreamBlonde0] = new StationAsset("stations/1x/stream__blonde_0.png", 8, 24),
		[StreamBlonde1] = new StationAsset("stations/1x/stream__blonde_1.png", 8, 24),
		[StreamBlonde2] = new StationAsset("stations/1x/stream__blonde_2.png", 8, 24),
		[StreamBlonde3] = new StationAsset("stations/1x/stream__blonde_3.png", 8, 24),
		[StreamDark0] = new StationAsset("stations/1x/stream__dark_0.png", 8, 24),
		[StreamDark1] = new StationAsset("stations/1x/stream__dark_1.png", 8, 24),
		[StreamDark2] = new StationAsset("stations/1x/stream__dark_2.png", 8, 24),
		[StreamDark3] = new StationAsset("stations/1x/stream__dark_3.png", 8, 24),
		[StreamTiger0] = new StationAsset("stations/1x/stream__tiger_0.png", 8, 24),
		[StreamTiger1] = new StationAsset("stations/1x/stream__tiger_1.png", 8, 24),
		[StreamTiger2] = new StationAsset("stations/1x/stream__tiger_2.png", 8, 24),
		[StreamTiger3] = new StationAsset("stations/1x/stream__tiger_3.png", 8, 24),
		[TopToolBerries] = new StationAsset("stations/1x/top_tools__berries.png", 16, 22),
		[TopToolIcing] = new StationAsset("stations/1x/top_tools__icing.png", 16, 22),
		[TopToolSifter] = new StationAsset("stations/1x/top_tools__sifter.png", 16, 22),
		[TopToolSprinkles] = new StationAsset("stations/1x/top_tools__sprinkles.png", 16, 22),
		[TopToolStreusel] = new StationAsset("stations/1x/top_tools__streusel.png", 16, 22),
		[TopToolTray] = new StationAsset("stations/1x/top_tools__tray.png", 58, 6),
		[TopToolWhisk] = new StationAsset("stations/1x/top_tools__whisk.png", 10, 26),
		[StationBgEspresso] = new StationAsset("stations/screens/espresso.png", 320, 180),
		[StationBgMilk] = new StationAsset("stations/screens/milk.png", 320, 180),
		[StationBgMix] = new StationAsset("stations/screens/mix.png", 320, 180),
		[StationBgOven] = new StationAsset("stations/screens/oven.png", 320, 180),
		[StationBgTop] = new StationAsset("stations/screens/top.png", 320, 180),
	};
}
