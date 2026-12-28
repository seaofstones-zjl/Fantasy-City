using Godot;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game;

public partial class WorldRenderer : Node3D
{
    private Godot.Environment _env = null!;
    private DirectionalLight3D _moonLight = null!;
    private GpuParticles3D? _rainDrops;
    private CityChunkStreamer? _chunkStreamer;

    public int LoadedChunkCount => _chunkStreamer?.LoadedChunkCount ?? 0;

    public void BuildArena(WorldGrid world, ModelRegistry models)
    {
        BuildEnvironmentAndMoonlight();
        if (world.Width > 160)
        {
            var uvScale = MathF.Max(32f, world.WorldWidth / 6f);
            AddChild(new MeshInstance3D
            {
                Name = "GroundBase",
                Mesh = new BoxMesh { Size = new Vector3(world.WorldWidth, 0.2f, world.WorldHeight) },
                Position = new Vector3(0f, -0.1f, 0f),
                MaterialOverride = ProceduralTextures.CreateGroundSoilMaterial(new Vector3(uvScale, uvScale, 1f))
            });
            _chunkStreamer = new CityChunkStreamer { Name = "CityChunkStreamer" };
            AddChild(_chunkStreamer);
            var startPos = new Vector3(world.BaseCenterWorld.X, 0f, world.BaseCenterWorld.Z);
            _chunkStreamer.Initialize(world, models, startPos);
        }
        else
        {
            BuildTerrainTiles(world);
            BuildRoadMarkings(world);
            BuildWallsAndCover(world, models);
        }
        BuildStreetLamps(world, models);
        BuildApocalypseProps(world, models);
        BuildRainParticles(world);
    }

    public void UpdateStreaming(Vector3 playerPos) => _chunkStreamer?.UpdateStreaming(playerPos);

    public void ForceSyncStreaming(Vector3 playerPos) => _chunkStreamer?.ForceSyncAround(playerPos);

    public void UpdateDayNightAtmosphere(DayPhase phase, bool isBloodMoon = false)
    {
        if (phase == DayPhase.DayPrep)
        {
            _env.AmbientLightColor = new Color(0.32f, 0.42f, 0.56f);
            _env.AmbientLightEnergy = 0.85f;
            _env.FogLightColor = new Color(0.11f, 0.16f, 0.22f);
            _moonLight.LightColor = new Color(0.68f, 0.78f, 0.96f);
            _moonLight.LightEnergy = 1.05f;
        }
        else if (isBloodMoon)
        {
            _env.AmbientLightColor = new Color(0.34f, 0.14f, 0.18f);
            _env.AmbientLightEnergy = 0.54f;
            _env.FogLightColor = new Color(0.22f, 0.05f, 0.08f);
            _moonLight.LightColor = new Color(0.95f, 0.34f, 0.30f);
            _moonLight.LightEnergy = 0.72f;
        }
        else
        {
            _env.AmbientLightColor = new Color(0.24f, 0.22f, 0.34f);
            _env.AmbientLightEnergy = 0.46f;
            _env.FogLightColor = new Color(0.12f, 0.08f, 0.14f);
            _moonLight.LightColor = new Color(0.62f, 0.52f, 0.78f);
            _moonLight.LightEnergy = 0.55f;
        }
    }

    private void BuildEnvironmentAndMoonlight()
    {
        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.05f, 0.07f, 0.10f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.32f, 0.42f, 0.56f),
            AmbientLightEnergy = 0.85f,
            FogEnabled = true,
            FogLightColor = new Color(0.11f, 0.16f, 0.22f),
            FogDensity = 0.010f,
            GlowEnabled = false
        };
        AddChild(new WorldEnvironment { Name = "RainyNightEnvironment", Environment = _env });

        _moonLight = new DirectionalLight3D
        {
            Name = "MoonDirectionalLight",
            LightColor = new Color(0.68f, 0.78f, 0.96f),
            LightEnergy = 1.05f,
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 42f,
            RotationDegrees = new Vector3(-52f, -38f, 0f)
        };
        AddChild(_moonLight);
    }

    private void BuildTerrainTiles(WorldGrid world)
    {
        var baseMat = ProceduralTextures.CreateGroundSoilMaterial(new Vector3(32f, 32f, 1f));
        var roadMat = ProceduralTextures.CreateWetAsphaltMaterial(Vector3.One);
        var sidewalkMat = ProceduralTextures.CreateSidewalkMaterial(Vector3.One);
        var shelterMat = ProceduralTextures.CreateShelterConcreteMaterial(Vector3.One);

        AddChild(new MeshInstance3D
        {
            Name = "GroundBase",
            Mesh = new BoxMesh { Size = new Vector3(world.WorldWidth, 0.2f, world.WorldHeight) },
            Position = new Vector3(0f, -0.1f, 0f),
            MaterialOverride = baseMat
        });

        var container = new Node3D { Name = "SurfaceOverlays" };
        AddChild(container);
        var tileSize = new Vector3(world.CellSize, 0.03f, world.CellSize);
        var roadTransforms = new List<Transform3D>();
        var sidewalkTransforms = new List<Transform3D>();
        var baseTransforms = new List<Transform3D>();

        for (var y = 0; y < world.Height; y++)
        {
            for (var x = 0; x < world.Width; x++)
            {
                var cell = world.GetCell(x, y);
                var pos = world.GridToWorldCenter(new GridPos(x, y));
                var t = new Transform3D(Basis.Identity, new Vector3(pos.X, 0.015f, pos.Z));
                switch (cell)
                {
                    case CellType.Road: roadTransforms.Add(t); break;
                    case CellType.Sidewalk: sidewalkTransforms.Add(t); break;
                    case CellType.BaseZone: baseTransforms.Add(t); break;
                }
            }
        }

        AddMultiMeshBatch(container, "RoadMultiMesh", new BoxMesh { Size = tileSize }, roadMat, roadTransforms, castShadow: false);
        AddMultiMeshBatch(container, "SidewalkMultiMesh", new BoxMesh { Size = tileSize }, sidewalkMat, sidewalkTransforms, castShadow: false);
        AddMultiMeshBatch(container, "BaseZoneMultiMesh", new BoxMesh { Size = tileSize }, shelterMat, baseTransforms, castShadow: false);
    }

    private void BuildRoadMarkings(WorldGrid world)
    {
        var dashMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.84f, 0.68f, 0.24f),
            Roughness = 0.6f
        };

        var container = new Node3D { Name = "RoadMarkings" };
        AddChild(container);
        var transforms = new List<Transform3D>();

        for (var y = 2; y < world.Height - 2; y += 2)
        {
            for (var x = 2; x < world.Width - 2; x++)
            {
                if (world.GetCell(x, y) != CellType.Road) continue;
                var upRoad = world.GetCell(x, y - 1) == CellType.Road;
                var downRoad = world.GetCell(x, y + 1) == CellType.Road;
                var leftRoad = world.GetCell(x - 1, y) == CellType.Road;
                var rightRoad = world.GetCell(x + 1, y) == CellType.Road;

                if (upRoad && downRoad && !leftRoad && rightRoad && world.GetCell(x - 1, y) == CellType.Sidewalk)
                {
                    var pos = world.GridToWorldCenter(new GridPos(x + 1, y));
                    if (world.GetCell(x + 1, y) == CellType.Road)
                    {
                        transforms.Add(new Transform3D(Basis.Identity, new Vector3(pos.X + world.CellSize * 0.5f, 0.036f, pos.Z)));
                    }
                }
            }
        }

        AddMultiMeshBatch(container, "RoadMarkingsMultiMesh", new BoxMesh { Size = new Vector3(0.14f, 0.01f, 1.0f) }, dashMat, transforms, castShadow: false);
    }

    private void BuildWallsAndCover(WorldGrid world, ModelRegistry models)
    {
        var container = new Node3D { Name = "ArenaBlocks" };
        AddChild(container);
        var cellSize = world.CellSize;

        var useLargeCity = world.Width >= 100 && models.HasExternalScene("city_building_small");
        var useCoverProps = world.Width == 64 && world.Height == 64 && models.HasExternalScene("prop_container_green");
        var useCityBuildings = world.Width == 64 && world.Height == 64 && models.HasExternalScene("city_building_small");
        var coverFootprints = new List<(string AssetId, int X0, int Y0, int W, int H, float YawDeg)>();
        if (useLargeCity)
        {
            coverFootprints.AddRange([
                ("city_building_medium", 8, 8, 7, 6, 0f),
                ("city_building_small", 52, 8, 7, 6, 90f),
                ("city_building_medium", 104, 8, 7, 6, 180f),
                ("city_building_small", 8, 52, 6, 7, 90f),
                ("city_building_small", 104, 52, 6, 7, -90f),
                ("city_building_medium", 8, 104, 7, 6, 0f),
                ("city_building_small", 52, 104, 7, 6, -90f),
                ("city_building_medium", 104, 104, 7, 6, 180f),
                ("prop_container_green", 31, 23, 4, 2, 0f),
                ("prop_pickup", 83, 23, 4, 2, 0f),
                ("prop_truck", 31, 93, 4, 2, 180f),
                ("prop_container_red", 83, 93, 4, 2, 0f)
            ]);
        }
        else if (useCoverProps)
        {
            coverFootprints.AddRange([
                ("prop_container_green", 23, 8, 5, 4, 0f),
                ("prop_pickup", 36, 8, 5, 4, 90f),
                ("prop_truck", 23, 52, 5, 4, -90f),
                ("prop_container_red", 36, 52, 5, 4, 0f)
            ]);
        }
        if (useCityBuildings)
        {
            coverFootprints.AddRange([
                ("city_building_small", 8, 8, 6, 5, 0f),
                ("city_building_medium", 50, 8, 6, 5, 90f),
                ("city_building_small", 51, 23, 5, 5, -90f),
                ("city_building_small", 8, 36, 5, 5, 90f),
                ("city_building_medium", 8, 51, 6, 5, -90f),
                ("city_building_small", 50, 51, 6, 5, 180f)
            ]);
        }

        var skippedCells = new HashSet<GridPos>();
        foreach (var fp in coverFootprints)
        {
            if (!models.HasExternalScene(fp.AssetId)) continue;
            for (var y = fp.Y0; y < fp.Y0 + fp.H; y++)
                for (var x = fp.X0; x < fp.X0 + fp.W; x++)
                    skippedCells.Add(new GridPos(x, y));

            var minWorld = world.GridToWorldCenter(new GridPos(fp.X0, fp.Y0));
            var maxWorld = world.GridToWorldCenter(new GridPos(fp.X0 + fp.W - 1, fp.Y0 + fp.H - 1));
            var center = (minWorld + maxWorld) * 0.5f;
            var node = models.InstantiateModel(fp.AssetId);
            node.Position = new Vector3(center.X, 0f, center.Z);
            node.RotationDegrees = new Vector3(0f, fp.YawDeg, 0f);
            container.AddChild(node);
        }

        var hasWallModel = models.HasExternalScene("wall_cover");
        var bodyTransforms = new List<Transform3D>();
        var capTransforms = new List<Transform3D>();

        for (var y = 0; y < world.Height; y++)
        {
            for (var x = 0; x < world.Width; x++)
            {
                var cell = world.GetCell(x, y);
                if (cell is not (CellType.BoundaryWall or CellType.Cover)) continue;
                if (skippedCells.Contains(new GridPos(x, y))) continue;

                var pos = world.GridToWorldCenter(new GridPos(x, y));
                var height = cell == CellType.BoundaryWall ? 2.6f : 2.1f + ((x + y) % 3) * 0.7f;
                if (hasWallModel)
                {
                    var node = models.InstantiateModel("wall_cover", new Vector3(cellSize, height, cellSize));
                    node.Position = new Vector3(pos.X, 0f, pos.Z);
                    container.AddChild(node);
                }
                else
                {
                    bodyTransforms.Add(new Transform3D(
                        Basis.FromScale(new Vector3(cellSize, height, cellSize)),
                        new Vector3(pos.X, height * 0.5f, pos.Z)));
                    capTransforms.Add(new Transform3D(
                        Basis.FromScale(new Vector3(cellSize + 0.08f, 0.18f, cellSize + 0.08f)),
                        new Vector3(pos.X, height + 0.04f, pos.Z)));
                }
            }
        }

        if (!hasWallModel)
        {
            var bodyMat = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.20f, 0.24f), Roughness = 0.72f };
            var capMat = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.14f, 0.18f), Roughness = 0.78f };
            var unitBox = new BoxMesh { Size = Vector3.One };
            AddMultiMeshBatch(container, "WallBodiesMultiMesh", unitBox, bodyMat, bodyTransforms, castShadow: true);
            AddMultiMeshBatch(container, "WallCapsMultiMesh", unitBox, capMat, capTransforms, castShadow: false);
        }
    }

    private static void AddMultiMeshBatch(Node3D parent, string name, Mesh mesh, Material material, List<Transform3D> transforms, bool castShadow)
    {
        if (transforms.Count == 0) return;
        var multiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = transforms.Count
        };
        for (var i = 0; i < transforms.Count; i++)
        {
            multiMesh.SetInstanceTransform(i, transforms[i]);
        }
        parent.AddChild(new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = multiMesh,
            MaterialOverride = material,
            CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    private void BuildStreetLamps(WorldGrid world, ModelRegistry models)
    {
        var offsets = new[]
        {
            new Vector2(-12f, -12f), new Vector2(12f, -12f),
            new Vector2(-12f, 12f), new Vector2(12f, 12f),
            new Vector2(0f, -24f), new Vector2(0f, 24f),
            new Vector2(-24f, 0f), new Vector2(24f, 0f)
        };

        var center = world.BaseCenterWorld;
        var hasLampModel = models.HasExternalScene("street_lamp");
        var lampMat = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.20f, 0.24f), Roughness = 0.5f };
        var bulbMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.80f, 0.48f),
            EmissionEnabled = true, Emission = new Color(1.0f, 0.72f, 0.34f), EmissionEnergyMultiplier = 3.2f
        };

        for (var i = 0; i < offsets.Length; i++)
        {
            var off = offsets[i];
            var pole = new Node3D { Position = new Vector3(center.X + off.X, 0f, center.Z + off.Y) };
            if (hasLampModel)
            {
                pole.AddChild(models.InstantiateModel("street_lamp"));
            }
            else
            {
                pole.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.11f, Height = 5.4f }, Position = new Vector3(0f, 2.7f, 0f), MaterialOverride = lampMat });
                pole.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.22f }, Position = new Vector3(0f, 5.4f, 0f), MaterialOverride = bulbMat });
            }
            // Only inner 4 poles cast light (shadow-free) to stay within Forward Mobile light budget
            if (i < 4)
            {
                pole.AddChild(new OmniLight3D
                {
                    Position = new Vector3(0f, 5.1f, 0f),
                    LightColor = new Color(1.0f, 0.76f, 0.42f),
                    LightEnergy = 4.4f,
                    OmniRange = 18.0f,
                    OmniAttenuation = 1.4f,
                    ShadowEnabled = false
                });
            }
            AddChild(pole);
        }
    }

    private void BuildApocalypseProps(WorldGrid world, ModelRegistry models)
    {
        var propsRoot = new Node3D { Name = "ApocalypseProps" };
        AddChild(propsRoot);
        var center = world.BaseCenterWorld;

        var placements = new (string Id, Vector2 Off, float YawDeg)[]
        {
            ("prop_barrel", new Vector2(-9.5f, -7.2f), 0f),
            ("prop_barrel", new Vector2(-8.6f, -7.9f), 40f),
            ("prop_trash", new Vector2(8.4f, 7.6f), 15f),
            ("prop_trash", new Vector2(-7.8f, 8.2f), -35f),
            ("prop_blood", new Vector2(3.8f, 6.2f), 25f),
            ("prop_blood", new Vector2(-4.2f, -5.8f), -50f),
            ("prop_neon_sign", new Vector2(-13.5f, -9.5f), -135f),
            ("prop_neon_sign", new Vector2(13.5f, -9.5f), 135f),
            ("street_crosswalk", new Vector2(0f, -18.5f), 0f),
            ("street_crosswalk", new Vector2(0f, 18.5f), 0f),
            ("street_crosswalk", new Vector2(-18.5f, 0f), 90f),
            ("street_crosswalk", new Vector2(18.5f, 0f), 90f),
            ("street_planter", new Vector2(-9.5f, 10.5f), 0f),
            ("street_planter", new Vector2(9.5f, -10.5f), 0f),
            ("street_manhole", new Vector2(-15.0f, 2.0f), 0f),
            ("street_manhole", new Vector2(15.0f, -2.0f), 0f),
            ("street_bollard", new Vector2(-4.5f, -7.5f), 0f),
            ("street_bollard", new Vector2(4.5f, -7.5f), 0f)
        };

        foreach (var (id, off, yaw) in placements)
        {
            if (!models.HasExternalScene(id)) continue;
            var node = models.InstantiateModel(id);
            var y = id == "prop_neon_sign" ? 1.55f : 0f;
            node.Position = new Vector3(center.X + off.X, y, center.Z + off.Y);
            node.RotationDegrees = new Vector3(0f, yaw, 0f);
            propsRoot.AddChild(node);
        }
    }

    public void UpdateRainFollow(Vector3 playerPos)
    {
        if (_rainDrops is not null)
            _rainDrops.Position = new Vector3(playerPos.X, 17f, playerPos.Z);
    }

    private void BuildRainParticles(WorldGrid world)
    {
        var dropMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.76f, 0.88f, 1.0f, 0.25f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };

        var extent = MathF.Min(world.WorldWidth * 0.35f, 30f);
        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(extent, 1f, extent),
            Direction = new Vector3(-0.22f, -1f, -0.14f),
            Spread = 2.0f,
            InitialVelocityMin = 28f,
            InitialVelocityMax = 36f,
            Gravity = Vector3.Zero
        };

        _rainDrops = new GpuParticles3D
        {
            Name = "RainDrops",
            Amount = 360,
            Lifetime = 0.65f,
            Position = new Vector3(0f, 17f, 0f),
            ProcessMaterial = process,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            DrawPass1 = new BoxMesh { Size = new Vector3(0.022f, 1.15f, 0.022f), Material = dropMat }
        };
        AddChild(_rainDrops);
    }
}
