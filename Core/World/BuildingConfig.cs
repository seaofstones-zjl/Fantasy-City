using System.Text.Json.Serialization;

namespace RainyNightDefense.Core.World;

public sealed class ResourceCost
{
    [JsonPropertyName("scrap")]
    public int Scrap { get; set; }

    [JsonPropertyName("parts")]
    public int Parts { get; set; }

    [JsonPropertyName("electronics")]
    public int Electronics { get; set; }
}

public sealed class BuildingCatalog
{
    public List<BuildingConfig> Buildings { get; set; } = [];

    public BuildingConfig GetById(string id) =>
        Buildings.FirstOrDefault(b => string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Building config '{id}' not found.");

    public IReadOnlyList<BuildingConfig> GetBuildableSorted() =>
        Buildings.Where(b => b.Buildable).OrderBy(b => b.Hotkey).ToList();
}

public sealed class BuildingConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    public string DisplayName => Name;

    [JsonPropertyName("hotkey")]
    public int Hotkey { get; set; }

    [JsonPropertyName("buildable")]
    public bool Buildable { get; set; } = true;

    [JsonPropertyName("maxHp")]
    public float MaxHp { get; set; } = 120f;

    [JsonPropertyName("breakCost")]
    public float BreakCost { get; set; } = 10f;

    [JsonPropertyName("blocksMovement")]
    public bool BlocksMovement { get; set; } = true;

    [JsonPropertyName("blocksZombie")]
    public bool BlocksZombie { get; set; } = true;

    [JsonPropertyName("blocksSight")]
    public bool BlocksSight { get; set; }

    [JsonPropertyName("requiresPower")]
    public bool RequiresPower { get; set; }

    [JsonPropertyName("providesPower")]
    public bool ProvidesPower { get; set; }

    [JsonPropertyName("isSlowTrap")]
    public bool IsSlowTrap { get; set; }

    [JsonPropertyName("slowFactor")]
    public float SlowFactor { get; set; } = 1.0f;

    [JsonPropertyName("bleedDps")]
    public float BleedDps { get; set; }

    [JsonPropertyName("lightRadius")]
    public float LightRadius { get; set; }

    [JsonPropertyName("critBonusInLight")]
    public float CritBonusInLight { get; set; }

    [JsonPropertyName("fireRange")]
    public float FireRange { get; set; }

    [JsonPropertyName("damage")]
    public float Damage { get; set; }

    [JsonPropertyName("fireRate")]
    public float FireRate { get; set; }

    [JsonPropertyName("cost")]
    public ResourceCost Cost { get; set; } = new();

    [JsonPropertyName("assetId")]
    public string AssetId { get; set; } = string.Empty;

    public bool IsTurret => FireRange > 0f && FireRate > 0f && Damage > 0f;
    public bool IsDoor => !BlocksMovement && BlocksZombie;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id) || MaxHp <= 0f || BreakCost <= 0f)
            throw new InvalidDataException($"Invalid building config '{Id}'.");
    }
}
