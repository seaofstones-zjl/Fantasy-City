using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game;

public partial class UrbanInteriorLayer : Node3D
{
    private const float LoadRadiusMeters = 65f;
    private const float UnloadRadiusMeters = 76f;
    private const float PropsVisibleRadiusMeters = 46f;
    private const int MaxBuildingsPerFrame = 1;
    private const float WallHeight = 2.35f;
    private const float WallThick = InteriorCollisionHelper.ThinWallThickness;
    private const float WallHalf = InteriorCollisionHelper.ThinWallHalfThickness;

    private sealed class BuildingViewHandle
    {
        public required EnterableBuildingDef Def;
        public required Vec2 CenterWorld;
        public required Node3D Root;
        public required Node3D Roof;
        public required Node3D PropsRoot;
        public required Node3D FrontDetailsRoot;
        public MultiMeshInstance3D? FrontWalls;
        public MultiMeshInstance3D? FrontCaps;
    }

    private WorldGrid _world = null!;
    private ModelRegistry _models = null!;
    private PzBuildingDetails _details = null!;
    private bool _streamingEnabled;
    private readonly Dictionary<string, BuildingViewHandle> _views = [];
    private readonly Dictionary<string, Vec2> _buildingCenters = [];
    private readonly Dictionary<string, (Vector3 CenterA, Vector3 CenterB, Color Color)> _roomLightInfo = [];
    private readonly Dictionary<string, StandardMaterial3D> _floorMatCache = [];
    private readonly Dictionary<string, StandardMaterial3D> _roofMatCache = [];
    private readonly Dictionary<string, StandardMaterial3D> _wallMatCache = [];
    private readonly Dictionary<string, StandardMaterial3D> _cutawayMatCache = [];

    private StandardMaterial3D _capMat = null!;
    private StandardMaterial3D _thresholdMat = null!;
    private StandardMaterial3D _roofInnerMat = null!;
    private BoxMesh _unitBox = null!;
    private OmniLight3D _activeLightA = null!;
    private OmniLight3D _activeLightB = null!;
    private string? _activeRoomId;

    public int LoadedBuildingCount => _views.Count;

    public void BuildInteriors(WorldGrid world, ModelRegistry models)
    {
        if (world.EnterableBuildings.Count == 0) return;

        _world = world;
        _models = models;
        _streamingEnabled = world.Width > 160;

        _activeLightA = new OmniLight3D { Name = "ActiveRoomLightA", LightEnergy = 3.8f, OmniRange = 13.5f, OmniAttenuation = 1.25f, ShadowEnabled = false, Visible = false };
        _activeLightB = new OmniLight3D { Name = "ActiveRoomLightB", LightEnergy = 3.2f, OmniRange = 11.5f, OmniAttenuation = 1.25f, ShadowEnabled = false, Visible = false };
        AddChild(_activeLightA);
        AddChild(_activeLightB);

        _capMat = new StandardMaterial3D { AlbedoColor = new Color(0.14f, 0.15f, 0.18f), Roughness = 0.72f };
        _details = new PzBuildingDetails();
        _thresholdMat = new StandardMaterial3D { AlbedoColor = new Color(0.46f, 0.34f, 0.20f), Roughness = 0.85f };
        _roofInnerMat = new StandardMaterial3D { AlbedoColor = new Color(0.11f, 0.12f, 0.14f), Roughness = 0.85f };
        _unitBox = new BoxMesh { Size = Vector3.One };

        _buildingCenters.Clear();
        foreach (var b in world.EnterableBuildings)
        {
            var minW = world.GridToWorldCenter(new GridPos(b.X, b.Y));
            var maxW = world.GridToWorldCenter(new GridPos(b.X + b.W - 1, b.Y + b.H - 1));
            _buildingCenters[b.Id] = (minW + maxW) * 0.5f;
        }

        if (!_streamingEnabled)
        {
            foreach (var b in world.EnterableBuildings) BuildSingleBuilding(b);
            return;
        }

        ForceSyncAround(new Vector3(world.BaseCenterWorld.X, 0f, world.BaseCenterWorld.Z));
    }

    public void ForceSyncAround(Vector3 worldPos)
    {
        if (!_streamingEnabled) return;
        var origin = new Vec2(worldPos.X, worldPos.Z);
        UnloadFarBuildings(origin);
        const float loadSq = LoadRadiusMeters * LoadRadiusMeters;
        foreach (var b in _world.EnterableBuildings)
        {
            if (_views.ContainsKey(b.Id)) continue;
            if (Vec2.DistanceSquared(origin, _buildingCenters[b.Id]) <= loadSq)
                BuildSingleBuilding(b);
        }
    }

    public void SyncAll(GameSimulation sim)
    {
        if (_world is null) return;
        var pPos = sim.Player.Position;

        if (_streamingEnabled)
        {
            UnloadFarBuildings(pPos);
            const float loadSq = LoadRadiusMeters * LoadRadiusMeters;
            var built = 0;
            foreach (var b in _world.EnterableBuildings)
            {
                if (_views.ContainsKey(b.Id)) continue;
                if (Vec2.DistanceSquared(pPos, _buildingCenters[b.Id]) <= loadSq)
                {
                    BuildSingleBuilding(b);
                    if (++built >= MaxBuildingsPerFrame) break;
                }
            }
        }

        const float propsSq = PropsVisibleRadiusMeters * PropsVisibleRadiusMeters;
        foreach (var h in _views.Values)
            h.PropsRoot.Visible = Vec2.DistanceSquared(pPos, h.CenterWorld) <= propsSq;

        var inside = sim.World.FindBuildingContaining(pPos, doorwayMarginCells: 0.7f);
        var nextId = inside?.Id;
        if (string.Equals(nextId, _activeRoomId, StringComparison.Ordinal)) return;
        _activeRoomId = nextId;

        foreach (var (id, h) in _views)
        {
            var isCurrent = string.Equals(id, nextId, StringComparison.Ordinal);
            h.Roof.Visible = !isCurrent;
            if (h.FrontWalls is not null)
            {
                h.FrontWalls.MaterialOverride = isCurrent ? GetCutawayMaterial(h.Def.Theme) : GetWallMaterial(h.Def.Theme);
                h.FrontWalls.CastShadow = isCurrent ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;
            }
            if (h.FrontCaps is not null)
                h.FrontCaps.Visible = !isCurrent;
            h.FrontDetailsRoot.Visible = !isCurrent;
        }

        if (nextId is not null && _roomLightInfo.TryGetValue(nextId, out var info))
        {
            _activeLightA.Position = info.CenterA;
            _activeLightA.LightColor = info.Color;
            _activeLightA.Visible = true;
            _activeLightB.Position = info.CenterB;
            _activeLightB.LightColor = info.Color;
            _activeLightB.Visible = true;
        }
        else if (_activeLightA is not null)
        {
            _activeLightA.Visible = false;
            _activeLightB.Visible = false;
        }
    }

    private void UnloadFarBuildings(Vec2 playerPos)
    {
        const float unloadSq = UnloadRadiusMeters * UnloadRadiusMeters;
        List<string>? toRemove = null;
        foreach (var (id, h) in _views)
        {
            if (Vec2.DistanceSquared(playerPos, h.CenterWorld) > unloadSq)
            {
                toRemove ??= [];
                toRemove.Add(id);
            }
        }
        if (toRemove is null) return;
        foreach (var id in toRemove)
        {
            _views[id].Root.QueueFree();
            _views.Remove(id);
            _roomLightInfo.Remove(id);
            if (_activeRoomId == id) _activeRoomId = null;
        }
    }

    private void BuildSingleBuilding(EnterableBuildingDef b)
    {
        var cs = _world.CellSize;
        var minW = _world.GridToWorldCenter(new GridPos(b.X, b.Y));
        var maxW = _world.GridToWorldCenter(new GridPos(b.X + b.W - 1, b.Y + b.H - 1));
        var center = _buildingCenters[b.Id];
        var spanW = (b.W - 1.0f) * cs;
        var spanH = (b.H - 1.0f) * cs;

        var roomRoot = new Node3D { Name = $"Room_{b.Id}" };
        AddChild(roomRoot);

        // Merge contiguous thin-wall runs to eliminate semi-transparent seam stripes & corner double-alpha
        var backWallT = new List<Transform3D>();
        var backCapT = new List<Transform3D>();
        var frontWallT = new List<Transform3D>();
        var frontCapT = new List<Transform3D>();
        BuildMergedThinWalls(b, backWallT, backCapT, frontWallT, frontCapT);

        var isCurrent = string.Equals(b.Id, _activeRoomId, StringComparison.Ordinal);
        var wallMat = GetWallMaterial(b.Theme);
        var cutMat = GetCutawayMaterial(b.Theme);
        AddBatch(roomRoot, "BackWalls", _unitBox, wallMat, backWallT, castShadow: true);
        AddBatch(roomRoot, "BackCaps", _unitBox, _capMat, backCapT, castShadow: false);
        var frontWallsNode = AddBatch(roomRoot, "FrontWalls", _unitBox, isCurrent ? cutMat : wallMat, frontWallT, castShadow: !isCurrent);
        var frontCapsNode = AddBatch(roomRoot, "FrontCaps", _unitBox, _capMat, frontCapT, castShadow: false);
        if (frontCapsNode is not null) frontCapsNode.Visible = !isCurrent;

        // Exact base floor fitted flush inside the 0.25m outer thin-wall centerlines
        roomRoot.AddChild(new MeshInstance3D
        {
            Name = "Floor",
            Mesh = _unitBox,
            Scale = new Vector3(spanW, 0.04f, spanH),
            Position = new Vector3(center.X, 0.024f, center.Z),
            MaterialOverride = GetFloorMaterial(b.Theme),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });

        // Sub-room floors clamped strictly inside outer thin walls (zero bleed outside!)
        var clampMinX = minW.X + WallHalf;
        var clampMaxX = maxW.X - WallHalf;
        var clampMinZ = minW.Z + WallHalf;
        var clampMaxZ = maxW.Z - WallHalf;
        foreach (var sr in b.SubRooms)
        {
            var srMin = _world.GridToWorldCenter(new GridPos(sr.X, sr.Y));
            var srMax = _world.GridToWorldCenter(new GridPos(sr.X + sr.W - 1, sr.Y + sr.H - 1));
            var x0 = MathF.Max(clampMinX, srMin.X - cs * 0.5f);
            var x1 = MathF.Min(clampMaxX, srMax.X + cs * 0.5f);
            var z0 = MathF.Max(clampMinZ, srMin.Z - cs * 0.5f);
            var z1 = MathF.Min(clampMaxZ, srMax.Z + cs * 0.5f);
            if (x1 <= x0 + 0.05f || z1 <= z0 + 0.05f) continue;

            roomRoot.AddChild(new MeshInstance3D
            {
                Mesh = _unitBox,
                Scale = new Vector3(x1 - x0, 0.042f, z1 - z0),
                Position = new Vector3((x0 + x1) * 0.5f, 0.026f, (z0 + z1) * 0.5f),
                MaterialOverride = GetFloorMaterial(sr.Theme),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }

        // Slim directional doorway threshold mats aligned to the 0.25m outer wall
        foreach (var d in b.Doors)
        {
            var dp = _world.GridToWorldCenter(new GridPos(d.X, d.Y));
            var isHorizontalWall = d.Y == b.Y || d.Y == b.Y + b.H - 1;
            var matScale = isHorizontalWall ? new Vector3(cs * 0.90f, 0.045f, 0.48f) : new Vector3(0.48f, 0.045f, cs * 0.90f);
            roomRoot.AddChild(new MeshInstance3D
            {
                Mesh = _unitBox,
                Scale = matScale,
                Position = new Vector3(dp.X, 0.028f, dp.Z),
                MaterialOverride = _thresholdMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }

        var propsRoot = new Node3D { Name = "PropsRoot" };
        roomRoot.AddChild(propsRoot);
        foreach (var prop in b.Props)
        {
            var node = _models.InstantiateModel(prop.AssetId);
            node.Position = new Vector3(center.X + prop.OffsetX, 0.04f, center.Z + prop.OffsetY);
            node.RotationDegrees = new Vector3(0f, prop.YawDeg, 0f);
            propsRoot.AddChild(node);
        }

        _roomLightInfo[b.Id] = (
            new Vector3(center.X - spanW * 0.24f, 2.1f, center.Z - spanH * 0.16f),
            new Vector3(center.X + spanW * 0.24f, 2.1f, center.Z + spanH * 0.16f),
            GetThemeLightColor(b.Theme));

        // Roof cleanly aligned with outer thin walls + crisp 0.10m cornice overhang
        var roofW = spanW + 0.45f;
        var roofH = spanH + 0.45f;
        var roofRoot = new Node3D { Name = $"Roof_{b.Id}", Visible = !isCurrent };
        roofRoot.AddChild(new MeshInstance3D
        {
            Mesh = _unitBox,
            Scale = new Vector3(roofW, 0.20f, roofH),
            Position = new Vector3(center.X, WallHeight + 0.11f, center.Z),
            MaterialOverride = GetRoofMaterial(b.Theme),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        roofRoot.AddChild(new MeshInstance3D
        {
            Mesh = _unitBox,
            Scale = new Vector3(MathF.Max(1f, roofW - 0.55f), 0.08f, MathF.Max(1f, roofH - 0.55f)),
            Position = new Vector3(center.X, WallHeight + 0.24f, center.Z),
            MaterialOverride = _roofInnerMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        roofRoot.AddChild(new Label3D
        {
            Text = FormatBuildingSign(b.Theme, b.Name),
            Position = new Vector3(center.X, WallHeight + 0.85f, center.Z),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 30,
            PixelSize = 0.011f,
            Modulate = GetSignColor(b.Theme),
            OutlineModulate = new Color(0.04f, 0.05f, 0.07f),
            OutlineSize = 6,
            NoDepthTest = true
        });
        roomRoot.AddChild(roofRoot);

        var frontDetailsRoot = new Node3D { Name = "FrontDetails", Visible = !isCurrent };
        roomRoot.AddChild(frontDetailsRoot);
        _details.AttachBuildingDetails(_world, b, roomRoot, roofRoot, frontDetailsRoot, center, spanW, spanH);

        _views[b.Id] = new BuildingViewHandle
        {
            Def = b,
            CenterWorld = center,
            Root = roomRoot,
            Roof = roofRoot,
            PropsRoot = propsRoot,
            FrontDetailsRoot = frontDetailsRoot,
            FrontWalls = frontWallsNode,
            FrontCaps = frontCapsNode
        };
    }

    private StandardMaterial3D GetWallMaterial(string theme)
    {
        if (_wallMatCache.TryGetValue(theme, out var mat)) return mat;
        var col = theme switch
        {
            "apartment" => new Color(0.48f, 0.41f, 0.33f),
            "clinic" => new Color(0.56f, 0.62f, 0.62f),
            "mart" => new Color(0.44f, 0.43f, 0.39f),
            "police" => new Color(0.30f, 0.34f, 0.42f),
            "hardware" => new Color(0.34f, 0.36f, 0.38f),
            _ => new Color(0.36f, 0.32f, 0.28f)
        };
        mat = new StandardMaterial3D { AlbedoColor = col, Roughness = 0.78f };
        _wallMatCache[theme] = mat;
        return mat;
    }

    private StandardMaterial3D GetCutawayMaterial(string theme)
    {
        if (_cutawayMatCache.TryGetValue(theme, out var mat)) return mat;
        var c = GetWallMaterial(theme).AlbedoColor;
        mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(c.R, c.G, c.B, 0.24f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Back,
            Roughness = 0.78f
        };
        _cutawayMatCache[theme] = mat;
        return mat;
    }

    private void BuildMergedThinWalls(
        EnterableBuildingDef b,
        List<Transform3D> backWallT, List<Transform3D> backCapT,
        List<Transform3D> frontWallT, List<Transform3D> frontCapT)
    {
        var cs = _world.CellSize;
        var hasH = new bool[b.W, b.H];
        var isWall = new bool[b.W, b.H];
        for (var dy = 0; dy < b.H; dy++)
            for (var dx = 0; dx < b.W; dx++)
                isWall[dx, dy] = _world.GetCell(b.X + dx, b.Y + dy) == CellType.BuildingWall;

        // 1. Horizontal runs (length >= 2, or single cells with horizontal neighbor)
        for (var dy = 0; dy < b.H; dy++)
        {
            var dx = 0;
            while (dx < b.W)
            {
                if (!isWall[dx, dy]) { dx++; continue; }
                var start = dx;
                while (dx < b.W && isWall[dx, dy]) dx++;
                var end = dx - 1;
                if (end > start)
                {
                    for (var k = start; k <= end; k++) hasH[k, dy] = true;
                    var p0 = _world.GridToWorldCenter(new GridPos(b.X + start, b.Y + dy));
                    var p1 = _world.GridToWorldCenter(new GridPos(b.X + end, b.Y + dy));
                    var extL = (start == 0 || isWall[start - 1, dy]) ? WallHalf : cs * 0.5f;
                    var extR = (end == b.W - 1 || isWall[end + 1, dy]) ? WallHalf : cs * 0.5f;
                    // On perimeter outer walls, stop cleanly at outer corner center + WallHalf
                    if (start > 0 && dy is 0 || start > 0 && dy == b.H - 1) extL = WallHalf;
                    if (end < b.W - 1 && dy is 0 || end < b.W - 1 && dy == b.H - 1) extR = WallHalf;
                    // For interior partitions touching outer wall/door, extend slightly less to keep doorway clean
                    var minX = p0.X - extL;
                    var maxX = p1.X + extR;
                    var isBack = dy == 0;
                    AddWallBox(minX, maxX, p0.Z - WallHalf, p0.Z + WallHalf, isBack ? backWallT : frontWallT, isBack ? backCapT : frontCapT);
                }
            }
        }

        // 2. Vertical runs (retracted at ends where a horizontal wall exists to avoid corner overlap!)
        for (var dx = 0; dx < b.W; dx++)
        {
            var dy = 0;
            while (dy < b.H)
            {
                if (!isWall[dx, dy]) { dy++; continue; }
                var start = dy;
                while (dy < b.H && isWall[dx, dy]) dy++;
                var end = dy - 1;
                if (end > start)
                {
                    var p0 = _world.GridToWorldCenter(new GridPos(b.X + dx, b.Y + start));
                    var p1 = _world.GridToWorldCenter(new GridPos(b.X + dx, b.Y + end));
                    var minZ = hasH[dx, start] ? p0.Z + WallHalf : p0.Z - WallHalf;
                    var maxZ = hasH[dx, end] ? p1.Z - WallHalf : p1.Z + WallHalf;
                    if (maxZ > minZ + 0.02f)
                    {
                        var isBack = dx == 0;
                        AddWallBox(p0.X - WallHalf, p0.X + WallHalf, minZ, maxZ, isBack ? backWallT : frontWallT, isBack ? backCapT : frontCapT);
                    }
                }
                else if (!hasH[dx, start])
                {
                    // Isolated pillar cell
                    var p = _world.GridToWorldCenter(new GridPos(b.X + dx, b.Y + start));
                    var isBack = dx == 0 || start == 0;
                    AddWallBox(p.X - WallHalf, p.X + WallHalf, p.Z - WallHalf, p.Z + WallHalf, isBack ? backWallT : frontWallT, isBack ? backCapT : frontCapT);
                }
            }
        }
    }

    private static void AddWallBox(float minX, float maxX, float minZ, float maxZ, List<Transform3D> wallT, List<Transform3D> capT)
    {
        var sx = maxX - minX;
        var sz = maxZ - minZ;
        var wx = (minX + maxX) * 0.5f;
        var wz = (minZ + maxZ) * 0.5f;
        wallT.Add(new Transform3D(Basis.FromScale(new Vector3(sx, WallHeight, sz)), new Vector3(wx, WallHeight * 0.5f, wz)));
        capT.Add(new Transform3D(Basis.FromScale(new Vector3(sx + 0.03f, 0.10f, sz + 0.03f)), new Vector3(wx, WallHeight + 0.02f, wz)));
    }

    private StandardMaterial3D GetFloorMaterial(string theme)
    {
        if (_floorMatCache.TryGetValue(theme, out var mat)) return mat;
        mat = theme switch
        {
            "apartment" or "living" => new() { AlbedoColor = new Color(0.40f, 0.29f, 0.20f), Roughness = 0.72f },
            "bedroom" => new() { AlbedoColor = new Color(0.44f, 0.31f, 0.22f), Roughness = 0.76f },
            "kitchen" => new() { AlbedoColor = new Color(0.50f, 0.52f, 0.50f), Roughness = 0.45f },
            "pharmacy" => new() { AlbedoColor = new Color(0.62f, 0.70f, 0.70f), Roughness = 0.38f },
            "clinic" => new() { AlbedoColor = new Color(0.56f, 0.62f, 0.64f), Roughness = 0.42f },
            "mart" => new() { AlbedoColor = new Color(0.48f, 0.45f, 0.38f), Roughness = 0.50f },
            "police" => new() { AlbedoColor = new Color(0.30f, 0.34f, 0.40f), Roughness = 0.55f },
            _ => new() { AlbedoColor = new Color(0.32f, 0.32f, 0.34f), Roughness = 0.72f }
        };
        _floorMatCache[theme] = mat;
        return mat;
    }

    private StandardMaterial3D GetRoofMaterial(string theme)
    {
        if (_roofMatCache.TryGetValue(theme, out var mat)) return mat;
        mat = theme switch
        {
            "apartment" => new() { AlbedoColor = new Color(0.24f, 0.18f, 0.16f), Roughness = 0.80f },
            "clinic" => new() { AlbedoColor = new Color(0.22f, 0.30f, 0.34f), Roughness = 0.70f },
            "mart" => new() { AlbedoColor = new Color(0.20f, 0.26f, 0.20f), Roughness = 0.75f },
            "police" => new() { AlbedoColor = new Color(0.16f, 0.20f, 0.30f), Roughness = 0.72f },
            _ => new() { AlbedoColor = new Color(0.22f, 0.21f, 0.20f), Roughness = 0.80f }
        };
        _roofMatCache[theme] = mat;
        return mat;
    }

    private static Color GetThemeLightColor(string theme) => theme switch
    {
        "clinic" => new Color(0.76f, 0.96f, 1.0f),
        "police" => new Color(0.72f, 0.84f, 1.0f),
        "mart" => new Color(1.0f, 0.92f, 0.70f),
        _ => new Color(1.0f, 0.82f, 0.56f)
    };

    private static Color GetSignColor(string theme) => theme switch
    {
        "clinic" => new Color(0.45f, 0.96f, 0.82f),
        "mart" => new Color(1.0f, 0.86f, 0.36f),
        "police" => new Color(0.48f, 0.76f, 1.0f),
        "hardware" => new Color(1.0f, 0.66f, 0.32f),
        _ => new Color(0.96f, 0.92f, 0.82f)
    };

    private static string FormatBuildingSign(string theme, string name) => theme switch
    {
        "clinic" => $"✚ {name}",
        "mart" => $"◆ {name}",
        "police" => $"★ {name}",
        "hardware" => $"⚙ {name}",
        _ => $"⌂ {name}"
    };

    private static MultiMeshInstance3D? AddBatch(Node3D parent, string name, Mesh mesh, Material material, List<Transform3D> transforms, bool castShadow)
    {
        if (transforms.Count == 0) return null;
        var multiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = transforms.Count
        };
        for (var i = 0; i < transforms.Count; i++) multiMesh.SetInstanceTransform(i, transforms[i]);
        var inst = new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = multiMesh,
            MaterialOverride = material,
            CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(inst);
        return inst;
    }
}
