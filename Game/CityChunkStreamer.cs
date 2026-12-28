using Godot;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game;

public partial class CityChunkStreamer : Node3D
{
    public const int ChunkCells = 32;
    private const int LoadRadius = 1;
    private const int UnloadRadius = 2;
    private const int MaxChunksPerFrame = 1;

    private WorldGrid _world = null!;
    private ModelRegistry _models = null!;
    private readonly Dictionary<(int Cx, int Cy), Node3D> _loadedChunks = [];
    private readonly Dictionary<(int Cx, int Cy), List<CoverBlockDef>> _coversByChunk = [];
    private readonly HashSet<GridPos> _modelCoveredCells = [];
    private int _maxChunkX;
    private int _maxChunkY;

    // Shared materials and meshes reused across every streamed chunk
    private StandardMaterial3D _roadMat = null!;
    private StandardMaterial3D _sidewalkMat = null!;
    private StandardMaterial3D _baseMat = null!;
    private StandardMaterial3D _dashMat = null!;
    private StandardMaterial3D _crosswalkMat = null!;
    private StandardMaterial3D _wallBodyMat = null!;
    private StandardMaterial3D _wallCapMat = null!;
    private BoxMesh _tileBox = null!;
    private BoxMesh _dashBox = null!;
    private BoxMesh _unitBox = null!;

    public int LoadedChunkCount => _loadedChunks.Count;

    public void Initialize(WorldGrid world, ModelRegistry models, Vector3 initialPos)
    {
        _world = world;
        _models = models;
        _maxChunkX = (world.Width - 1) / ChunkCells;
        _maxChunkY = (world.Height - 1) / ChunkCells;

        _roadMat = ProceduralTextures.CreateWetAsphaltMaterial(Vector3.One);
        _sidewalkMat = ProceduralTextures.CreateSidewalkMaterial(Vector3.One);
        _baseMat = ProceduralTextures.CreateShelterConcreteMaterial(Vector3.One);
        _dashMat = new StandardMaterial3D { AlbedoColor = new Color(0.84f, 0.68f, 0.24f), Roughness = 0.6f };
        _crosswalkMat = new StandardMaterial3D { AlbedoColor = new Color(0.78f, 0.80f, 0.78f), Roughness = 0.68f };
        _wallBodyMat = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.20f, 0.24f), Roughness = 0.72f };
        _wallCapMat = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.14f, 0.18f), Roughness = 0.78f };
        _tileBox = new BoxMesh { Size = new Vector3(world.CellSize, 0.03f, world.CellSize) };
        _dashBox = new BoxMesh { Size = new Vector3(0.14f, 0.01f, 1.0f) };
        _unitBox = new BoxMesh { Size = Vector3.One };

        IndexCoverBlocks();
        ForceSyncAround(initialPos);
    }

    public void ForceSyncAround(Vector3 worldPos)
    {
        var (pcx, pcy) = WorldToChunk(worldPos);
        UnloadFarChunks(pcx, pcy);
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var cx = pcx + dx;
                var cy = pcy + dy;
                if (cx < 0 || cy < 0 || cx > _maxChunkX || cy > _maxChunkY) continue;
                if (!_loadedChunks.ContainsKey((cx, cy))) BuildChunk(cx, cy);
            }
        }
    }

    public void UpdateStreaming(Vector3 playerPos)
    {
        var (pcx, pcy) = WorldToChunk(playerPos);
        UnloadFarChunks(pcx, pcy);

        var pending = new List<(int Cx, int Cy, int DistSq)>();
        for (var dy = -LoadRadius; dy <= LoadRadius; dy++)
        {
            for (var dx = -LoadRadius; dx <= LoadRadius; dx++)
            {
                var cx = pcx + dx;
                var cy = pcy + dy;
                if (cx < 0 || cy < 0 || cx > _maxChunkX || cy > _maxChunkY) continue;
                if (_loadedChunks.ContainsKey((cx, cy))) continue;
                pending.Add((cx, cy, dx * dx + dy * dy));
            }
        }

        if (pending.Count == 0) return;
        pending.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
        var buildCount = System.Math.Min(MaxChunksPerFrame, pending.Count);
        for (var i = 0; i < buildCount; i++) BuildChunk(pending[i].Cx, pending[i].Cy);
    }

    private void IndexCoverBlocks()
    {
        _coversByChunk.Clear();
        _modelCoveredCells.Clear();
        foreach (var cb in _world.CoverBlocks)
        {
            var hasAsset = !string.IsNullOrWhiteSpace(cb.AssetId) && _models.HasExternalScene(cb.AssetId);
            if (hasAsset)
            {
                for (var y = cb.Y; y < cb.Y + cb.H; y++)
                    for (var x = cb.X; x < cb.X + cb.W; x++)
                        _modelCoveredCells.Add(new GridPos(x, y));
            }

            var midX = cb.X + cb.W / 2;
            var midY = cb.Y + cb.H / 2;
            var key = (System.Math.Clamp(midX / ChunkCells, 0, _maxChunkX), System.Math.Clamp(midY / ChunkCells, 0, _maxChunkY));
            if (!_coversByChunk.TryGetValue(key, out var list))
            {
                list = [];
                _coversByChunk[key] = list;
            }
            list.Add(cb);
        }
    }

    private void UnloadFarChunks(int pcx, int pcy)
    {
        List<(int, int)>? toUnload = null;
        foreach (var key in _loadedChunks.Keys)
        {
            if (System.Math.Max(System.Math.Abs(key.Cx - pcx), System.Math.Abs(key.Cy - pcy)) > UnloadRadius)
            {
                toUnload ??= [];
                toUnload.Add(key);
            }
        }

        if (toUnload is null) return;
        foreach (var key in toUnload)
        {
            _loadedChunks[key].QueueFree();
            _loadedChunks.Remove(key);
        }
    }

    private void BuildChunk(int cx, int cy)
    {
        var root = new Node3D { Name = $"Chunk_{cx}_{cy}" };
        AddChild(root);
        _loadedChunks[(cx, cy)] = root;

        var x0 = cx * ChunkCells;
        var y0 = cy * ChunkCells;
        var x1 = System.Math.Min(_world.Width, x0 + ChunkCells);
        var y1 = System.Math.Min(_world.Height, y0 + ChunkCells);
        var cellSize = _world.CellSize;

        var roadT = new List<Transform3D>();
        var sideT = new List<Transform3D>();
        var baseT = new List<Transform3D>();
        var dashT = new List<Transform3D>();
        var crosswalkT = new List<Transform3D>();
        var wallBodyT = new List<Transform3D>();
        var wallCapT = new List<Transform3D>();

        for (var y = y0; y < y1; y++)
        {
            for (var x = x0; x < x1; x++)
            {
                var cell = _world.GetCell(x, y);
                if (cell is CellType.Empty or CellType.IndoorFloor or CellType.BuildingWall) continue;

                var pos = _world.GridToWorldCenter(new GridPos(x, y));
                switch (cell)
                {
                    case CellType.Road:
                        roadT.Add(new Transform3D(Basis.Identity, new Vector3(pos.X, 0.015f, pos.Z)));
                        // Clean lane center dashes skipped near intersections (drawn deterministically below)
                        break;
                    case CellType.Sidewalk:
                        sideT.Add(new Transform3D(Basis.Identity, new Vector3(pos.X, 0.015f, pos.Z)));
                        break;
                    case CellType.BaseZone:
                        baseT.Add(new Transform3D(Basis.Identity, new Vector3(pos.X, 0.015f, pos.Z)));
                        break;
                    case CellType.BoundaryWall:
                    case CellType.Cover:
                        if (_modelCoveredCells.Contains(new GridPos(x, y))) break;
                        var h = cell == CellType.BoundaryWall ? 2.6f : 2.1f + ((x + y) % 3) * 0.7f;
                        wallBodyT.Add(new Transform3D(Basis.FromScale(new Vector3(cellSize, h, cellSize)), new Vector3(pos.X, h * 0.5f, pos.Z)));
                        wallCapT.Add(new Transform3D(Basis.FromScale(new Vector3(cellSize + 0.08f, 0.18f, cellSize + 0.08f)), new Vector3(pos.X, h + 0.04f, pos.Z)));
                        break;
                }
            }
        }

        AddDeterministicRoadMarkings(cx, cy, x0, x1, y0, y1, dashT, crosswalkT);

        AddBatch(root, "Road", _tileBox, _roadMat, roadT, castShadow: false);
        AddBatch(root, "Sidewalk", _tileBox, _sidewalkMat, sideT, castShadow: false);
        AddBatch(root, "Base", _tileBox, _baseMat, baseT, castShadow: false);
        AddBatch(root, "Dash", _dashBox, _dashMat, dashT, castShadow: false);
        AddBatch(root, "Crosswalk", _unitBox, _crosswalkMat, crosswalkT, castShadow: false);
        AddBatch(root, "WallBody", _unitBox, _wallBodyMat, wallBodyT, castShadow: true);
        AddBatch(root, "WallCap", _unitBox, _wallCapMat, wallCapT, castShadow: false);

        if (_coversByChunk.TryGetValue((cx, cy), out var covers))
        {
            foreach (var cb in covers)
            {
                if (string.IsNullOrWhiteSpace(cb.AssetId) || !_models.HasExternalScene(cb.AssetId)) continue;
                var minW = _world.GridToWorldCenter(new GridPos(cb.X, cb.Y));
                var maxW = _world.GridToWorldCenter(new GridPos(cb.X + cb.W - 1, cb.Y + cb.H - 1));
                var center = (minW + maxW) * 0.5f;
                var node = _models.InstantiateModel(cb.AssetId);
                node.Position = new Vector3(center.X, 0f, center.Z);
                node.RotationDegrees = new Vector3(0f, cb.YawDeg, 0f);
                root.AddChild(node);
            }
        }

        // Unlit decorative corner crosswalk & streetlamp pole at intersections (zero OmniLight GPU cost)
        if (cx % 2 == 0 && cy % 2 == 0 && !(cx == _world.BaseCenter.X / ChunkCells && cy == _world.BaseCenter.Y / ChunkCells))
        {
            var corner = _world.GridToWorldCenter(new GridPos(cx * ChunkCells + 4, cy * ChunkCells + 4));
            if (_models.HasExternalScene("street_manhole"))
            {
                var mh = _models.InstantiateModel("street_manhole");
                mh.Position = new Vector3(corner.X - 3.5f, 0f, corner.Z - 3.5f);
                root.AddChild(mh);
            }
            if (_models.HasExternalScene("street_planter"))
            {
                var pl = _models.InstantiateModel("street_planter");
                pl.Position = new Vector3(corner.X + 0.8f, 0f, corner.Z + 0.8f);
                root.AddChild(pl);
            }
        }
    }

    private void AddDeterministicRoadMarkings(int cx, int cy, int x0, int x1, int y0, int y1, List<Transform3D> dashT, List<Transform3D> crosswalkT)
    {
        var cs = _world.CellSize;
        var allCenters = MetroCityGenerator.MainRoadCenters.Concat(MetroCityGenerator.SecondaryRoadCenters).OrderBy(v => v).ToArray();
        int HalfRoad(int c) => MetroCityGenerator.MainRoadCenters.Contains(c) ? 3 : 2;
        bool IsCrossroadCell(int gx, int gy) => allCenters.Any(c => gx >= c - HalfRoad(c) && gx <= c + HalfRoad(c) - 1) &&
                                                allCenters.Any(c => gy >= c - HalfRoad(c) && gy <= c + HalfRoad(c) - 1);

        // 1. Vertical yellow center dashes along every road column inside this chunk
        foreach (var rc in allCenters)
        {
            var half = HalfRoad(rc);
            if (rc < x0 || rc >= x1) continue;
            var worldX = rc * cs - _world.WorldWidth * 0.5f;
            for (var gy = y0; gy < y1; gy += 2)
            {
                if (gy < 6 || gy > _world.Height - 7) continue;
                if (IsCrossroadCell(rc, gy) || IsCrossroadCell(rc, gy - 1) || IsCrossroadCell(rc, gy + 1)) continue;
                if (_world.GetCell(rc, gy) != CellType.Road || _world.GetCell(rc - 1, gy) != CellType.Road) continue;
                var worldZ = (gy + 0.5f) * cs - _world.WorldHeight * 0.5f;
                dashT.Add(new Transform3D(Basis.Identity, new Vector3(worldX, 0.036f, worldZ)));
            }
            _ = half;
        }

        // 2. Horizontal yellow center dashes along every road row inside this chunk
        foreach (var rr in allCenters)
        {
            if (rr < y0 || rr >= y1) continue;
            var worldZ = rr * cs - _world.WorldHeight * 0.5f;
            for (var gx = x0; gx < x1; gx += 2)
            {
                if (gx < 6 || gx > _world.Width - 7) continue;
                if (IsCrossroadCell(gx, rr) || IsCrossroadCell(gx - 1, rr) || IsCrossroadCell(gx + 1, rr)) continue;
                if (_world.GetCell(gx, rr) != CellType.Road || _world.GetCell(gx, rr - 1) != CellType.Road) continue;
                var worldX = (gx + 0.5f) * cs - _world.WorldWidth * 0.5f;
                dashT.Add(new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), new Vector3(worldX, 0.036f, worldZ)));
            }
        }

        // 3. Crisp parallel zebra crosswalk bars on all 4 sides of the chunk's intersection center
        var center = (cx * ChunkCells);
        var centerY = (cy * ChunkCells);
        if (!allCenters.Contains(center) || !allCenters.Contains(centerY)) return;
        if (System.Math.Abs(center - _world.BaseCenter.X) < 12 && System.Math.Abs(centerY - _world.BaseCenter.Y) < 12) return;

        var hx = HalfRoad(center);
        var hy = HalfRoad(centerY);
        var ix = center * cs - _world.WorldWidth * 0.5f;
        var iz = centerY * cs - _world.WorldHeight * 0.5f;
        var roadSpanX = hx * 2 * cs;
        var roadSpanZ = hy * 2 * cs;

        // North & South zebra approaches (bars aligned along Z)
        for (var off = -roadSpanX * 0.5f + 0.65f; off <= roadSpanX * 0.5f - 0.55f; off += 1.05f)
        {
            crosswalkT.Add(new Transform3D(Basis.FromScale(new Vector3(0.46f, 0.01f, 1.85f)), new Vector3(ix + off, 0.037f, iz - hy * cs - 1.1f)));
            crosswalkT.Add(new Transform3D(Basis.FromScale(new Vector3(0.46f, 0.01f, 1.85f)), new Vector3(ix + off, 0.037f, iz + hy * cs + 1.1f)));
        }
        // West & East zebra approaches (bars aligned along X)
        for (var off = -roadSpanZ * 0.5f + 0.65f; off <= roadSpanZ * 0.5f - 0.55f; off += 1.05f)
        {
            crosswalkT.Add(new Transform3D(Basis.FromScale(new Vector3(1.85f, 0.01f, 0.46f)), new Vector3(ix - hx * cs - 1.1f, 0.037f, iz + off)));
            crosswalkT.Add(new Transform3D(Basis.FromScale(new Vector3(1.85f, 0.01f, 0.46f)), new Vector3(ix + hx * cs + 1.1f, 0.037f, iz + off)));
        }
    }

    private (int Cx, int Cy) WorldToChunk(Vector3 pos)
    {
        var gp = _world.WorldToGrid(new Vec2(pos.X, pos.Z));
        return (
            System.Math.Clamp(gp.X / ChunkCells, 0, _maxChunkX),
            System.Math.Clamp(gp.Y / ChunkCells, 0, _maxChunkY));
    }

    private static void AddBatch(Node3D parent, string name, Mesh mesh, Material material, List<Transform3D> transforms, bool castShadow)
    {
        if (transforms.Count == 0) return;
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = transforms.Count
        };
        for (var i = 0; i < transforms.Count; i++) mm.SetInstanceTransform(i, transforms[i]);
        parent.AddChild(new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = material,
            CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
        });
    }
}
