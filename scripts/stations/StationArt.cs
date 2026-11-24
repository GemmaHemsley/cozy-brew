using Godot;

/// <summary>
/// Registers every station asset from the Godot-free <see cref="StationArtKeys.Assets"/> table with the
/// <see cref="ArtCatalog"/>, so station code gets textures through the same <c>ArtCatalog.Get(key)</c> as everything else
/// (with the same placeholder fallback). Safe to call more than once.
/// </summary>
public static class StationArt
{
	public static void RegisterAll()
	{
		foreach (var (key, asset) in StationArtKeys.Assets)
			ArtCatalog.Register(key, new ArtEntry(asset.Path, new Vector2I(asset.Width, asset.Height), Palette.Cherry));
	}
}
