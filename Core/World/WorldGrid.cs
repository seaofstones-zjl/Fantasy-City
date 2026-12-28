using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.World;

public enum CellType : byte
{
    Empty = 0,
    BoundaryWall = 1,
    Cover = 2,
    BaseZone = 3,
    Road = 4,
    Sidewalk = 5,
    IndoorFloor = 6,
    BuildingWall = 7
}

public sealed class WorldGrid
{
    private readonly CellType[] _cells;
    private readonly BuildingState?[] _buildings;
    private readonly List<EnterableBuildingDef> _enterableBuildings;
    private readonly List<DistrictZoneDef> _districts;
    private readonly List<CoverBlockDef> _coverBlocks;
    private readonly Dictionary<GridPos, List<Box2D>> _furnitureCollidersByCell;
    private readonly List<Box2D> _wallSegScratch = new(4);

    public string PresetId { get; }
    public int Width { get; }
    public int Height { get; }
    public float CellSize { get; }
    public float WorldWidth => Width * CellSize;
    public float WorldHeight => Height * CellSize;
    public GridPos BaseCenter { get; }
    public int SpawnMargin { get; }
    public int GridVersion { get; private set; } = 1;
    public Vec2 BaseCenterWorld => GridToWorldCenter(BaseCenter);
    public IReadOnlyList<EnterableBuildingDef> EnterableBuildings => _enterableBuildings;
    public IReadOnlyList<DistrictZoneDef> Districts => _districts;
    public IReadOnlyList<CoverBlockDef> CoverBlocks => _coverBlocks;

    public WorldGrid(WorldPreset preset)
    {
        preset.Validate();
        UrbanCityGenerator.PopulatePreset(preset);
        PresetId = preset.Id;
        Width = preset.Width;
        Height = preset.Height;
        CellSize = preset.CellSize;
        BaseCenter = new GridPos(preset.BaseCenterX, preset.BaseCenterY);
        SpawnMargin = System.Math.Max(1, preset.SpawnMargin);
        _cells = new CellType[Width * Height];
        _buildings = new BuildingState?[Width * Height];
        _enterableBuildings = preset.EnterableBuildings.ToList();
        _districts = preset.Districts.ToList();
        _coverBlocks = preset.CoverBlocks.ToList();

        BuildFromPreset(preset);
        _furnitureCollidersByCell = InteriorCollisionHelper.BuildFurnitureColliders(this, preset);
    }

    public void GetThinWallSegments(int gx, int gy, List<Box2D> output) =>
        InteriorCollisionHelper.GetThinWallSegments(this, gx, gy, output);

    public IReadOnlyList<Box2D>? GetFurnitureCollidersAt(int gx, int gy) =>
        _furnitureCollidersByCell.TryGetValue(new GridPos(gx, gy), out var list) ? list : null;

    private void BuildFromPreset(WorldPreset preset)
    {
        var roadRows = preset.RoadRows.ToHashSet();
        var roadCols = preset.RoadCols.ToHashSet();

        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                if (x == 0 || y == 0 || x == Width - 1 || y == Height - 1)
                {
                    SetCell(x, y, CellType.BoundaryWall);
                    continue;
                }

                var dx = x - preset.BaseCenterX;
                var dy = y - preset.BaseCenterY;
                if (dx * dx + dy * dy <= preset.BaseClearRadius * preset.BaseClearRadius)
                {
                    SetCell(x, y, CellType.BaseZone);
                }
                else if (roadRows.Contains(y) || roadCols.Contains(x))
                {
                    SetCell(x, y, CellType.Road);
                }
                else if (roadRows.Contains(y - 1) || roadRows.Contains(y + 1)
                         || roadCols.Contains(x - 1) || roadCols.Contains(x + 1))
                {
                    SetCell(x, y, CellType.Sidewalk);
                }
            }
        }

        foreach (var block in preset.CoverBlocks)
        {
            for (var dy = 0; dy < block.H; dy++)
            {
                for (var dx = 0; dx < block.W; dx++)
                {
                    var gx = block.X + dx;
                    var gy = block.Y + dy;
                    if (!InBounds(gx, gy) || gx <= 0 || gy <= 0 || gx >= Width - 1 || gy >= Height - 1)
                        continue;

                    var distX = gx - preset.BaseCenterX;
                    var distY = gy - preset.BaseCenterY;
                    if (distX * distX + distY * distY < preset.BaseClearRadius * preset.BaseClearRadius)
                        continue;

                    SetCell(gx, gy, CellType.Cover);
                }
            }
        }

        foreach (var eb in preset.EnterableBuildings)
        {
            var doorSet = eb.Doors.Select(d => new GridPos(d.X, d.Y)).ToHashSet();
            for (var dy = 0; dy < eb.H; dy++)
            {
                for (var dx = 0; dx < eb.W; dx++)
                {
                    var gx = eb.X + dx;
                    var gy = eb.Y + dy;
                    if (!InBounds(gx, gy) || gx <= 0 || gy <= 0 || gx >= Width - 1 || gy >= Height - 1) continue;
                    var isBorder = dx == 0 || dy == 0 || dx == eb.W - 1 || dy == eb.H - 1;
                    if (isBorder && !doorSet.Contains(new GridPos(gx, gy)))
                        SetCell(gx, gy, CellType.BuildingWall);
                    else
                        SetCell(gx, gy, CellType.IndoorFloor);
                }
            }

            foreach (var iw in eb.InteriorWalls)
            {
                if (!InBounds(iw.X, iw.Y) || doorSet.Contains(new GridPos(iw.X, iw.Y))) continue;
                SetCell(iw.X, iw.Y, CellType.BuildingWall);
            }
        }
    }

    public DistrictZoneDef? FindDistrictContaining(Vec2 worldPos)
    {
        var gp = WorldToGrid(worldPos);
        foreach (var d in _districts)
        {
            if (gp.X >= d.X && gp.X < d.X + d.W && gp.Y >= d.Y && gp.Y < d.Y + d.H)
                return d;
        }
        return null;
    }

    public SubRoomDef? FindSubRoomContaining(Vec2 worldPos)
    {
        var gx = (worldPos.X + WorldWidth * 0.5f) / CellSize;
        var gy = (worldPos.Z + WorldHeight * 0.5f) / CellSize;
        foreach (var eb in _enterableBuildings)
        {
            foreach (var sr in eb.SubRooms)
            {
                if (gx >= sr.X && gx <= sr.X + sr.W && gy >= sr.Y && gy <= sr.Y + sr.H)
                    return sr;
            }
        }
        return null;
    }

    public EnterableBuildingDef? FindBuildingContaining(Vec2 worldPos, float doorwayMarginCells = 0.0f)
    {
        var gx = (worldPos.X + WorldWidth * 0.5f) / CellSize;
        var gy = (worldPos.Z + WorldHeight * 0.5f) / CellSize;
        foreach (var eb in _enterableBuildings)
        {
            if (gx >= eb.X - doorwayMarginCells && gx <= eb.X + eb.W + doorwayMarginCells &&
                gy >= eb.Y - doorwayMarginCells && gy <= eb.Y + eb.H + doorwayMarginCells)
            {
                return eb;
            }
        }
        return null;
    }

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public CellType GetCell(int x, int y) =>
        InBounds(x, y) ? _cells[y * Width + x] : CellType.BoundaryWall;

    public BuildingState? GetBuildingAt(int x, int y) =>
        InBounds(x, y) ? _buildings[y * Width + x] : null;

    public void SetBuildingAt(int x, int y, BuildingState? building)
    {
        if (!InBounds(x, y)) return;
        _buildings[y * Width + x] = building;
        GridVersion++;
    }

    public void ClearAllBuildings()
    {
        Array.Clear(_buildings, 0, _buildings.Length);
        GridVersion++;
    }

    public bool IsTerrainSolid(int x, int y)
    {
        var type = GetCell(x, y);
        return type is CellType.BoundaryWall or CellType.Cover or CellType.BuildingWall;
    }

    public bool IsSolid(int x, int y) => IsSolidFor(x, y, isPlayer: false);

    public bool IsSolidFor(int x, int y, bool isPlayer)
    {
        if (IsTerrainSolid(x, y)) return true;
        var b = GetBuildingAt(x, y);
        if (b is null || b.IsDestroyed) return false;
        return isPlayer ? b.Config.BlocksMovement : b.Config.BlocksZombie;
    }

    public float GetBreakCost(int x, int y)
    {
        if (IsTerrainSolid(x, y))
        {
            return float.PositiveInfinity;
        }

        var b = GetBuildingAt(x, y);
        if (b is not null && !b.IsDestroyed)
        {
            return System.Math.Max(1f, b.Config.BreakCost);
        }

        return 1f;
    }

    public GridPos WorldToGrid(Vec2 worldPos) =>
        new(
            (int)MathF.Floor((worldPos.X + WorldWidth * 0.5f) / CellSize),
            (int)MathF.Floor((worldPos.Z + WorldHeight * 0.5f) / CellSize));

    public Vec2 GridToWorldCenter(GridPos pos) =>
        new(
            (pos.X + 0.5f) * CellSize - WorldWidth * 0.5f,
            (pos.Y + 0.5f) * CellSize - WorldHeight * 0.5f);

    public Vec2 ResolveCircleMovement(Vec2 currentPos, Vec2 desiredPos, float radius, bool isPlayer = false)
    {
        var resolved = desiredPos;
        var minX = -WorldWidth * 0.5f + CellSize + radius;
        var maxX = WorldWidth * 0.5f - CellSize - radius;
        var minZ = -WorldHeight * 0.5f + CellSize + radius;
        var maxZ = WorldHeight * 0.5f - CellSize - radius;
        resolved = new Vec2(System.Math.Clamp(resolved.X, minX, maxX), System.Math.Clamp(resolved.Z, minZ, maxZ));

        for (var pass = 0; pass < 2; pass++)
        {
            var centerGrid = WorldToGrid(resolved);
            var cellSpan = (int)MathF.Ceiling(radius / CellSize) + 1;

            for (var gy = centerGrid.Y - cellSpan; gy <= centerGrid.Y + cellSpan; gy++)
            {
                for (var gx = centerGrid.X - cellSpan; gx <= centerGrid.X + cellSpan; gx++)
                {
                    if (GetCell(gx, gy) == CellType.BuildingWall)
                    {
                        _wallSegScratch.Clear();
                        InteriorCollisionHelper.GetThinWallSegments(this, gx, gy, _wallSegScratch);
                        foreach (var seg in _wallSegScratch)
                            resolved = PushOutOfBox(resolved, currentPos, seg, radius);
                    }
                    else if (IsSolidFor(gx, gy, isPlayer))
                    {
                        var cMinX = gx * CellSize - WorldWidth * 0.5f;
                        var cMaxX = cMinX + CellSize;
                        var cMinZ = gy * CellSize - WorldHeight * 0.5f;
                        var cMaxZ = cMinZ + CellSize;
                        resolved = PushOutOfBox(resolved, currentPos, new Box2D(cMinX, cMaxX, cMinZ, cMaxZ), radius);
                    }

                    if (_furnitureCollidersByCell.TryGetValue(new GridPos(gx, gy), out var furns))
                    {
                        foreach (var fBox in furns)
                            resolved = PushOutOfBox(resolved, currentPos, fBox, radius);
                    }
                }
            }
        }

        return new Vec2(System.Math.Clamp(resolved.X, minX, maxX), System.Math.Clamp(resolved.Z, minZ, maxZ));
    }

    private static Vec2 PushOutOfBox(Vec2 resolved, Vec2 currentPos, Box2D box, float radius)
    {
        var closestX = System.Math.Clamp(resolved.X, box.MinX, box.MaxX);
        var closestZ = System.Math.Clamp(resolved.Z, box.MinZ, box.MaxZ);
        var dx = resolved.X - closestX;
        var dz = resolved.Z - closestZ;
        var distSq = dx * dx + dz * dz;

        if (distSq >= radius * radius) return resolved;

        if (distSq > 1e-8f)
        {
            var dist = MathF.Sqrt(distSq);
            var push = radius - dist;
            return new Vec2(resolved.X + (dx / dist) * push, resolved.Z + (dz / dist) * push);
        }

        var boxCenter = new Vec2((box.MinX + box.MaxX) * 0.5f, (box.MinZ + box.MaxZ) * 0.5f);
        var fallback = (currentPos - boxCenter).Normalized();
        if (fallback.LengthSquared < 1e-6f) fallback = Vec2.UnitZ;
        var halfX = (box.MaxX - box.MinX) * 0.5f + radius;
        var halfZ = (box.MaxZ - box.MinZ) * 0.5f + radius;
        return new Vec2(
            MathF.Abs(fallback.X) > MathF.Abs(fallback.Z) ? boxCenter.X + MathF.Sign(fallback.X) * halfX : resolved.X,
            MathF.Abs(fallback.Z) >= MathF.Abs(fallback.X) ? boxCenter.Z + MathF.Sign(fallback.Z) * halfZ : resolved.Z);
    }

    public bool RaycastBlocked(Vec2 origin, Vec2 direction, float maxDistance, out float hitDistance)
    {
        var dir = direction.Normalized();
        if (dir.LengthSquared < 1e-6f || maxDistance <= 0f)
        {
            hitDistance = 0f;
            return false;
        }

        const float step = 0.25f;
        for (var dist = step; dist <= maxDistance; dist += step)
        {
            var grid = WorldToGrid(origin + dir * dist);
            if (IsTerrainSolid(grid.X, grid.Y))
            {
                hitDistance = dist;
                return true;
            }
        }

        var endGrid = WorldToGrid(origin + dir * maxDistance);
        if (IsTerrainSolid(endGrid.X, endGrid.Y))
        {
            hitDistance = maxDistance;
            return true;
        }

        hitDistance = maxDistance;
        return false;
    }

    public List<GridPos> GetEdgeSpawnCells()
    {
        var list = new List<GridPos>();
        int minX, maxX, minY, maxY;
        if (Width > 160 || Height > 160)
        {
            const int ringRadius = 40;
            minX = System.Math.Clamp(BaseCenter.X - ringRadius, 2, Width - 3);
            maxX = System.Math.Clamp(BaseCenter.X + ringRadius, 2, Width - 3);
            minY = System.Math.Clamp(BaseCenter.Y - ringRadius, 2, Height - 3);
            maxY = System.Math.Clamp(BaseCenter.Y + ringRadius, 2, Height - 3);
        }
        else
        {
            minX = SpawnMargin;
            maxX = Width - 1 - SpawnMargin;
            minY = SpawnMargin;
            maxY = Height - 1 - SpawnMargin;
        }

        for (var x = minX; x <= maxX; x++)
        {
            if (!IsTerrainSolid(x, minY)) list.Add(new GridPos(x, minY));
            if (!IsTerrainSolid(x, maxY)) list.Add(new GridPos(x, maxY));
        }

        for (var y = minY + 1; y < maxY; y++)
        {
            if (!IsTerrainSolid(minX, y)) list.Add(new GridPos(minX, y));
            if (!IsTerrainSolid(maxX, y)) list.Add(new GridPos(maxX, y));
        }

        return list;
    }

    private void SetCell(int x, int y, CellType type) => _cells[y * Width + x] = type;
}
