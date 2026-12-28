using System.Text.Json.Serialization;

namespace RainyNightDefense.Core.Config;

public sealed class AssetManifest
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("assets")]
    public List<AssetEntry> Assets { get; set; } = [];

    public AssetEntry? FindById(string id)
    {
        return Assets.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class AssetEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("glb_path")]
    public string GlbPath { get; set; } = string.Empty;

    [JsonPropertyName("scale")]
    public float Scale { get; set; } = 1.0f;

    [JsonPropertyName("rotation_offset_deg")]
    public float[] RotationOffsetDeg { get; set; } = [0f, 0f, 0f];

    [JsonPropertyName("y_offset")]
    public float YOffset { get; set; }

    [JsonPropertyName("animations")]
    public Dictionary<string, string> Animations { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("fallback_shape")]
    public string FallbackShape { get; set; } = "box";

    [JsonPropertyName("lod_tier")]
    public string LodTier { get; set; } = "static";
}
