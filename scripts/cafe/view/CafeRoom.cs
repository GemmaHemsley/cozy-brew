using Godot;

/// <summary>
/// The 320x180 café, built in code from tiles and props (no baked mockup). Contains no game rules.
///
/// Draw order: this node has YSortEnabled = true, so its direct children are drawn sorted by their Y position
/// (smaller Y = further back = drawn first). Every prop and actor is positioned at its FEET, so a character
/// whose feet are lower on screen than a table's base is drawn in front of it. Static scenery (wall, floor,
/// windows, lamps) lives in one "Background" node at y=0 so it always sorts behind. The counter is one node at
/// its bottom edge (y=100): the barista (feet y=80) stands behind it, customers (feet y=114) in front.
/// Anything added as a child of the room (e.g. the cat) takes part in the same sorting.
/// The DialogueBox covers y >= 115, so every actor stands with its feet at y <= 114 (props there are hidden when it opens).
/// </summary>
public partial class CafeRoom : Node2D
{
	public const int SlotCount = 3;
	private const int Tile = 16;
	private const int ScreenW = 320;
	private const int FloorTop = 64;
	private const int CounterBottom = 100; // y of the counter's lower edge (also its sort position)
	private const int CounterLeft = 64;
	private const int StandY = 114;

	private static readonly Vector2[] Slots = { new(96, StandY), new(160, StandY), new(224, StandY) };

	public Vector2 DoorPosition => new(-16, StandY); // just off the left edge
	public Vector2 BaristaPosition => new(120, 80);

	/// <summary>Whole-pixel feet position for a customer slot (0..SlotCount-1).</summary>
	public Vector2 GetSlotPosition(int slot) => Slots[Mathf.Clamp(slot, 0, SlotCount - 1)];

	public override void _Ready()
	{
		YSortEnabled = true;
		BuildBackground();
		BuildCounter();
		BuildSeating();
	}

	private void BuildBackground()
	{
		var bg = new Node2D { Name = "Background", ZIndex = -1 };
		AddChild(bg);

		for (int x = 0; x < ScreenW; x += Tile)
		{
			for (int y = 0; y < FloorTop; y += Tile)
				Tiled(bg, y < 32 ? ArtKeys.Wallpaper : ArtKeys.Wainscot, x, y);
			for (int y = FloorTop; y < 180; y += Tile)
				Tiled(bg, ArtKeys.FloorWood, x, y);
		}

		TopLeft(bg, ArtKeys.Window, 32, 4);
		TopLeft(bg, ArtKeys.Window, 256, 4);
		TopLeft(bg, ArtKeys.Chalkboard, 120, 6);
		TopLeft(bg, ArtKeys.Shelf, 196, 28);
		foreach (int x in new[] { 96, 160, 224 })
			TopLeft(bg, ArtKeys.Lamp, x - 8, 0); // pendant lamps hang from the top edge above each slot
	}

	private void BuildCounter()
	{
		// Children of the counter are drawn in tree order (only the room's direct children are y-sorted).
		var counter = new Node2D { Name = "Counter", Position = new Vector2(0, CounterBottom) };
		AddChild(counter);
		for (int x = CounterLeft; x < ScreenW; x += Tile)
		{
			TopLeft(counter, ArtKeys.CounterTop, x, -32);   // surface y 68..84
			TopLeft(counter, ArtKeys.CounterFront, x, -16); // front face y 84..100
		}
		// Machine stands on the counter top (its base is mid-way through the 16 px top surface).
		Feet(counter, ArtKeys.EspressoMachine, new Vector2(208, -24));
	}

	private void BuildSeating()
	{
		AddFeet(ArtKeys.Table, new Vector2(28, 112));
		AddFeet(ArtKeys.Chair, new Vector2(12, 114), flipH: true);
		AddFeet(ArtKeys.Chair, new Vector2(44, 114));
		AddFeet(ArtKeys.Plant, new Vector2(302, 112));
		AddFeet(ArtKeys.Plant, new Vector2(8, 80));
	}

	// ----- helpers -----

	private static void Tiled(Node2D parent, string key, int x, int y) => TopLeft(parent, key, x, y);

	/// <summary>Sprite whose top-left corner is at (x, y) in the parent.</summary>
	private static Sprite2D TopLeft(Node2D parent, string key, int x, int y)
	{
		var sprite = new Sprite2D { Texture = ArtCatalog.Get(key), Centered = false, Position = new Vector2(x, y) };
		parent.AddChild(sprite);
		return sprite;
	}

	/// <summary>Sprite whose bottom-centre is at <paramref name="feet"/> in the parent.</summary>
	private static Sprite2D Feet(Node2D parent, string key, Vector2 feet, bool flipH = false)
	{
		var size = ArtCatalog.SizeOf(key);
		var sprite = new Sprite2D
		{
			Texture = ArtCatalog.Get(key),
			Centered = false,
			FlipH = flipH,
			Position = new Vector2(feet.X - (size.X / 2), feet.Y - size.Y),
		};
		parent.AddChild(sprite);
		return sprite;
	}

	private void AddFeet(string key, Vector2 feet, bool flipH = false)
	{
		// A Node2D sits at the feet so y-sorting uses the base of the prop, not its top.
		var holder = new Node2D { Position = feet, Name = key };
		AddChild(holder);
		Feet(holder, key, Vector2.Zero, flipH);
	}
}
