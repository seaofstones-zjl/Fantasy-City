using System.Text.Json.Serialization;

namespace RainyNightDefense.Core.World;

public sealed class WorldPresetCatalog
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("defaultPreset")]
    public string DefaultPreset { get; set; } = "shelter_district_64";

    [JsonPropertyName("presets")]
    public List<WorldPreset> Presets { get; set; } = [];

    public WorldPreset GetPresetOrDefault(string? id = null)
    {
        var target = string.IsNullOrWhiteSpace(id) ? DefaultPreset : id;
        return Presets.FirstOrDefault(p => string.Equals(p.Id, target, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"World preset '{target}' not found.");
    }
}

public sealed class WorldPreset
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("width")]
    public int Width { get; set; } = 40;

    [JsonPropertyName("height")]
    public int Height { get; set; } = 40;

    [JsonPropertyName("cellSize")]
    public float CellSize { get; set; } = 1.5f;

    [JsonPropertyName("baseCenterX")]
    public int BaseCenterX { get; set; } = 20;

    [JsonPropertyName("baseCenterY")]
    public int BaseCenterY { get; set; } = 20;

    [JsonPropertyName("baseClearRadius")]
    public int BaseClearRadius { get; set; } = 6;

    [JsonPropertyName("spawnMargin")]
    public int SpawnMargin { get; set; } = 2;

    [JsonPropertyName("useProceduralUrbanLayout")]
    public bool UseProceduralUrbanLayout { get; set; }

    [JsonPropertyName("layoutMode")]
    public string LayoutMode { get; set; } = "district_120";

    [JsonPropertyName("proceduralSeed")]
    public int ProceduralSeed { get; set; } = 2026;

    [JsonPropertyName("districts")]
    public List<DistrictZoneDef> Districts { get; set; } = [];

    [JsonPropertyName("roadRows")]
    public List<int> RoadRows { get; set; } = [];

    [JsonPropertyName("roadCols")]
    public List<int> RoadCols { get; set; } = [];

    [JsonPropertyName("coverBlocks")]
    public List<CoverBlockDef> CoverBlocks { get; set; } = [];

    [JsonPropertyName("enterableBuildings")]
    public List<EnterableBuildingDef> EnterableBuildings { get; set; } = [];

    [JsonPropertyName("initialBuildings")]
    public List<InitialBuildingDef> InitialBuildings { get; set; } = [];

    [JsonPropertyName("lootSpawns")]
    public List<LootSpawnDef> LootSpawns { get; set; } = [];

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            throw new InvalidDataException("World preset id cannot be empty.");
        }

        if (Width < 10 || Height < 10)
        {
            throw new InvalidDataException($"World preset '{Id}' dimensions must be at least 10x10.");
        }

        if (CellSize <= 0.1f)
        {
            throw new InvalidDataException($"World preset '{Id}' cellSize must be > 0.1.");
        }
    }
}

public sealed class CoverBlockDef
{
    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("w")]
    public int W { get; set; } = 1;

    [JsonPropertyName("h")]
    public int H { get; set; } = 1;

    [JsonPropertyName("assetId")]
    public string? AssetId { get; set; }

    [JsonPropertyName("yawDeg")]
    public float YawDeg { get; set; }
}

public sealed class DistrictZoneDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "apartment";

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("w")]
    public int W { get; set; }

    [JsonPropertyName("h")]
    public int H { get; set; }
}

public sealed class InitialBuildingDef
{
    [JsonPropertyName("buildingId")]
    public string BuildingId { get; set; } = string.Empty;

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }
}

public sealed class LootSpawnDef
{
    [JsonPropertyName("tableId")]
    public string TableId { get; set; } = "supply_crate";

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("assetId")]
    public string AssetId { get; set; } = "loot_crate";

    [JsonPropertyName("yawDeg")]
    public float YawDeg { get; set; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }
}

public sealed class EnterableBuildingDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "apartment";

    [JsonPropertyName("district")]
    public string District { get; set; } = string.Empty;

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("w")]
    public int W { get; set; } = 5;

    [JsonPropertyName("h")]
    public int H { get; set; } = 5;

    [JsonPropertyName("indoorAmbushZombies")]
    public int IndoorAmbushZombies { get; set; }

    [JsonPropertyName("doors")]
    public List<GridPosDto> Doors { get; set; } = [];

    [JsonPropertyName("interiorWalls")]
    public List<GridPosDto> InteriorWalls { get; set; } = [];

    [JsonPropertyName("subRooms")]
    public List<SubRoomDef> SubRooms { get; set; } = [];

    [JsonPropertyName("props")]
    public List<RoomPropDef> Props { get; set; } = [];
}

public sealed class SubRoomDef
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "living";

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("w")]
    public int W { get; set; } = 3;

    [JsonPropertyName("h")]
    public int H { get; set; } = 3;
}

public sealed class GridPosDto
{
    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }
}

public sealed class RoomPropDef
{
    [JsonPropertyName("assetId")]
    public string AssetId { get; set; } = string.Empty;

    [JsonPropertyName("offsetX")]
    public float OffsetX { get; set; }

    [JsonPropertyName("offsetY")]
    public float OffsetY { get; set; }

    [JsonPropertyName("yawDeg")]
    public float YawDeg { get; set; }
}
