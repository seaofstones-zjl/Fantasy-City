using System.Text.Json.Serialization;

namespace RainyNightDefense.Core.Combat;

public sealed class WeaponConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    public string DisplayName => Name;

    [JsonPropertyName("slot")]
    public string Slot { get; set; } = "primary";

    [JsonPropertyName("damage")]
    public float Damage { get; set; } = 20f;

    [JsonPropertyName("fireRate")]
    public float FireRate { get; set; } = 5f;

    [JsonPropertyName("magazineSize")]
    public int MagazineSize { get; set; } = 12;

    [JsonPropertyName("reloadTime")]
    public float ReloadTime { get; set; } = 1.5f;

    [JsonPropertyName("pellets")]
    public int Pellets { get; set; } = 1;

    [JsonPropertyName("spreadDeg")]
    public float SpreadDeg { get; set; } = 2.5f;

    [JsonPropertyName("adsSpreadDeg")]
    public float AdsSpreadDeg { get; set; } = 1.0f;

    [JsonPropertyName("range")]
    public float Range { get; set; } = 30f;

    [JsonPropertyName("falloffStart")]
    public float FalloffStart { get; set; } = 15f;

    [JsonPropertyName("minDamageRatio")]
    public float MinDamageRatio { get; set; } = 0.5f;

    [JsonPropertyName("knockback")]
    public float Knockback { get; set; } = 1.5f;

    [JsonPropertyName("noiseRadius")]
    public float NoiseRadius { get; set; } = 16f;

    [JsonPropertyName("pierceCount")]
    public int PierceCount { get; set; }

    [JsonPropertyName("muzzleHeight")]
    public float MuzzleHeight { get; set; } = 1.2f;

    [JsonPropertyName("automatic")]
    public bool Automatic { get; set; } = true;

    [JsonPropertyName("modelKey")]
    public string ModelKey { get; set; } = string.Empty;

    [JsonPropertyName("assetId")]
    public string AssetId { get; set; } = string.Empty;

    public float ComputeDamageAtDistance(float distance)
    {
        if (distance <= FalloffStart) return Damage;
        if (distance >= Range || Range <= FalloffStart) return Damage * MinDamageRatio;
        var t = (distance - FalloffStart) / (Range - FalloffStart);
        var ratio = 1f - t * (1f - MinDamageRatio);
        return Damage * System.Math.Clamp(ratio, MinDamageRatio, 1f);
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id))
            throw new InvalidDataException("Weapon id cannot be empty.");
        if (Damage <= 0f || FireRate <= 0f || MagazineSize <= 0 || ReloadTime <= 0f)
            throw new InvalidDataException($"Weapon '{Id}' has non-positive combat stats.");
        if (Pellets <= 0 || Range <= 0f || FalloffStart < 0f || MinDamageRatio <= 0f || MinDamageRatio > 1f)
            throw new InvalidDataException($"Weapon '{Id}' has invalid ballistics settings.");
    }
}
