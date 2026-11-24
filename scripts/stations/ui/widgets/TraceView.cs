using System.Collections.Generic;
using Godot;

/// <summary>
/// Shows a target path as a dotted ghost line (Honey) and the player's own path as a solid Milk line with an Espresso shadow.
/// Points are in this control's local pixels. The player path is capped (oldest points drop) so a long hold cannot grow without limit.
/// </summary>
public partial class TraceView : Control
{
	public const int MaxPlayerPoints = 1500;
	private readonly List<Vector2> _ghost = new();
	private readonly List<Vector2> _player = new();

	public int GhostCount => _ghost.Count;
	public int PlayerCount => _player.Count;

	public TraceView() { MouseFilter = MouseFilterEnum.Ignore; }

	public void SetGhost(IReadOnlyList<Vector2> pts)
	{
		_ghost.Clear();
		if (pts != null) _ghost.AddRange(pts);
		QueueRedraw();
	}

	public void AddPlayerPoint(Vector2 p)
	{
		_player.Add(p);
		if (_player.Count > MaxPlayerPoints) _player.RemoveAt(0);
		QueueRedraw();
	}

	public void ClearPlayer()
	{
		_player.Clear();
		QueueRedraw();
	}

	public override void _Draw()
	{
		// Ghost: a dot every 3 px along the polyline.
		const float spacing = 3f;
		float carry = 0;
		for (int i = 0; i + 1 < _ghost.Count; i++)
		{
			var a = _ghost[i];
			var b = _ghost[i + 1];
			float len = a.DistanceTo(b);
			if (len <= 0) continue;
			var dir = (b - a) / len;
			for (float d = carry; d < len; d += spacing)
			{
				var p = (a + dir * d).Round();
				DrawRect(new Rect2(p, new Vector2(1, 1)), Palette.Honey);
				carry = d + spacing - len;
			}
		}
		if (_ghost.Count == 1) DrawRect(new Rect2(_ghost[0].Round(), Vector2.One), Palette.Honey);

		if (_player.Count == 1)
			DrawRect(new Rect2(_player[0].Round() - Vector2.One, new Vector2(3, 3)), Palette.Milk);
		for (int i = 0; i + 1 < _player.Count; i++)
		{
			DrawLine(_player[i].Round() + new Vector2(0, 1), _player[i + 1].Round() + new Vector2(0, 1), Palette.Espresso, 2, false);
			DrawLine(_player[i].Round(), _player[i + 1].Round(), Palette.Milk, 2, false);
		}
	}
}
