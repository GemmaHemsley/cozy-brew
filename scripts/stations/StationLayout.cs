using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

/// <summary>
/// Where each moving part sits on each station screen, read from art/stations/stations/layout.json
/// (1x pixel rectangles on the 320x180 screen). Unknown screen or part names throw a KeyNotFoundException that names them.
/// </summary>
public sealed class StationLayout
{
	private readonly Dictionary<string, Dictionary<string, Rect2I>> _screens = new();
	private readonly List<Vector2> _drizzle = new();

	public int CounterLine { get; private set; }
	public IReadOnlyCollection<string> Screens => _screens.Keys;
	public IReadOnlyList<Vector2> DrizzlePathMuffin => _drizzle;

	private StationLayout() { }

	public static StationLayout Load(string path = "res://art/stations/stations/layout.json")
	{
		using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
		if (file == null)
			throw new System.IO.FileNotFoundException($"StationLayout: cannot open '{path}' ({Godot.FileAccess.GetOpenError()}).");
		return Parse(file.GetAsText(), path);
	}

	/// <summary>Parses layout JSON text (also used by tests/smoke with inline JSON).</summary>
	public static StationLayout Parse(string json, string source = "layout")
	{
		var layout = new StationLayout();
		using var doc = JsonDocument.Parse(json);
		var root = doc.RootElement;
		if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("counter_y", out var counterY) || counterY.ValueKind != JsonValueKind.Number)
			throw new FormatException($"StationLayout: {source} is missing the number 'counter_y'.");
		layout.CounterLine = counterY.GetInt32();
		if (!root.TryGetProperty("screens", out var screens) || screens.ValueKind != JsonValueKind.Object)
			throw new FormatException($"StationLayout: {source} is missing the object 'screens'.");
		foreach (var screen in screens.EnumerateObject())
		{
			var parts = new Dictionary<string, Rect2I>();
			foreach (var part in screen.Value.EnumerateObject())
			{
				var a = part.Value;
				if (a.ValueKind != JsonValueKind.Array || a.GetArrayLength() != 4)
					throw new FormatException($"StationLayout: {source} {screen.Name}.{part.Name} must be [x, y, w, h].");
				parts[part.Name] = new Rect2I(a[0].GetInt32(), a[1].GetInt32(), a[2].GetInt32(), a[3].GetInt32());
			}
			layout._screens[screen.Name] = parts;
		}
		if (root.TryGetProperty("drizzle_path_muffin", out var drizzle))
		{
			// relative_to names the part the points are relative to ("screen.part"); it must exist.
			if (!drizzle.TryGetProperty("relative_to", out var rel) || rel.ValueKind != JsonValueKind.String)
				throw new FormatException($"StationLayout: {source} drizzle_path_muffin is missing 'relative_to'.");
			string[] bits = rel.GetString().Split('.', 2);
			if (bits.Length != 2 || !layout._screens.TryGetValue(bits[0], out var relParts) || !relParts.ContainsKey(bits[1]))
				throw new FormatException($"StationLayout: {source} drizzle_path_muffin relative_to '{rel.GetString()}' is not a known screen.part.");
			if (!drizzle.TryGetProperty("points", out var points) || points.ValueKind != JsonValueKind.Array)
				throw new FormatException($"StationLayout: {source} drizzle_path_muffin is missing 'points'.");
			foreach (var p in points.EnumerateArray())
				layout._drizzle.Add(new Vector2(p[0].GetSingle(), p[1].GetSingle()));
		}
		return layout;
	}

	public IReadOnlyCollection<string> PartsOf(string screen)
	{
		if (!_screens.TryGetValue(screen, out var parts))
			throw new KeyNotFoundException($"StationLayout: unknown screen '{screen}' (known: {string.Join(", ", _screens.Keys)}).");
		return parts.Keys;
	}

	/// <summary>1x pixel rectangle of a part on its 320x180 screen.</summary>
	public Rect2I Part(string screen, string part)
	{
		if (!_screens.TryGetValue(screen, out var parts))
			throw new KeyNotFoundException($"StationLayout: unknown screen '{screen}' (known: {string.Join(", ", _screens.Keys)}).");
		if (!parts.TryGetValue(part, out var rect))
			throw new KeyNotFoundException($"StationLayout: screen '{screen}' has no part '{part}' (known: {string.Join(", ", parts.Keys)}).");
		return rect;
	}
}
