using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.World;

public readonly record struct Box2D(float MinX, float MaxX, float MinZ, float MaxZ);

public static class InteriorCollisionHelper
{
    public const float ThinWallThickness = 0.25f;
    public const float ThinWallHalfThickness = ThinWallThickness * 0.5f;
    private const float DoorProtectionRadius = 1.15f;

    /// <summary>
    /// Generates 1-2 centered 0.25m thin-wall segments for a BuildingWall grid cell
    /// based on its 4-neighbor connectivity. Shared between Core physics and Godot rendering.
    /// </summary>
    public static void GetThinWallSegments(WorldGrid world, int gx, int gy, List<Box2D> output)
    {
        var cs = world.CellSize;
        var cMinX = gx * cs - world.WorldWidth * 0.5f;
        var cMaxX = cMinX + cs;
        var cMinZ = gy * cs - world.WorldHeight * 0.5f;
        var cMaxZ = cMinZ + cs;
        var cx = (cMinX + cMaxX) * 0.5f;
        var cz = (cMinZ + cMaxZ) * 0.5f;
        const float half = ThinWallHalfThickness;

        var connL = world.GetCell(gx - 1, gy) == CellType.BuildingWall;
        var connR = world.GetCell(gx + 1, gy) == CellType.BuildingWall;
        var connU = world.GetCell(gx, gy - 1) == CellType.BuildingWall;
        var connD = world.GetCell(gx, gy + 1) == CellType.BuildingWall;

        if (!connL && !connR && !connU && !connD)
        {
            output.Add(new Box2D(cx - half, cx + half, cz - half, cz + half));
            return;
        }

        if (connL || connR)
        {
            output.Add(new Box2D(
                connL ? cMinX : cx - half,
                connR ? cMaxX : cx + half,
                cz - half,
                cz + half));
        }

        if (connU || connD)
        {
            output.Add(new Box2D(
                cx - half,
                cx + half,
                connU ? cMinZ : cz - half,
                connD ? cMaxZ : cz + half));
        }
    }

    /// <summary>
    /// Builds cell-indexed 2D AABB colliders for large decorative and searchable furniture.
    /// Skips carpets/desk lamps and guards every exterior doorway against accidental blockage.
    /// </summary>
    public static Dictionary<GridPos, List<Box2D>> BuildFurnitureColliders(WorldGrid world, WorldPreset preset)
    {
        var map = new Dictionary<GridPos, List<Box2D>>();
        var doorCenters = new List<Vec2>();
        foreach (var eb in preset.EnterableBuildings)
            foreach (var d in eb.Doors)
                doorCenters.Add(world.GridToWorldCenter(new GridPos(d.X, d.Y)));

        foreach (var eb in preset.EnterableBuildings)
        {
            var minW = world.GridToWorldCenter(new GridPos(eb.X, eb.Y));
            var maxW = world.GridToWorldCenter(new GridPos(eb.X + eb.W - 1, eb.Y + eb.H - 1));
            var roomCenter = (minW + maxW) * 0.5f;

            foreach (var prop in eb.Props)
            {
                if (!TryGetHalfExtents(prop.AssetId, out var hx, out var hz)) continue;
                var center = new Vec2(roomCenter.X + prop.OffsetX, roomCenter.Z + prop.OffsetY);
                AddColliderIfClearOfDoors(world, map, doorCenters, center, hx, hz, prop.YawDeg);
            }
        }

        foreach (var loot in preset.LootSpawns)
        {
            if (string.IsNullOrWhiteSpace(loot.AssetId) || !loot.AssetId.StartsWith("furn_", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!TryGetHalfExtents(loot.AssetId, out var hx, out var hz)) continue;
            var center = world.GridToWorldCenter(new GridPos(loot.X, loot.Y));
            AddColliderIfClearOfDoors(world, map, doorCenters, center, hx, hz, loot.YawDeg);
        }

        return map;
    }

    private static void AddColliderIfClearOfDoors(
        WorldGrid world,
        Dictionary<GridPos, List<Box2D>> map,
        List<Vec2> doorCenters,
        Vec2 center,
        float hx,
        float hz,
        float yawDeg)
    {
        var yawRad = yawDeg * (MathF.PI / 180f);
        if (MathF.Abs(MathF.Sin(yawRad)) > 0.7f)
            (hx, hz) = (hz, hx);

        var box = new Box2D(center.X - hx, center.X + hx, center.Z - hz, center.Z + hz);

        // Guard exterior doorways so furniture never traps the player or blocks navigation
        const float minDoorSq = DoorProtectionRadius * DoorProtectionRadius;
        foreach (var door in doorCenters)
        {
            var cx = System.Math.Clamp(door.X, box.MinX, box.MaxX);
            var cz = System.Math.Clamp(door.Z, box.MinZ, box.MaxZ);
            var dx = door.X - cx;
            var dz = door.Z - cz;
            if (dx * dx + dz * dz < minDoorSq) return;
        }

        var gMin = world.WorldToGrid(new Vec2(box.MinX, box.MinZ));
        var gMax = world.WorldToGrid(new Vec2(box.MaxX, box.MaxZ));
        for (var gy = gMin.Y; gy <= gMax.Y; gy++)
        {
            for (var gx = gMin.X; gx <= gMax.X; gx++)
            {
                if (!world.InBounds(gx, gy)) continue;
                var key = new GridPos(gx, gy);
                if (!map.TryGetValue(key, out var list))
                {
                    list = [];
                    map[key] = list;
                }
                list.Add(box);
            }
        }
    }

    private static bool TryGetHalfExtents(string assetId, out float hx, out float hz)
    {
        switch (assetId)
        {
            case "prop_bed_king": hx = 0.74f; hz = 0.86f; return true;
            case "prop_bed_single": hx = 0.44f; hz = 0.82f; return true;
            case "prop_bed_bunk": hx = 0.48f; hz = 0.82f; return true;
            case "prop_couch": hx = 0.74f; hz = 0.36f; return true;
            case "prop_couch_l": hx = 0.72f; hz = 0.62f; return true;
            case "prop_table": hx = 0.54f; hz = 0.42f; return true;
            case "prop_oven":
            case "prop_sink":
            case "prop_washer": hx = 0.34f; hz = 0.32f; return true;
            case "prop_bath_sink": hx = 0.28f; hz = 0.26f; return true;
            case "prop_chair":
            case "prop_toilet":
            case "prop_plant":
            case "prop_lamp_floor": hx = 0.24f; hz = 0.24f; return true;
            case "furn_wardrobe":
            case "furn_dresser":
            case "furn_tool_cabinet":
            case "furn_med_cabinet":
            case "furn_bookshelf": hx = 0.42f; hz = 0.28f; return true;
            case "furn_fridge": hx = 0.34f; hz = 0.34f; return true;
            case "furn_shelf": hx = 0.54f; hz = 0.26f; return true;
            case "furn_nightstand": hx = 0.25f; hz = 0.24f; return true;
            default: hx = 0f; hz = 0f; return false;
        }
    }
}
