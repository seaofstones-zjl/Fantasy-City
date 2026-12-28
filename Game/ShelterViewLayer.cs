using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game;

public partial class ShelterViewLayer : Node3D
{
    private ModelRegistry _models = null!;
    private readonly Dictionary<int, Node3D> _buildingViews = [];
    private readonly Dictionary<int, Node3D?> _turretHeads = [];
    private readonly Dictionary<int, OmniLight3D?> _powerLights = [];
    private readonly Dictionary<int, bool> _buildingFlashing = [];
    private readonly Dictionary<int, Node3D> _lootViews = [];
    private readonly Dictionary<int, bool> _lootVisualState = [];
    private MeshInstance3D _proximityHighlight = null!;

    private MeshInstance3D _ghostPreview = null!;
    private StandardMaterial3D _ghostValidMat = null!;
    private StandardMaterial3D _ghostInvalidMat = null!;
    private float _pulseTime;

    public void Initialize(ModelRegistry models)
    {
        _models = models;
        var softRingMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.55f, 0.96f, 0.80f, 0.45f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = new Color(0.42f, 0.94f, 0.72f),
            EmissionEnergyMultiplier = 1.4f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _proximityHighlight = new MeshInstance3D
        {
            Name = "ProximityLootHighlight",
            Mesh = new TorusMesh { InnerRadius = 0.56f, OuterRadius = 0.61f },
            MaterialOverride = softRingMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false
        };
        AddChild(_proximityHighlight);
        _ghostValidMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.22f, 0.95f, 0.48f, 0.45f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _ghostInvalidMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.98f, 0.25f, 0.22f, 0.48f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };

        _ghostPreview = new MeshInstance3D
        {
            Name = "BuildGhostPreview",
            Mesh = new BoxMesh { Size = new Vector3(1.42f, 1.35f, 1.42f) },
            MaterialOverride = _ghostValidMat,
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(_ghostPreview);
    }

    public void SyncAll(GameSimulation sim, bool buildMode, string selectedBuildingId, GridPos hoverGrid, double delta)
    {
        _pulseTime += (float)delta;
        SyncBuildings(sim);
        SyncLootContainers(sim);
        UpdateBuildGhost(sim, buildMode, selectedBuildingId, hoverGrid);
    }

    private void SyncBuildings(GameSimulation sim)
    {
        var aliveIds = new HashSet<int>();
        foreach (var b in sim.Shelter.Buildings)
        {
            if (b.IsDestroyed) continue;
            aliveIds.Add(b.Id);

            if (!_buildingViews.TryGetValue(b.Id, out var view))
            {
                view = _models.InstantiateModel(b.Config.AssetId);
                view.Name = $"Building_{b.Id}_{b.Config.Id}";
                var worldPos = sim.World.GridToWorldCenter(b.GridPos);
                view.Position = new Vector3(worldPos.X, 0f, worldPos.Z);
                AttachFunctionalLightIfMissing(view, b.Config.AssetId);
                AddChild(view);
                _buildingViews[b.Id] = view;
                _turretHeads[b.Id] = b.Config.IsTurret
                    ? (view.FindChild("TurretHead", true, false) as Node3D ?? view.GetChildOrNull<Node3D>(0))
                    : null;
                _powerLights[b.Id] = (b.Config.RequiresPower && b.Config.LightRadius > 0f)
                    ? view.FindChild("SearchlightOmni", true, false) as OmniLight3D
                    : null;
            }

            if (b.Config.IsTurret && _turretHeads.TryGetValue(b.Id, out var head) && head is not null)
                head.Rotation = new Vector3(0f, b.FacingAngle, 0f);

            if (_powerLights.TryGetValue(b.Id, out var omni) && omni is not null)
                omni.Visible = sim.Shelter.IsBasePowered;

            var flash = b.HitFlashTimer > 0f;
            if (!_buildingFlashing.TryGetValue(b.Id, out var prevFlash) || prevFlash != flash)
            {
                _buildingFlashing[b.Id] = flash;
                ModelRegistry.SetHitFlash(view, flash, _models.HitFlashMaterial);
            }
        }

        var toRemove = _buildingViews.Keys.Where(id => !aliveIds.Contains(id)).ToList();
        foreach (var id in toRemove)
        {
            _buildingViews[id].QueueFree();
            _buildingViews.Remove(id);
            _turretHeads.Remove(id);
            _powerLights.Remove(id);
            _buildingFlashing.Remove(id);
        }
    }

    private void AttachFunctionalLightIfMissing(Node3D view, string assetId)
    {
        if (!_models.HasExternalScene(assetId)) return;
        if (assetId == "generator_core")
        {
            view.AddChild(new OmniLight3D { Name = "GeneratorOmni", Position = new Vector3(0f, 2.3f, 0f), LightColor = new Color(0.45f, 0.86f, 1.0f), LightEnergy = 5.6f, OmniRange = 14.5f, OmniAttenuation = 1.3f, ShadowEnabled = false });
        }
        else if (assetId == "searchlight")
        {
            view.AddChild(new OmniLight3D { Name = "SearchlightOmni", Position = new Vector3(0f, 2.6f, 0f), LightColor = new Color(1.0f, 0.78f, 0.38f), LightEnergy = 6.8f, OmniRange = 17f, OmniAttenuation = 1.3f, ShadowEnabled = false });
        }
        else if (assetId == "workbench")
        {
            view.AddChild(new OmniLight3D { Name = "WorkbenchOmni", Position = new Vector3(0f, 1.7f, 0f), LightColor = new Color(1.0f, 0.82f, 0.42f), LightEnergy = 3.0f, OmniRange = 6.5f, ShadowEnabled = false });
        }
    }

    private void SyncLootContainers(GameSimulation sim)
    {
        var streamCull = sim.World.Width > 160;
        const float loadDistSq = 48f * 48f;
        const float unloadDistSq = 58f * 58f;
        var pPos = sim.Player.Position;

        foreach (var l in sim.LootContainers)
        {
            var distSq = streamCull ? Vec2.DistanceSquared(pPos, l.WorldPos) : 0f;
            var hasView = _lootViews.TryGetValue(l.Id, out var view);

            if (streamCull && distSq > unloadDistSq)
            {
                if (hasView)
                {
                    view!.QueueFree();
                    _lootViews.Remove(l.Id);
                    _lootVisualState.Remove(l.Id);
                }
                continue;
            }

            if (!hasView)
            {
                if (streamCull && distSq > loadDistSq) continue;
                view = _models.InstantiateModel(l.AssetId);
                view.Name = $"Loot_{l.Id}_{l.AssetId}";
                view.Position = new Vector3(l.WorldPos.X, 0f, l.WorldPos.Z);
                view.RotationDegrees = new Vector3(0f, l.YawDeg, 0f);
                AddChild(view);
                _lootViews[l.Id] = view;
                _lootVisualState[l.Id] = l.IsLooted;
                if (l.IsLooted && string.Equals(l.AssetId, "loot_crate", StringComparison.OrdinalIgnoreCase))
                    view.Scale = new Vector3(0.95f, 0.55f, 0.95f);
            }

            if (_lootVisualState[l.Id] != l.IsLooted)
            {
                _lootVisualState[l.Id] = l.IsLooted;
                if (string.Equals(l.AssetId, "loot_crate", StringComparison.OrdinalIgnoreCase))
                    view!.Scale = l.IsLooted ? new Vector3(0.95f, 0.55f, 0.95f) : Vector3.One;
            }
        }

        // Single pooled soft highlight ring shown only when player is within 4.0m of an unlooted container
        var nearby = sim.FindNearestUnlootedContainer(4.0f);
        if (nearby is not null)
        {
            _proximityHighlight.Visible = true;
            _proximityHighlight.Position = new Vector3(nearby.WorldPos.X, 0.08f, nearby.WorldPos.Z);
            var scale = 0.96f + MathF.Sin(_pulseTime * 3.2f) * 0.06f;
            _proximityHighlight.Scale = new Vector3(scale, 1f, scale);
        }
        else
        {
            _proximityHighlight.Visible = false;
        }
    }

    private void UpdateBuildGhost(GameSimulation sim, bool buildMode, string selectedBuildingId, GridPos hoverGrid)
    {
        if (!buildMode)
        {
            _ghostPreview.Visible = false;
            return;
        }

        _ghostPreview.Visible = true;
        var pos = sim.World.GridToWorldCenter(hoverGrid);
        _ghostPreview.Position = new Vector3(pos.X, 0.68f, pos.Z);
        var valid = sim.Shelter.CanPlaceAt(sim.World, sim.Player, sim.Inventory, selectedBuildingId, hoverGrid, out _);
        _ghostPreview.MaterialOverride = valid ? _ghostValidMat : _ghostInvalidMat;
    }
}
