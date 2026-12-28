using Godot;
using RainyNightDefense.Core.Config;

namespace RainyNightDefense.Game;

public sealed class ModelRegistry
{
    private readonly Dictionary<string, AssetEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PackedScene?> _sceneCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(ulong MatId, bool IsIndoorProp), StandardMaterial3D> _wetMaterialCache = [];

    public StandardMaterial3D HitFlashMaterial { get; }

    public ModelRegistry(IDataSource dataSource)
    {
        foreach (var entry in JsonDataLoader.LoadAssets(dataSource).Assets) _entries[entry.Id] = entry;
        HitFlashMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.96f, 0.88f),
            EmissionEnabled = true, Emission = new Color(1.0f, 0.92f, 0.78f), EmissionEnergyMultiplier = 2.6f, Roughness = 0.25f
        };
    }

    public Node3D InstantiateModel(string assetId, Vector3? targetSize = null)
    {
        var root = new Node3D { Name = $"Model_{assetId}" };
        _entries.TryGetValue(assetId, out var entry);
        var loaded = entry is not null ? TryLoadScene(entry.GlbPath) : null;
        if (loaded is not null && entry is not null)
        {
            var instance = loaded.Instantiate<Node3D>();
            instance.Scale = Vector3.One * entry.Scale;
            if (entry.RotationOffsetDeg.Length == 3)
                instance.RotationDegrees = new Vector3(entry.RotationOffsetDeg[0], entry.RotationOffsetDeg[1], entry.RotationOffsetDeg[2]);
            instance.Position = new Vector3(0f, entry.YOffset, 0f);
            var isIndoor = assetId.StartsWith("furn_", StringComparison.OrdinalIgnoreCase) ||
                           (assetId.StartsWith("prop_", StringComparison.OrdinalIgnoreCase) && !assetId.Contains("container") && !assetId.Contains("pickup") && !assetId.Contains("truck"));
            ApplyDarkWetPbrOverride(instance, entry.LodTier, isIndoor);
            root.AddChild(instance);
            return root;
        }
        root.AddChild(BuildFallback(entry?.FallbackShape ?? assetId, targetSize));
        return root;
    }

    public static void SetHitFlash(Node node, bool enabled, Material flashMaterial)
    {
        if (node is MeshInstance3D mesh) mesh.MaterialOverlay = enabled ? flashMaterial : null;
        foreach (var child in node.GetChildren()) SetHitFlash(child, enabled, flashMaterial);
    }

    public bool HasExternalScene(string assetId)
    {
        return _entries.TryGetValue(assetId, out var entry) && TryLoadScene(entry.GlbPath) is not null;
    }

    private void ApplyDarkWetPbrOverride(Node node, string lodTier, bool isIndoor)
    {
        if (node is MeshInstance3D mesh && mesh.Mesh is not null)
        {
            var isStaticOrProp = lodTier is "static" or "prop";
            var surfaceCount = mesh.Mesh.GetSurfaceCount();
            for (var s = 0; s < surfaceCount; s++)
            {
                if (mesh.GetActiveMaterial(s) is not StandardMaterial3D std) continue;
                var key = (std.GetInstanceId(), isIndoor);
                if (!_wetMaterialCache.TryGetValue(key, out var cached))
                {
                    cached = (StandardMaterial3D)std.Duplicate();
                    if (isIndoor)
                    {
                        // Keep indoor furniture bright, warm, and matte (dry indoors vs wet outdoors)
                        cached.Roughness = 0.62f;
                        cached.AlbedoColor = new Color(
                            Mathf.Min(1f, cached.AlbedoColor.R * 1.02f),
                            Mathf.Min(1f, cached.AlbedoColor.G * 1.02f),
                            Mathf.Min(1f, cached.AlbedoColor.B * 1.02f),
                            cached.AlbedoColor.A);
                    }
                    else
                    {
                        cached.Roughness = isStaticOrProp ? 0.34f : 0.44f;
                        cached.AlbedoColor = new Color(
                            cached.AlbedoColor.R * 0.78f,
                            cached.AlbedoColor.G * 0.78f,
                            cached.AlbedoColor.B * 0.78f,
                            cached.AlbedoColor.A);
                    }
                    _wetMaterialCache[key] = cached;
                }
                mesh.SetSurfaceOverrideMaterial(s, cached);
            }
        }
        foreach (var child in node.GetChildren()) ApplyDarkWetPbrOverride(child, lodTier, isIndoor);
    }

    private PackedScene? TryLoadScene(string resPath)
    {
        if (_sceneCache.TryGetValue(resPath, out var cached)) return cached;
        PackedScene? scene = (!string.IsNullOrWhiteSpace(resPath) && ResourceLoader.Exists(resPath)) ? ResourceLoader.Load<PackedScene>(resPath) : null;
        _sceneCache[resPath] = scene;
        return scene;
    }

    private static Node3D BuildFallback(string shape, Vector3? targetSize) => shape switch
    {
        "survivor_capsule" => BuildSurvivor(),
        "zombie_box" => BuildZombie(),
        "rifle_block" => BuildRifle(),
        "shotgun_block" => BuildShotgun(),
        "silenced_pistol_shape" => BuildSilencedPistol(),
        "wood_wall_shape" => BuildWoodWall(),
        "wood_door_shape" => BuildWoodDoor(),
        "barbed_wire_shape" => BuildBarbedWire(),
        "searchlight_shape" => BuildSearchlight(),
        "turret_shape" => BuildTurret(),
        "shelter_core_shape" => BuildGeneratorCore(),
        "workbench_shape" => BuildWorkbench(),
        "loot_crate_shape" => BuildLootCrate(),
        _ => BuildRuinBlock(targetSize ?? new Vector3(1.5f, 2.2f, 1.5f))
    };

    private static Node3D BuildSurvivor()
    {
        var g = new Node3D();
        var jacket = Mat(new Color(0.24f, 0.34f, 0.30f), 0.72f);
        var vest = Mat(new Color(0.16f, 0.19f, 0.22f), 0.65f);
        var pants = Mat(new Color(0.17f, 0.19f, 0.24f), 0.80f);
        var skin = Mat(new Color(0.84f, 0.69f, 0.56f), 0.76f);
        var cap = Mat(new Color(0.76f, 0.44f, 0.16f), 0.68f);
        var pack = Mat(new Color(0.36f, 0.28f, 0.18f), 0.82f);

        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.20f, 0.68f, 0.22f) }, pants, new Vector3(-0.14f, 0.34f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.20f, 0.68f, 0.22f) }, pants, new Vector3(0.14f, 0.34f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.54f, 0.66f, 0.32f) }, jacket, new Vector3(0f, 1.00f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.56f, 0.42f, 0.35f) }, vest, new Vector3(0f, 1.04f, 0.01f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.42f, 0.48f, 0.24f) }, pack, new Vector3(0f, 1.06f, -0.26f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.32f, 0.32f, 0.32f) }, skin, new Vector3(0f, 1.50f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.36f, 0.15f, 0.38f) }, cap, new Vector3(0f, 1.68f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.34f, 0.04f, 0.22f) }, cap, new Vector3(0f, 1.62f, 0.21f)));
        return g;
    }

    private static Node3D BuildZombie()
    {
        var g = new Node3D();
        var rags = Mat(new Color(0.24f, 0.25f, 0.22f), 0.42f);
        var pants = Mat(new Color(0.16f, 0.16f, 0.15f), 0.48f);
        var flesh = Mat(new Color(0.40f, 0.50f, 0.36f), 0.38f);
        var eyes = Mat(new Color(1.0f, 0.22f, 0.18f), 0.2f, emission: new Color(1.0f, 0.18f, 0.14f), energy: 2.5f);

        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.18f, 0.64f, 0.20f) }, pants, new Vector3(-0.13f, 0.32f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.18f, 0.64f, 0.20f) }, pants, new Vector3(0.13f, 0.32f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.50f, 0.64f, 0.30f) }, rags, new Vector3(0f, 0.96f, 0.04f), new Vector3(12f, 0f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.34f, 0.34f, 0.34f) }, flesh, new Vector3(0f, 1.48f, 0.12f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.13f, 0.13f, 0.58f) }, flesh, new Vector3(-0.30f, 1.12f, 0.34f), new Vector3(-8f, 6f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.13f, 0.13f, 0.58f) }, flesh, new Vector3(0.30f, 1.08f, 0.34f), new Vector3(6f, -6f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.07f, 0.05f, 0.05f) }, eyes, new Vector3(-0.08f, 1.50f, 0.30f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.07f, 0.05f, 0.05f) }, eyes, new Vector3(0.08f, 1.50f, 0.30f)));
        return g;
    }

    private static Node3D BuildRifle()
    {
        var g = new Node3D();
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.09f, 0.14f, 0.58f) }, Mat(new Color(0.15f, 0.16f, 0.19f), 0.38f, 0.55f), new Vector3(0f, 0f, 0.16f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.05f, 0.05f, 0.44f) }, Mat(new Color(0.35f, 0.38f, 0.42f), 0.30f, 0.72f), new Vector3(0f, 0.02f, 0.58f)));
        return g;
    }

    private static Node3D BuildShotgun()
    {
        var g = new Node3D();
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.11f, 0.15f, 0.48f) }, Mat(new Color(0.46f, 0.28f, 0.14f), 0.62f), new Vector3(0f, -0.02f, 0.12f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.09f, 0.09f, 0.48f) }, Mat(new Color(0.18f, 0.20f, 0.22f), 0.32f, 0.75f), new Vector3(0f, 0.04f, 0.52f)));
        return g;
    }

    private static Node3D BuildSilencedPistol()
    {
        var g = new Node3D();
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.07f, 0.11f, 0.26f) }, Mat(new Color(0.16f, 0.18f, 0.20f), 0.35f, 0.7f), new Vector3(0f, 0f, 0.12f)));
        g.AddChild(Mesh(new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 0.28f }, Mat(new Color(0.10f, 0.11f, 0.13f), 0.3f, 0.8f), new Vector3(0f, 0.02f, 0.36f), new Vector3(90f, 0f, 0f)));
        return g;
    }

    private static Node3D BuildWoodWall()
    {
        var g = new Node3D();
        var plank = Mat(new Color(0.42f, 0.28f, 0.15f), 0.76f);
        var post = Mat(new Color(0.26f, 0.17f, 0.10f), 0.82f);
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.18f, 1.45f, 0.18f) }, post, new Vector3(-0.56f, 0.725f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.18f, 1.45f, 0.18f) }, post, new Vector3(0.56f, 0.725f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.42f, 0.32f, 0.22f) }, plank, new Vector3(0f, 0.32f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.42f, 0.32f, 0.22f) }, plank, new Vector3(0f, 0.76f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.42f, 0.28f, 0.22f) }, plank, new Vector3(0f, 1.18f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.40f, 0.16f, 0.14f) }, plank, new Vector3(0f, 0.74f, 0.16f), new Vector3(0f, 0f, 28f)));
        return g;
    }

    private static Node3D BuildWoodDoor()
    {
        var g = new Node3D();
        var frame = Mat(new Color(0.22f, 0.26f, 0.30f), 0.48f, 0.65f);
        var leaf = Mat(new Color(0.36f, 0.40f, 0.46f), 0.42f, 0.72f);
        var knob = Mat(new Color(0.95f, 0.76f, 0.24f), 0.3f, 0.8f);
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.18f, 1.85f, 0.28f) }, frame, new Vector3(-0.62f, 0.925f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.18f, 1.85f, 0.28f) }, frame, new Vector3(0.62f, 0.925f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.42f, 0.18f, 0.28f) }, frame, new Vector3(0f, 1.82f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.06f, 1.66f, 0.14f) }, leaf, new Vector3(0f, 0.83f, 0f)));
        g.AddChild(Mesh(new SphereMesh { Radius = 0.06f }, knob, new Vector3(0.36f, 0.86f, 0.11f)));
        return g;
    }

    private static Node3D BuildBarbedWire()
    {
        var g = new Node3D();
        var wire = Mat(new Color(0.54f, 0.56f, 0.60f), 0.35f, 0.8f);
        var post = Mat(new Color(0.30f, 0.22f, 0.14f), 0.82f);
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.10f, 0.68f, 0.10f) }, post, new Vector3(-0.55f, 0.34f, -0.35f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.10f, 0.68f, 0.10f) }, post, new Vector3(0.55f, 0.34f, 0.35f)));
        g.AddChild(Mesh(new TorusMesh { InnerRadius = 0.26f, OuterRadius = 0.31f }, wire, new Vector3(-0.28f, 0.32f, 0f), new Vector3(0f, 45f, 90f)));
        g.AddChild(Mesh(new TorusMesh { InnerRadius = 0.26f, OuterRadius = 0.31f }, wire, new Vector3(0.28f, 0.32f, 0f), new Vector3(0f, -45f, 90f)));
        return g;
    }

    private static Node3D BuildSearchlight()
    {
        var g = new Node3D();
        var steel = Mat(new Color(0.22f, 0.25f, 0.30f), 0.44f, 0.72f);
        var darkMetal = Mat(new Color(0.14f, 0.16f, 0.20f), 0.50f, 0.65f);
        var lens = Mat(new Color(1.0f, 0.88f, 0.54f), 0.15f, emission: new Color(1.0f, 0.76f, 0.32f), energy: 3.6f);

        // Industrial tripod legs & collar
        g.AddChild(Mesh(new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.22f, Height = 0.14f }, darkMetal, new Vector3(0f, 0.42f, 0f)));
        for (var i = 0; i < 3; i++)
        {
            var angle = i * 120f;
            var rad = Mathf.DegToRad(angle);
            var legPos = new Vector3(Mathf.Sin(rad) * 0.26f, 0.22f, Mathf.Cos(rad) * 0.26f);
            g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.06f, 0.56f, 0.06f) }, steel, legPos, new Vector3(-32f, angle, 0f)));
        }
        // Central mast & twin yoke uprights
        g.AddChild(Mesh(new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.08f, Height = 1.65f }, steel, new Vector3(0f, 1.24f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.56f, 0.07f, 0.10f) }, darkMetal, new Vector3(0f, 2.06f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.06f, 0.34f, 0.08f) }, steel, new Vector3(-0.25f, 2.24f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.06f, 0.34f, 0.08f) }, steel, new Vector3(0.25f, 2.24f, 0f)));
        // Angled floodlight housing + glowing lens ring
        var head = new Node3D { Position = new Vector3(0f, 2.34f, 0f), RotationDegrees = new Vector3(-22f, 25f, 0f) };
        head.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.42f, 0.30f, 0.34f) }, darkMetal, Vector3.Zero));
        head.AddChild(Mesh(new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.16f, Height = 0.05f }, lens, new Vector3(0f, 0f, 0.18f), new Vector3(90f, 0f, 0f)));
        g.AddChild(head);
        g.AddChild(new OmniLight3D { Name = "SearchlightOmni", Position = new Vector3(0f, 2.4f, 0f), LightColor = new Color(1.0f, 0.76f, 0.36f), LightEnergy = 6.8f, OmniRange = 17f, OmniAttenuation = 1.3f, ShadowEnabled = false });
        return g;
    }

    private static Node3D BuildTurret()
    {
        var g = new Node3D();
        var steel = Mat(new Color(0.26f, 0.30f, 0.35f), 0.40f, 0.72f);
        var head = new Node3D { Name = "TurretHead", Position = new Vector3(0f, 1.05f, 0f) };
        head.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.54f, 0.34f, 0.62f) }, steel, Vector3.Zero));
        head.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.08f, 0.08f, 0.58f) }, Mat(new Color(0.14f, 0.15f, 0.17f), 0.3f, 0.8f), new Vector3(-0.14f, 0f, 0.46f)));
        head.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.08f, 0.08f, 0.58f) }, Mat(new Color(0.14f, 0.15f, 0.17f), 0.3f, 0.8f), new Vector3(0.14f, 0f, 0.46f)));
        head.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.18f, 0.08f, 0.10f) }, Mat(new Color(0.25f, 0.96f, 0.42f), 0.2f, emission: new Color(0.2f, 0.95f, 0.35f), energy: 2.2f), new Vector3(0f, 0.19f, 0.16f)));
        g.AddChild(Mesh(new CylinderMesh { TopRadius = 0.26f, BottomRadius = 0.46f, Height = 0.95f }, steel, new Vector3(0f, 0.475f, 0f)));
        g.AddChild(head);
        return g;
    }

    private static Node3D BuildGeneratorCore()
    {
        var g = new Node3D();
        var body = Mat(new Color(0.22f, 0.26f, 0.32f), 0.42f, 0.68f);
        var glow = Mat(new Color(0.28f, 0.86f, 1.0f), 0.2f, emission: new Color(0.22f, 0.80f, 1.0f), energy: 3.0f);
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.36f, 1.55f, 1.36f) }, body, new Vector3(0f, 0.775f, 0f)));
        g.AddChild(Mesh(new CylinderMesh { TopRadius = 0.40f, BottomRadius = 0.40f, Height = 1.95f }, glow, new Vector3(0f, 1.05f, 0f)));
        g.AddChild(new OmniLight3D { Position = new Vector3(0f, 2.3f, 0f), LightColor = new Color(0.45f, 0.86f, 1.0f), LightEnergy = 5.4f, OmniRange = 14.5f, OmniAttenuation = 1.3f, ShadowEnabled = false });
        return g;
    }

    private static Node3D BuildWorkbench()
    {
        var g = new Node3D();
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.32f, 0.14f, 0.86f) }, Mat(new Color(0.48f, 0.33f, 0.18f), 0.72f), new Vector3(0f, 0.90f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(1.22f, 0.86f, 0.76f) }, Mat(new Color(0.24f, 0.26f, 0.29f), 0.55f, 0.5f), new Vector3(0f, 0.43f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.42f, 0.18f, 0.18f) }, Mat(new Color(1.0f, 0.84f, 0.36f), 0.2f, emission: new Color(1.0f, 0.78f, 0.28f), energy: 2.5f), new Vector3(0f, 1.12f, -0.22f)));
        g.AddChild(new OmniLight3D { Position = new Vector3(0f, 1.7f, 0f), LightColor = new Color(1.0f, 0.82f, 0.42f), LightEnergy = 2.8f, OmniRange = 6.5f, ShadowEnabled = false });
        return g;
    }

    private static Node3D BuildLootCrate()
    {
        var g = new Node3D();
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.86f, 0.64f, 0.68f) }, Mat(new Color(0.30f, 0.42f, 0.26f), 0.60f), new Vector3(0f, 0.32f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.90f, 0.10f, 0.72f) }, Mat(new Color(0.96f, 0.74f, 0.22f), 0.36f, emission: new Color(0.96f, 0.68f, 0.16f), energy: 1.5f), new Vector3(0f, 0.50f, 0f)));
        return g;
    }

    private static Node3D BuildRuinBlock(Vector3 size)
    {
        var g = new Node3D();
        g.AddChild(Mesh(new BoxMesh { Size = size }, Mat(new Color(0.18f, 0.20f, 0.24f), 0.72f), new Vector3(0f, size.Y * 0.5f, 0f)));
        g.AddChild(Mesh(new BoxMesh { Size = new Vector3(size.X + 0.08f, 0.18f, size.Z + 0.08f) }, Mat(new Color(0.12f, 0.14f, 0.18f), 0.78f), new Vector3(0f, size.Y + 0.04f, 0f)));
        return g;
    }

    private static MeshInstance3D Mesh(Mesh mesh, StandardMaterial3D mat, Vector3 pos, Vector3? rotDeg = null)
    {
        var m = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = pos };
        if (rotDeg.HasValue) m.RotationDegrees = rotDeg.Value;
        return m;
    }

    private static StandardMaterial3D Mat(Color albedo, float roughness, float metallic = 0f, Color? emission = null, float energy = 0f) =>
        new() { AlbedoColor = albedo, Roughness = roughness, Metallic = metallic, EmissionEnabled = emission.HasValue, Emission = emission ?? Colors.Black, EmissionEnergyMultiplier = energy };
}
