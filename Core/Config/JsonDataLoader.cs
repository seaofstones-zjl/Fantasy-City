using System.Text.Json;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.Config;

public static class JsonDataLoader
{
    public const string WeaponsFile = "weapons.json";
    public const string WorldPresetsFile = "world_presets.json";
    public const string AssetsFile = "assets.json";
    public const string BuildingsFile = "buildings.json";
    public const string LootTablesFile = "loot_tables.json";
    public const string WavesFile = "waves.json";
    public const string ZombiesFile = "zombies.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static List<WeaponConfig> LoadWeapons(IDataSource dataSource, string path = WeaponsFile)
    {
        var list = Deserialize<List<WeaponConfig>>(dataSource, path);
        if (list.Count == 0) throw new InvalidDataException($"Weapon list in {path} is empty.");
        foreach (var w in list) w.Validate();
        return list;
    }

    public static WorldPresetCatalog LoadWorldPresets(IDataSource dataSource, string path = WorldPresetsFile)
    {
        var catalog = Deserialize<WorldPresetCatalog>(dataSource, path);
        if (catalog.Presets.Count == 0) throw new InvalidDataException($"World preset catalog in {path} is empty.");
        foreach (var p in catalog.Presets) p.Validate();
        return catalog;
    }

    public static AssetManifest LoadAssets(IDataSource dataSource, string path = AssetsFile)
    {
        var manifest = Deserialize<AssetManifest>(dataSource, path);
        if (manifest.Assets.Count == 0) throw new InvalidDataException($"Asset manifest in {path} is empty.");
        foreach (var entry in manifest.Assets)
        {
            if (string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.GlbPath))
                throw new InvalidDataException($"Asset entry in {path} has empty id or glb_path.");
        }
        return manifest;
    }

    public static BuildingCatalog LoadBuildings(IDataSource dataSource, string path = BuildingsFile)
    {
        var list = Deserialize<List<BuildingConfig>>(dataSource, path);
        if (list.Count == 0) throw new InvalidDataException($"Building list in {path} is empty.");
        foreach (var b in list) b.Validate();
        return new BuildingCatalog { Buildings = list };
    }

    public static LootCatalog LoadLootTables(IDataSource dataSource, string path = LootTablesFile)
    {
        var catalog = Deserialize<LootCatalog>(dataSource, path);
        if (catalog.Tables.Count == 0) throw new InvalidDataException($"Loot catalog in {path} is empty.");
        return catalog;
    }

    public static List<WaveDefinition> LoadWaves(IDataSource dataSource, string path = WavesFile)
    {
        var list = Deserialize<List<WaveDefinition>>(dataSource, path);
        if (list.Count == 0) throw new InvalidDataException($"Wave list in {path} is empty.");
        return list.OrderBy(w => w.Day).ToList();
    }

    public static ZombieCatalog LoadZombies(IDataSource dataSource, string path = ZombiesFile)
    {
        var list = Deserialize<List<ZombieConfig>>(dataSource, path);
        if (list.Count == 0) throw new InvalidDataException($"Zombie list in {path} is empty.");
        return new ZombieCatalog(list);
    }

    private static T Deserialize<T>(IDataSource dataSource, string path)
    {
        var json = dataSource.ReadText(path);
        return JsonSerializer.Deserialize<T>(json, Options)
            ?? throw new InvalidDataException($"Failed to deserialize {path}.");
    }
}
