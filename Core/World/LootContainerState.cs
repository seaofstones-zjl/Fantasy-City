using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.World;

public sealed class LootContainerState
{
    public int Id { get; }
    public string TableId { get; }
    public string DisplayName { get; }
    public GridPos GridPos { get; }
    public Vec2 WorldPos { get; }
    public string AssetId { get; }
    public float YawDeg { get; }
    public bool IsLooted { get; set; }

    public LootContainerState(
        int id, string tableId, string displayName, GridPos gridPos, Vec2 worldPos,
        bool isLooted = false, string assetId = "loot_crate", float yawDeg = 0f)
    {
        Id = id;
        TableId = tableId;
        DisplayName = displayName;
        GridPos = gridPos;
        WorldPos = worldPos;
        IsLooted = isLooted;
        AssetId = string.IsNullOrWhiteSpace(assetId) ? "loot_crate" : assetId;
        YawDeg = yawDeg;
    }
}
