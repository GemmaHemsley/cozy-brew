using Godot;

/// <summary>Biscuit the shop cat. Origin = feet (bottom centre). Idle sprite with a random 3-5 s blink.</summary>
public partial class Biscuit : Node2D
{
	private Sprite2D _sprite;
	private readonly BlinkTimer _blink = new();

	public override void _Ready()
	{
		var size = ArtCatalog.SizeOf(ArtKeys.CatIdle);
		_sprite = new Sprite2D { Centered = false, Offset = new Vector2(-(size.X / 2), -size.Y) };
		AddChild(_sprite);
		Refresh();
	}

	public override void _Process(double delta)
	{
		if (_blink.Update(delta)) Refresh();
	}

	private void Refresh() =>
		_sprite.Texture = ArtCatalog.Get(_blink.Blinking ? ArtKeys.CatBlink : ArtKeys.CatIdle);
}
