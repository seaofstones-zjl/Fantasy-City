using System.Text.Json.Serialization;

namespace RainyNightDefense.Core.World;

public sealed class LootCatalog
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("tables")]
    public List<LootTableConfig> Tables { get; set; } = [];

    public LootTableConfig GetById(string id) =>
        Tables.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)) ?? Tables[0];
}

public sealed class LootTableConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("scrapMin")]
    public int ScrapMin { get; set; }

    [JsonPropertyName("scrapMax")]
    public int ScrapMax { get; set; }

    [JsonPropertyName("partsMin")]
    public int PartsMin { get; set; }

    [JsonPropertyName("partsMax")]
    public int PartsMax { get; set; }

    [JsonPropertyName("electronicsMin")]
    public int ElectronicsMin { get; set; }

    [JsonPropertyName("electronicsMax")]
    public int ElectronicsMax { get; set; }

    [JsonPropertyName("ammoMin")]
    public int AmmoMin { get; set; }

    [JsonPropertyName("ammoMax")]
    public int AmmoMax { get; set; }

    [JsonPropertyName("medkitChance")]
    public float MedkitChance { get; set; }

    [JsonPropertyName("molotovChance")]
    public float MolotovChance { get; set; }

    [JsonPropertyName("decoyChance")]
    public float DecoyChance { get; set; }

    [JsonPropertyName("antibioticChance")]
    public float AntibioticChance { get; set; }

    public LootReward Roll(Random rng) => new(
        RollRange(rng, ScrapMin, ScrapMax),
        RollRange(rng, PartsMin, PartsMax),
        RollRange(rng, ElectronicsMin, ElectronicsMax),
        RollRange(rng, AmmoMin, AmmoMax),
        rng.NextDouble() < MedkitChance ? 1 : 0,
        rng.NextDouble() < MolotovChance ? 1 : 0,
        rng.NextDouble() < DecoyChance ? 1 : 0,
        rng.NextDouble() < AntibioticChance ? 1 : 0);

    private static int RollRange(Random rng, int min, int max) => max <= min ? min : rng.Next(min, max + 1);
}

public readonly record struct LootReward(int Scrap, int Parts, int Electronics, int Ammo, int Medkits, int Molotovs, int Decoys, int Antibiotics = 0);
