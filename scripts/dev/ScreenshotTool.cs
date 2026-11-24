using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Dev tool (not part of the game): loads one screen in a given state, waits a few frames, saves the viewport as PNG
/// (320x180) plus a nearest-neighbour x4 copy so a human (or an agent) can read it. Must run WINDOWED, because a
/// headless run has no renderer. Example:
///   $GODOT --path . res://scenes/dev/Screenshot.tscn --quit-after 600 -- mode=title out=/tmp/shots/title
/// Arguments after "--": mode=title|help|prep|open|dialogue|brew|brewstop|served|close, day=N, out=path-without-extension.
/// Godot notes: `await` on a SceneTreeTimer's Timeout signal pauses an async method until the signal fires.
/// </summary>
public partial class ScreenshotTool : Node
{
	public override async void _Ready()
	{
		var args = OS.GetCmdlineUserArgs()
			.Select(a => a.Split('=', 2)).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1]);
		string mode = args.GetValueOrDefault("mode", "title");
		int day = int.Parse(args.GetValueOrDefault("day", "1"));
		string outPath = args.GetValueOrDefault("out", "/tmp/shot");

		var gs = GameState.Instance;
		if (mode == "measure")
		{
			var l = new Label { Text = "Grind beans" };
			var b = new Button { Text = "Grind" };
			AddChild(l); AddChild(b);
			var l2 = new Label { Text = "Grind beans\nGrind beans" }; AddChild(l2);
			await Frames(2);
			GD.Print($"MEASURE label {l.GetCombinedMinimumSize()} two-line {l2.GetCombinedMinimumSize()} button {b.GetCombinedMinimumSize()} width('Customers served')={l.GetThemeFont("font").GetStringSize("Customers served", HorizontalAlignment.Left, -1, CafeTheme.BodySize)}");
			GetTree().Quit();
			return;
		}
		if (mode == "fonts")
		{
			var bgc = new ColorRect { Color = Palette.Cream, Size = new Vector2(320, 180) };
			AddChild(bgc);
			int y = 2;
			foreach (string w in new[] { "Regular", "Bold" })
			{
				var f = GD.Load<Font>($"res://art/fonts/Pixelify_Sans/static/PixelifySans-{w}.ttf");
				foreach (int sz in new[] { 12, 14, 16, 24 })
				{
					var l = new Label { Text = $"{w}{sz} Day 5 prep 0123456789 Muffin", Position = new Vector2(2, y) };
					l.AddThemeFontOverride("font", f); l.AddThemeFontSizeOverride("font_size", sz);
					l.AddThemeColorOverride("font_color", Palette.Espresso);
					AddChild(l);
					y += sz + 7;
				}
			}
			await Frames(8);
			await Save(outPath);
			GetTree().Quit();
			return;
		}
		gs.NewGame();
		for (int i = 1; i < day; i++) gs.AdvanceDay();

		Node screen;
		switch (mode)
		{
			case "title":
			case "help":
				screen = Load("Title");
				AddChild(screen);
				if (mode == "help") ((TitleScreen)screen).ShowHelp();
				break;
			case "prep":
				screen = Load("Prep");
				AddChild(screen);
				break;
			case "grind":
				screen = Load("Prep");
				AddChild(screen);
				((PrepScreen)screen).StartGrind();
				break;
			case "close":
				var sum = new DaySummary();
				for (int i = 0; i < 9; i++) sum.RecordServed(new TipResult(4, 2));
				sum.RecordWalkout();
				if (day == 1) sum.NewUnlocksTomorrow.Add(ItemId.Matcha);
				gs.LastSummary = sum;
				screen = Load("Close");
				AddChild(screen);
				break;
			default: // open, dialogue, brew, brewstop, served
				screen = await OpenScenario(mode, gs);
				break;
		}

		await Frames(8);
		await Save(outPath);
		GetTree().Quit();
	}

	private static Node Load(string name) => GD.Load<PackedScene>($"res://scenes/{name}.tscn").Instantiate();

	private async Task<Node> OpenScenario(string mode, GameState gs)
	{
		var screen = GD.Load<PackedScene>("res://scenes/Open.tscn").Instantiate<CafeScreen>();
		screen.NavigateHook = _ => { };
		screen.UseStations = false; // WP-O: these modes show the old BrewPanel flow (stations are the default now)
		AddChild(screen);
		await Frames(2);
		// Skip ahead to just after the first arrival; Tick spawns the customer, real frames then play the walk-in tween.
		gs.TickClock(60);
		screen.Tick(0.1);
		await Timer(1.5);
		if (mode == "open") return screen;
		screen.ClickAtGlobal(screen.Room.GetSlotPosition(0) + screen.Room.GlobalPosition + new Vector2(0, -8));
		await Frames(3);
		if (mode == "dialogue") return screen;
		screen.Dialogue.EmitSignal(DialogueBox.SignalName.StartBrewingPressed);
		await Frames(3);
		if (mode == "brew") { var bp = screen.ActiveBrew; GD.Print($"BREWDBG size {bp.Size} pos {bp.Position} panel {bp.GetChild<Control>(0).Position} {bp.GetChild<Control>(0).Size} parent {bp.GetParent<Control>().Size}"); return screen; }
		screen.ActiveBrew?.Bar.StopNow();
		await Frames(3);
		if (mode == "brewstop") return screen;
		for (int i = 0; i < 6 && screen.ActiveBrew != null; i++)
		{
			screen.ActiveBrew.Bar.StopNow();
			await Timer(0.8);
		}
		await Timer(0.3);
		return screen; // served
	}

	private async Task Frames(int n)
	{
		for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
	}

	private async Task Timer(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

	private async Task Save(string path)
	{
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		var img = GetViewport().GetTexture().GetImage();
		GD.Print($"Screenshot {img.GetWidth()}x{img.GetHeight()} -> {path}.png");
		DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
		img.SavePng(path + ".png");
		img.Resize(img.GetWidth() * 4, img.GetHeight() * 4, Image.Interpolation.Nearest);
		img.SavePng(path + "_x4.png");
	}
}
