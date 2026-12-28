using System.Text.Json.Serialization;

namespace RainyNightDefense.Core.Entities;

public sealed class ZombieConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "walker";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "普通行尸";

    [JsonPropertyName("unlockDay")]
    public int UnlockDay { get; set; } = 1;

    [JsonPropertyName("maxHp")]
    public float MaxHp { get; set; } = 70f;

    [JsonPropertyName("speed")]
    public float Speed { get; set; } = 2.6f;

    [JsonPropertyName("damage")]
    public float Damage { get; set; } = 12f;

    [JsonPropertyName("structureDamageMultiplier")]
    public float StructureDamageMultiplier { get; set; } = 1.0f;

    [JsonPropertyName("flankWeight")]
    public float FlankWeight { get; set; }

    [JsonPropertyName("modelKey")]
    public string ModelKey { get; set; } = "Zombie_Basic";
}

public sealed class ZombieCatalog
{
    private readonly Dictionary<string, ZombieConfig> _byId;

    public IReadOnlyList<ZombieConfig> All { get; }

    public ZombieCatalog(List<ZombieConfig> list)
    {
        All = list;
        _byId = list.ToDictionary(z => z.Id, StringComparer.OrdinalIgnoreCase);
    }

    public ZombieConfig GetById(string id) =>
        _byId.TryGetValue(id, out var cfg) ? cfg : All[0];
}
