using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Game;

public partial class CombatFeedbackLayer : Node3D
{
    private sealed class FloatingNumber
    {
        public Label3D Label = null!;
        public float LifeRemaining;
        public float VelocityY;
    }

    private sealed class ShellCasing
    {
        public MeshInstance3D Mesh = null!;
        public Vector3 Velocity;
        public float LifeRemaining;
    }

    private sealed class ExpandingRing
    {
        public MeshInstance3D Mesh = null!;
        public float LifeRemaining;
        public float MaxLife;
    }

    private readonly List<FloatingNumber> _numbers = [];
    private readonly List<ShellCasing> _shells = [];
    private readonly List<ExpandingRing> _rings = [];
    private readonly List<ExpandingRing> _spitLines = [];
    private readonly Dictionary<int, Node3D> _fireViews = [];
    private readonly Dictionary<int, Node3D> _decoyViews = [];
    private readonly Dictionary<int, Node3D> _acidViews = [];
    private MeshInstance3D _laserLine = null!;
    private StandardMaterial3D _laserMat = null!;
    private StandardMaterial3D _shellMat = null!;
    private StandardMaterial3D _screamMat = null!;
    private StandardMaterial3D _spitMat = null!;
    private StandardMaterial3D _acidPoolMat = null!;
    private StandardMaterial3D _acidRingMat = null!;
    private readonly RandomNumberGenerator _rng = new();

    public override void _Ready()
    {
        _rng.Randomize();
        _shellMat = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.72f, 0.28f), Metallic = 0.85f, Roughness = 0.28f };
        _screamMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.86f, 0.34f, 1.0f, 0.40f),
            EmissionEnabled = true, Emission = new Color(0.80f, 0.24f, 1.0f), EmissionEnergyMultiplier = 1.6f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _spitMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.45f, 1.0f, 0.24f),
            EmissionEnabled = true, Emission = new Color(0.38f, 0.96f, 0.18f), EmissionEnergyMultiplier = 2.8f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _acidPoolMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.30f, 0.88f, 0.22f, 0.48f),
            EmissionEnabled = true, Emission = new Color(0.24f, 0.82f, 0.16f), EmissionEnergyMultiplier = 2.0f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _acidRingMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.62f, 1.0f, 0.36f, 0.78f),
            EmissionEnabled = true, Emission = new Color(0.48f, 1.0f, 0.24f), EmissionEnergyMultiplier = 2.2f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _laserMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.20f, 0.16f, 0.35f),
            EmissionEnabled = true,
            Emission = new Color(1.0f, 0.18f, 0.14f),
            EmissionEnergyMultiplier = 1.8f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _laserLine = new MeshInstance3D
        {
            Name = "LaserSightLine",
            Mesh = new BoxMesh { Size = new Vector3(0.015f, 0.015f, 1.0f) },
            MaterialOverride = _laserMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false
        };
        AddChild(_laserLine);
    }

    public void SpawnDamageNumber(Vector3 worldPos, float amount, bool isCritical, bool isStructure = false)
    {
        var color = isStructure
            ? new Color(1.0f, 0.56f, 0.18f)
            : isCritical ? new Color(1.0f, 0.28f, 0.22f) : new Color(0.96f, 0.96f, 0.98f);
        var spread = isStructure ? 0.52f : 0.35f;
        var label = new Label3D
        {
            Text = isStructure ? $"-{Mathf.CeilToInt(amount)}!" : (isCritical ? $"{Mathf.CeilToInt(amount)}!" : $"{Mathf.CeilToInt(amount)}"),
            Position = worldPos + new Vector3(_rng.RandfRange(-spread, spread), isStructure ? 2.4f : 2.1f, _rng.RandfRange(-spread, spread)),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = isCritical ? 46 : 34,
            PixelSize = 0.012f,
            Modulate = color,
            OutlineModulate = new Color(0.04f, 0.05f, 0.08f),
            OutlineSize = 6,
            NoDepthTest = true
        };
        AddChild(label);
        _numbers.Add(new FloatingNumber { Label = label, LifeRemaining = 0.68f, VelocityY = isCritical ? 2.4f : 1.7f });
    }

    public void SpawnShellCasing(ShotFiredEvent shot)
    {
        if (shot.WeaponId == "sentry_turret") return;
        var origin = new Vector3(shot.MuzzleOrigin.X, shot.MuzzleHeight, shot.MuzzleOrigin.Z);
        var mesh = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.024f, BottomRadius = 0.024f, Height = 0.09f },
            MaterialOverride = _shellMat,
            Position = origin,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(mesh);
        var vel = new Vector3(_rng.RandfRange(1.5f, 3.2f), _rng.RandfRange(2.4f, 3.8f), _rng.RandfRange(-1.8f, 1.8f));
        _shells.Add(new ShellCasing { Mesh = mesh, Velocity = vel, LifeRemaining = 0.55f });
    }

    public void SpawnScreamWave(Vec2 center)
    {
        var mesh = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.95f, OuterRadius = 0.99f },
            MaterialOverride = _screamMat,
            Position = new Vector3(center.X, 0.28f, center.Z),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(mesh);
        _rings.Add(new ExpandingRing { Mesh = mesh, LifeRemaining = 0.65f, MaxLife = 0.65f });
    }

    public void SpawnAcidSpit(Vec2 from, Vec2 to)
    {
        var start = new Vector3(from.X, 1.25f, from.Z);
        var end = new Vector3(to.X, 0.22f, to.Z);
        var len = (end - start).Length();
        if (len < 0.2f) return;
        var mesh = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.11f, 0.11f, len) },
            MaterialOverride = _spitMat,
            Position = (start + end) * 0.5f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(mesh);
        mesh.LookAt(end, Vector3.Up);
        _spitLines.Add(new ExpandingRing { Mesh = mesh, LifeRemaining = 0.22f, MaxLife = 0.22f });
    }

    public void SyncAll(GameSimulation sim, Vector3 aimWorldPoint, bool showLaser, double delta)
    {
        var dt = (float)delta;
        UpdateLaser(sim, aimWorldPoint, showLaser);
        SyncHazards(sim);

        for (var i = _numbers.Count - 1; i >= 0; i--)
        {
            var n = _numbers[i];
            n.LifeRemaining -= dt;
            n.Label.Position += new Vector3(0f, n.VelocityY * dt, 0f);
            n.VelocityY *= 0.94f;
            var alpha = Mathf.Clamp(n.LifeRemaining / 0.35f, 0f, 1f);
            n.Label.Modulate = new Color(n.Label.Modulate.R, n.Label.Modulate.G, n.Label.Modulate.B, alpha);
            if (n.LifeRemaining <= 0f) { n.Label.QueueFree(); _numbers.RemoveAt(i); }
        }

        for (var i = _shells.Count - 1; i >= 0; i--)
        {
            var s = _shells[i];
            s.LifeRemaining -= dt;
            s.Velocity.Y -= 12f * dt;
            s.Mesh.Position += s.Velocity * dt;
            if (s.Mesh.Position.Y < 0.04f) { s.Mesh.Position = new Vector3(s.Mesh.Position.X, 0.04f, s.Mesh.Position.Z); s.Velocity *= 0.3f; }
            s.Mesh.RotateX(14f * dt);
            s.Mesh.RotateZ(11f * dt);
            if (s.LifeRemaining <= 0f) { s.Mesh.QueueFree(); _shells.RemoveAt(i); }
        }

        for (var i = _rings.Count - 1; i >= 0; i--)
        {
            var r = _rings[i];
            r.LifeRemaining -= dt;
            var t = 1f - Mathf.Clamp(r.LifeRemaining / r.MaxLife, 0f, 1f);
            var scale = 1.0f + t * 8.5f;
            r.Mesh.Scale = new Vector3(scale, 1f, scale);
            if (r.LifeRemaining <= 0f) { r.Mesh.QueueFree(); _rings.RemoveAt(i); }
        }

        for (var i = _spitLines.Count - 1; i >= 0; i--)
        {
            _spitLines[i].LifeRemaining -= dt;
            if (_spitLines[i].LifeRemaining <= 0f) { _spitLines[i].Mesh.QueueFree(); _spitLines.RemoveAt(i); }
        }
    }

    private void UpdateLaser(GameSimulation sim, Vector3 aimWorldPoint, bool showLaser)
    {
        if (!showLaser || sim.IsGameOver) { _laserLine.Visible = false; return; }
        var p = sim.Player.Position;
        var fwd = RainyNightDefense.Core.Math.Vec2.FromAngle(sim.Player.AimAngle);
        var start = new Vector3(p.X + fwd.X * 0.65f, 1.08f, p.Z + fwd.Z * 0.65f);
        var end = new Vector3(aimWorldPoint.X, 1.08f, aimWorldPoint.Z);
        var len = (end - start).Length();
        if (len < 0.25f) { _laserLine.Visible = false; return; }

        _laserLine.Visible = true;
        _laserLine.Scale = new Vector3(sim.Player.IsAimingFocused ? 1.6f : 1.0f, 1f, len);
        _laserLine.Position = (start + end) * 0.5f;
        _laserLine.LookAt(end, Vector3.Up);
        _laserMat.AlbedoColor = sim.Player.IsAimingFocused
            ? new Color(1.0f, 0.25f, 0.20f, 0.72f)
            : new Color(1.0f, 0.20f, 0.16f, 0.32f);
    }

    private void SyncHazards(GameSimulation sim)
    {
        var fireIds = new HashSet<int>();
        foreach (var f in sim.Hazards.FireZones)
        {
            fireIds.Add(f.Id);
            if (_fireViews.ContainsKey(f.Id)) continue;
            var root = new Node3D { Position = new Vector3(f.Center.X, 0.05f, f.Center.Z) };
            root.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = f.Radius, BottomRadius = f.Radius, Height = 0.06f },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.86f, 0.24f, 0.06f, 0.42f),
                    EmissionEnabled = true, Emission = new Color(0.95f, 0.28f, 0.05f), EmissionEnergyMultiplier = 2.0f,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            });
            root.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = f.Radius * 0.45f, OuterRadius = f.Radius * 0.65f },
                Position = new Vector3(0f, 0.05f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(1.0f, 0.68f, 0.16f, 0.72f),
                    EmissionEnabled = true, Emission = new Color(1.0f, 0.56f, 0.10f), EmissionEnergyMultiplier = 2.8f,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            });
            root.AddChild(new GpuParticles3D
            {
                Amount = 24,
                Lifetime = 0.75f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                ProcessMaterial = new ParticleProcessMaterial
                {
                    EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
                    EmissionSphereRadius = f.Radius * 0.65f,
                    Direction = Vector3.Up,
                    Spread = 22f,
                    InitialVelocityMin = 1.6f,
                    InitialVelocityMax = 3.2f,
                    Gravity = Vector3.Zero
                },
                DrawPass1 = new BoxMesh
                {
                    Size = new Vector3(0.14f, 0.28f, 0.14f),
                    Material = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(1.0f, 0.66f, 0.16f),
                        EmissionEnabled = true, Emission = new Color(1.0f, 0.50f, 0.08f), EmissionEnergyMultiplier = 3.0f,
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                    }
                }
            });
            root.AddChild(new OmniLight3D { Position = new Vector3(0f, 1.4f, 0f), LightColor = new Color(1.0f, 0.52f, 0.16f), LightEnergy = 7.0f, OmniRange = 12f, ShadowEnabled = false });
            AddChild(root);
            _fireViews[f.Id] = root;
        }
        foreach (var id in _fireViews.Keys.Where(id => !fireIds.Contains(id)).ToList()) { _fireViews[id].QueueFree(); _fireViews.Remove(id); }

        var decoyIds = new HashSet<int>();
        foreach (var d in sim.Hazards.Decoys)
        {
            decoyIds.Add(d.Id);
            if (_decoyViews.ContainsKey(d.Id)) continue;
            var root = new Node3D { Position = new Vector3(d.Center.X, 0.12f, d.Center.Z) };
            root.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = 0.4f, OuterRadius = 0.56f },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(1.0f, 0.24f, 0.24f), EmissionEnabled = true,
                    Emission = new Color(1.0f, 0.18f, 0.18f), EmissionEnergyMultiplier = 3.0f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            });
            AddChild(root);
            _decoyViews[d.Id] = root;
        }
        foreach (var id in _decoyViews.Keys.Where(id => !decoyIds.Contains(id)).ToList()) { _decoyViews[id].QueueFree(); _decoyViews.Remove(id); }

        var acidIds = new HashSet<int>();
        foreach (var a in sim.Hazards.AcidZones)
        {
            acidIds.Add(a.Id);
            if (_acidViews.ContainsKey(a.Id)) continue;
            var root = new Node3D { Position = new Vector3(a.Center.X, 0.04f, a.Center.Z) };
            root.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = a.Radius, BottomRadius = a.Radius, Height = 0.06f },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = _acidPoolMat
            });
            root.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = a.Radius - 0.12f, OuterRadius = a.Radius },
                Position = new Vector3(0f, 0.04f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = _acidRingMat
            });
            AddChild(root);
            _acidViews[a.Id] = root;
        }
        foreach (var id in _acidViews.Keys.Where(id => !acidIds.Contains(id)).ToList()) { _acidViews[id].QueueFree(); _acidViews.Remove(id); }
    }
}
