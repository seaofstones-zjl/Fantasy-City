using Godot;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game;

/// <summary>
/// Project Zomboid-inspired architectural details & lot dressing (windows, door lintels,
/// roof parapets/HVAC, residential lawns/fences, commercial parking lots, industrial aprons).
/// All repeated elements are batched into MultiMeshInstance3D with shared materials and zero shadows.
/// </summary>
public sealed class PzBuildingDetails
{
    private readonly StandardMaterial3D _frameMat = new() { AlbedoColor = new Color(0.16f, 0.14f, 0.12f), Roughness = 0.75f };
    private readonly StandardMaterial3D _glassWarmMat = new()
    {
        AlbedoColor = new Color(0.76f, 0.66f, 0.46f, 0.72f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        EmissionEnabled = true, Emission = new Color(0.95f, 0.72f, 0.36f), EmissionEnergyMultiplier = 0.24f,
        Roughness = 0.14f, Metallic = 0.18f
    };
    private readonly StandardMaterial3D _glassCoolMat = new()
    {
        AlbedoColor = new Color(0.46f, 0.68f, 0.80f, 0.68f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        EmissionEnabled = true, Emission = new Color(0.42f, 0.78f, 0.92f), EmissionEnergyMultiplier = 0.20f,
        Roughness = 0.14f, Metallic = 0.22f
    };
    private readonly StandardMaterial3D _trimMat = new() { AlbedoColor = new Color(0.24f, 0.22f, 0.20f), Roughness = 0.78f };
    private readonly StandardMaterial3D _hvacMat = new() { AlbedoColor = new Color(0.46f, 0.49f, 0.52f), Roughness = 0.55f, Metallic = 0.35f };
    private readonly StandardMaterial3D _lawnMat = new() { AlbedoColor = new Color(0.15f, 0.22f, 0.13f), Roughness = 0.94f };
    private readonly StandardMaterial3D _walkwayMat = new() { AlbedoColor = new Color(0.42f, 0.41f, 0.38f), Roughness = 0.86f };
    private readonly StandardMaterial3D _fenceMat = new() { AlbedoColor = new Color(0.36f, 0.26f, 0.17f), Roughness = 0.88f };
    private readonly StandardMaterial3D _parkingMat = new() { AlbedoColor = new Color(0.14f, 0.15f, 0.17f), Roughness = 0.82f };
    private readonly StandardMaterial3D _stripeMat = new() { AlbedoColor = new Color(0.76f, 0.76f, 0.72f), Roughness = 0.65f };
    private readonly StandardMaterial3D _apronMat = new() { AlbedoColor = new Color(0.30f, 0.30f, 0.29f), Roughness = 0.88f };
    private readonly StandardMaterial3D _hazardMat = new() { AlbedoColor = new Color(0.78f, 0.58f, 0.14f), Roughness = 0.68f };
    private readonly BoxMesh _unitBox = new() { Size = Vector3.One };

    public void AttachBuildingDetails(
        WorldGrid world,
        EnterableBuildingDef b,
        Node3D roomRoot,
        Node3D roofRoot,
        Node3D frontDetailsRoot,
        Vec2 center,
        float spanW,
        float spanH)
    {
        var cs = world.CellSize;
        var minW = world.GridToWorldCenter(new GridPos(b.X, b.Y));
        var maxW = world.GridToWorldCenter(new GridPos(b.X + b.W - 1, b.Y + b.H - 1));
        var doorSet = b.Doors.Select(d => (d.X, d.Y)).ToHashSet();

        // 1. Windows & exterior door lintels split into Back (opaque N/W) vs Front (cutaway S/E)
        var backFrames = new List<Transform3D>();
        var backGlass = new List<Transform3D>();
        var frontFrames = new List<Transform3D>();
        var frontGlass = new List<Transform3D>();

        AddWallSideOpenings(world, b, doorSet, isHorizontal: true, fixedGrid: b.Y, start: b.X, count: b.W, isBack: true,
            backFrames, backGlass, frontFrames, frontGlass);
        AddWallSideOpenings(world, b, doorSet, isHorizontal: true, fixedGrid: b.Y + b.H - 1, start: b.X, count: b.W, isBack: false,
            backFrames, backGlass, frontFrames, frontGlass);
        AddWallSideOpenings(world, b, doorSet, isHorizontal: false, fixedGrid: b.X, start: b.Y, count: b.H, isBack: true,
            backFrames, backGlass, frontFrames, frontGlass);
        AddWallSideOpenings(world, b, doorSet, isHorizontal: false, fixedGrid: b.X + b.W - 1, start: b.Y, count: b.H, isBack: false,
            backFrames, backGlass, frontFrames, frontGlass);

        var glassMat = b.Theme is "clinic" or "police" ? _glassCoolMat : _glassWarmMat;
        AddBatch(roomRoot, "BackWindowFrames", _unitBox, _frameMat, backFrames);
        AddBatch(roomRoot, "BackWindowGlass", _unitBox, glassMat, backGlass);
        AddBatch(frontDetailsRoot, "FrontWindowFrames", _unitBox, _frameMat, frontFrames);
        AddBatch(frontDetailsRoot, "FrontWindowGlass", _unitBox, glassMat, frontGlass);

        // 2. Roof parapet rim & HVAC unit boxes (auto-hidden when entering building)
        var roofY = 2.35f + 0.24f;
        var roofW = spanW + 0.45f;
        var roofH = spanH + 0.45f;
        var parapetT = new List<Transform3D>
        {
            Box(center.X, roofY + 0.08f, center.Z - roofH * 0.5f + 0.12f, roofW, 0.22f, 0.22f),
            Box(center.X, roofY + 0.08f, center.Z + roofH * 0.5f - 0.12f, roofW, 0.22f, 0.22f),
            Box(center.X - roofW * 0.5f + 0.12f, roofY + 0.08f, center.Z, 0.22f, 0.22f, roofH),
            Box(center.X + roofW * 0.5f - 0.12f, roofY + 0.08f, center.Z, 0.22f, 0.22f, roofH)
        };
        AddBatch(roofRoot, "RoofParapet", _unitBox, _trimMat, parapetT);

        var hvacT = new List<Transform3D>
        {
            Box(center.X - spanW * 0.22f, roofY + 0.34f, center.Z - spanH * 0.18f, 1.5f, 0.62f, 1.2f),
            Box(center.X + spanW * 0.20f, roofY + 0.24f, center.Z + spanH * 0.16f, 1.0f, 0.44f, 0.9f)
        };
        AddBatch(roofRoot, "RoofHvac", _unitBox, _hvacMat, hvacT);

        // 3. Theme-specific lot dressing (lawn/fences, parking lot/stripes, loading apron)
        BuildLotDressing(world, b, roomRoot, minW, maxW, center, spanW, spanH, cs);
    }

    private static void AddWallSideOpenings(
        WorldGrid world,
        EnterableBuildingDef b,
        HashSet<(int, int)> doorSet,
        bool isHorizontal,
        int fixedGrid,
        int start,
        int count,
        bool isBack,
        List<Transform3D> backFrames, List<Transform3D> backGlass,
        List<Transform3D> frontFrames, List<Transform3D> frontGlass)
    {
        var frames = isBack ? backFrames : frontFrames;
        var glass = isBack ? backGlass : frontGlass;
        var cs = world.CellSize;

        for (var i = 0; i < count; i++)
        {
            var gx = isHorizontal ? start + i : fixedGrid;
            var gy = isHorizontal ? fixedGrid : start + i;
            var wp = world.GridToWorldCenter(new GridPos(gx, gy));

            if (doorSet.Contains((gx, gy)))
            {
                // Door lintel header + thin frame posts
                if (isHorizontal)
                {
                    frames.Add(Box(wp.X, 2.18f, wp.Z, cs * 0.94f, 0.34f, 0.32f));
                    frames.Add(Box(wp.X - cs * 0.44f, 1.05f, wp.Z, 0.10f, 2.10f, 0.32f));
                    frames.Add(Box(wp.X + cs * 0.44f, 1.05f, wp.Z, 0.10f, 2.10f, 0.32f));
                }
                else
                {
                    frames.Add(Box(wp.X, 2.18f, wp.Z, 0.32f, 0.34f, cs * 0.94f));
                    frames.Add(Box(wp.X, 1.05f, wp.Z - cs * 0.44f, 0.32f, 2.10f, 0.10f));
                    frames.Add(Box(wp.X, 1.05f, wp.Z + cs * 0.44f, 0.32f, 2.10f, 0.10f));
                }
                continue;
            }

            // Place framed windows every 3 cells, avoiding corners & cells directly adjacent to doors
            if (i < 2 || i >= count - 2 || i % 3 != 0) continue;
            var adjDoor = isHorizontal
                ? (doorSet.Contains((gx - 1, gy)) || doorSet.Contains((gx + 1, gy)))
                : (doorSet.Contains((gx, gy - 1)) || doorSet.Contains((gx, gy + 1)));
            if (adjDoor || world.GetCell(gx, gy) != CellType.BuildingWall) continue;

            if (isHorizontal)
            {
                glass.Add(Box(wp.X, 1.32f, wp.Z, 1.12f, 0.98f, 0.28f));
                frames.Add(Box(wp.X, 1.82f, wp.Z, 1.24f, 0.08f, 0.34f)); // top sill
                frames.Add(Box(wp.X, 0.80f, wp.Z, 1.24f, 0.10f, 0.36f)); // bottom sill
                frames.Add(Box(wp.X, 1.32f, wp.Z, 0.06f, 0.98f, 0.32f)); // center mullion
                frames.Add(Box(wp.X, 1.32f, wp.Z, 1.12f, 0.06f, 0.32f)); // crossbar
            }
            else
            {
                glass.Add(Box(wp.X, 1.32f, wp.Z, 0.28f, 0.98f, 1.12f));
                frames.Add(Box(wp.X, 1.82f, wp.Z, 0.34f, 0.08f, 1.24f));
                frames.Add(Box(wp.X, 0.80f, wp.Z, 0.36f, 0.10f, 1.24f));
                frames.Add(Box(wp.X, 1.32f, wp.Z, 0.32f, 0.98f, 0.06f));
                frames.Add(Box(wp.X, 1.32f, wp.Z, 0.32f, 0.06f, 1.12f));
            }
        }
    }

    private void BuildLotDressing(
        WorldGrid world,
        EnterableBuildingDef b,
        Node3D roomRoot,
        Vec2 minW,
        Vec2 maxW,
        Vec2 center,
        float spanW,
        float spanH,
        float cs)
    {
        if (b.Theme == "apartment")
        {
            // Suburban grass lawn pad tucked safely under building perimeter (Y=0.012 avoids Z-fighting)
            roomRoot.AddChild(new MeshInstance3D
            {
                Name = "YardLawn",
                Mesh = _unitBox,
                Scale = new Vector3(spanW + 2.8f, 0.02f, spanH + 2.8f),
                Position = new Vector3(center.X, 0.010f, center.Z),
                MaterialOverride = _lawnMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });

            // Concrete walkways from exterior doors across the yard
            var walks = new List<Transform3D>();
            foreach (var d in b.Doors)
            {
                var dp = world.GridToWorldCenter(new GridPos(d.X, d.Y));
                if (d.Y == b.Y) walks.Add(Box(dp.X, 0.016f, dp.Z - 0.85f, 1.25f, 0.022f, 1.55f));
                else if (d.Y == b.Y + b.H - 1) walks.Add(Box(dp.X, 0.016f, dp.Z + 0.85f, 1.25f, 0.022f, 1.55f));
                else if (d.X == b.X) walks.Add(Box(dp.X - 0.85f, 0.016f, dp.Z, 1.55f, 0.022f, 1.25f));
                else walks.Add(Box(dp.X + 0.85f, 0.016f, dp.Z, 1.55f, 0.022f, 1.25f));
            }
            AddBatch(roomRoot, "YardWalkways", _unitBox, _walkwayMat, walks);

            // Low wooden backyard/sideyard privacy fence (strictly inside lot & clear of doors)
            var fences = new List<Transform3D>();
            var fx0 = minW.X - 1.25f;
            var fx1 = maxW.X + 1.25f;
            var fz0 = minW.Z - 1.25f;
            var fz1 = maxW.Z + 1.25f;
            AddFenceLine(fences, b, world, fx0, fz0, fx1, fz0, horizontal: true);
            AddFenceLine(fences, b, world, fx0, fz1, fx1, fz1, horizontal: true);
            AddFenceLine(fences, b, world, fx0, fz0, fx0, fz1, horizontal: false);
            AddFenceLine(fences, b, world, fx1, fz0, fx1, fz1, horizontal: false);
            AddBatch(roomRoot, "YardFences", _unitBox, _fenceMat, fences);
            return;
        }

        if (b.Theme is "mart" or "clinic" or "police")
        {
            // Small commercial parking apron & white stall stripes along south/front edge
            var apronZ = maxW.Z + 1.95f;
            roomRoot.AddChild(new MeshInstance3D
            {
                Name = "ParkingApron",
                Mesh = _unitBox,
                Scale = new Vector3(spanW + 1.2f, 0.02f, 3.2f),
                Position = new Vector3(center.X, 0.010f, apronZ),
                MaterialOverride = _parkingMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            var stripes = new List<Transform3D>();
            for (var sx = minW.X + 0.6f; sx <= maxW.X - 0.5f; sx += 2.6f)
                stripes.Add(Box(sx, 0.023f, apronZ + 0.35f, 0.14f, 0.01f, 2.2f));
            AddBatch(roomRoot, "ParkingStripes", _unitBox, _stripeMat, stripes);

            // Exterior ground HVAC condenser box on north rear wall
            var acT = new List<Transform3D> { Box(center.X - cs, 0.45f, minW.Z - 0.55f, 1.1f, 0.90f, 0.65f) };
            AddBatch(roomRoot, "ExteriorAc", _unitBox, _hvacMat, acT);
            return;
        }

        if (b.Theme == "hardware")
        {
            // Industrial concrete loading apron + amber safety edge strip
            var apronZ = maxW.Z + 1.4f;
            roomRoot.AddChild(new MeshInstance3D
            {
                Name = "LoadingApron",
                Mesh = _unitBox,
                Scale = new Vector3(spanW + 1.0f, 0.03f, 2.2f),
                Position = new Vector3(center.X, 0.014f, apronZ),
                MaterialOverride = _apronMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            var hazard = new List<Transform3D> { Box(center.X, 0.032f, apronZ + 1.0f, spanW + 1.0f, 0.012f, 0.20f) };
            AddBatch(roomRoot, "LoadingHazardEdge", _unitBox, _hazardMat, hazard);
        }
    }

    private static void AddFenceLine(List<Transform3D> output, EnterableBuildingDef b, WorldGrid world, float x0, float z0, float x1, float z1, bool horizontal)
    {
        var doors = b.Doors.Select(d => world.GridToWorldCenter(new GridPos(d.X, d.Y))).ToList();
        var length = horizontal ? (x1 - x0) : (z1 - z0);
        var segs = System.Math.Max(2, (int)(length / 2.2f));
        var step = length / segs;

        for (var i = 0; i < segs; i++)
        {
            var mx = horizontal ? x0 + (i + 0.5f) * step : x0;
            var mz = horizontal ? z0 : z0 + (i + 0.5f) * step;
            var nearDoor = false;
            foreach (var d in doors)
            {
                var dx = mx - d.X;
                var dz = mz - d.Z;
                if (dx * dx + dz * dz < 2.6f * 2.6f) { nearDoor = true; break; }
            }
            if (nearDoor) continue;

            if (horizontal)
            {
                output.Add(Box(mx, 0.86f, mz, step - 0.10f, 0.10f, 0.08f)); // top rail
                output.Add(Box(mx, 0.44f, mz, step - 0.10f, 0.10f, 0.08f)); // mid rail
                output.Add(Box(mx - step * 0.5f + 0.07f, 0.52f, mz, 0.12f, 1.04f, 0.12f)); // post
            }
            else
            {
                output.Add(Box(mx, 0.86f, mz, 0.08f, 0.10f, step - 0.10f));
                output.Add(Box(mx, 0.44f, mz, 0.08f, 0.10f, step - 0.10f));
                output.Add(Box(mx, 0.52f, mz - step * 0.5f + 0.07f, 0.12f, 1.04f, 0.12f));
            }
        }
    }

    private static Transform3D Box(float x, float y, float z, float sx, float sy, float sz) =>
        new(Basis.FromScale(new Vector3(sx, sy, sz)), new Vector3(x, y, z));

    private static void AddBatch(Node3D parent, string name, Mesh mesh, Material material, List<Transform3D> transforms)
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
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }
}
