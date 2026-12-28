using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Npc;

namespace RainyNightDefense.Game;

public partial class NpcViewLayer : Node3D
{
    private sealed class NpcVisualEntry
    {
        public Node3D Root = null!;
        public Node3D Model = null!;
        public CharacterAnimator Animator = null!;
        public Node3D? RiggedRifle;
        public Label3D Label = null!;
        public bool Flashing;
        public string LastLabelText = string.Empty;
        public Color LastLabelColor;
    }

    private ModelRegistry _models = null!;
    private readonly Dictionary<int, NpcVisualEntry> _views = [];
    private Node3D _beaconRoot = null!;
    private MeshInstance3D _beaconRing = null!;
    private float _pulseTime;

    public void Initialize(ModelRegistry models)
    {
        _models = models;
        _beaconRoot = new Node3D { Name = "DistressBeacon", Visible = false };

        var ringMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.28f, 0.94f, 1.0f),
            EmissionEnabled = true,
            Emission = new Color(0.22f, 0.88f, 1.0f),
            EmissionEnergyMultiplier = 2.6f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _beaconRing = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 1.15f, OuterRadius = 1.32f },
            Position = new Vector3(0f, 0.08f, 0f),
            MaterialOverride = ringMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        _beaconRoot.AddChild(_beaconRing);

        var beamMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.25f, 0.92f, 1.0f, 0.22f),
            EmissionEnabled = true,
            Emission = new Color(0.20f, 0.86f, 1.0f),
            EmissionEnergyMultiplier = 1.8f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _beaconRoot.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.20f, BottomRadius = 0.62f, Height = 12.0f },
            Position = new Vector3(0f, 6.0f, 0f),
            MaterialOverride = beamMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });

        AddChild(_beaconRoot);
    }

    public void SyncAll(GameSimulation sim, float alpha, double delta)
    {
        _pulseTime += (float)delta;
        var activeIds = new HashSet<int>();

        foreach (var s in sim.Survivors.All)
        {
            if (s.Status is not (SurvivorStatus.Recruited or SurvivorStatus.DistressActive)) continue;
            activeIds.Add(s.Id);

            if (!_views.TryGetValue(s.Id, out var entry))
            {
                entry = CreateEntry(s);
                _views[s.Id] = entry;
            }

            var pos = Vec2.Lerp(s.PreviousPosition, s.Position, alpha);
            var angle = Vec2.LerpAngle(s.PreviousFacingAngle, s.FacingAngle, alpha);
            entry.Root.Position = new Vector3(pos.X, 0f, pos.Z);
            entry.Root.Rotation = new Vector3(0f, angle, 0f);

            var moved = Vec2.Distance(s.PreviousPosition, s.Position);
            if (s.Status == SurvivorStatus.DistressActive)
            {
                if (entry.RiggedRifle is not null) entry.RiggedRifle.Visible = false;
                entry.Animator.PlayBest("Wave", "Idle");
            }
            else if (s.Job == NpcJob.Guard)
            {
                if (entry.RiggedRifle is not null) entry.RiggedRifle.Visible = true;
                entry.Animator.PlayBest(moved > 0.015f ? "Run_Gun" : "Idle_Gun", "Idle");
            }
            else
            {
                if (entry.RiggedRifle is not null) entry.RiggedRifle.Visible = false;
                entry.Animator.PlayBest(moved > 0.015f ? "Walk" : "Idle", "Idle");
            }

            var flash = s.HitFlashTimer > 0f;
            if (entry.Flashing != flash)
            {
                entry.Flashing = flash;
                ModelRegistry.SetHitFlash(entry.Model, flash, _models.HitFlashMaterial);
            }

            UpdateLabel(entry, s);
        }

        foreach (var id in _views.Keys.Where(id => !activeIds.Contains(id)).ToList())
        {
            _views[id].Root.QueueFree();
            _views.Remove(id);
        }

        var distress = sim.Survivors.ActiveDistress;
        if (distress is { IsActive: true })
        {
            _beaconRoot.Visible = true;
            _beaconRoot.Position = new Vector3(distress.WorldPos.X, 0f, distress.WorldPos.Z);
            var pulse = 0.92f + MathF.Sin(_pulseTime * 4.5f) * 0.14f;
            _beaconRing.Scale = new Vector3(pulse, 1f, pulse);
        }
        else
        {
            _beaconRoot.Visible = false;
        }
    }

    public void ClearAll()
    {
        foreach (var e in _views.Values) e.Root.QueueFree();
        _views.Clear();
        _beaconRoot.Visible = false;
    }

    private NpcVisualEntry CreateEntry(SurvivorRecord s)
    {
        var root = new Node3D { Name = $"Npc_{s.Id}_{s.Name}" };
        var model = _models.InstantiateModel(s.ModelKey);
        var rifle = CharacterAnimator.FindChildByName(model, "Rifle");
        CharacterAnimator.HideAllBuiltInWeapons(model);
        root.AddChild(model);

        var animator = new CharacterAnimator(model);
        animator.PlayBest("Idle_Gun", "Idle");

        var label = new Label3D
        {
            Position = new Vector3(0f, 2.25f, 0f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 26,
            PixelSize = 0.0085f,
            OutlineModulate = new Color(0.03f, 0.04f, 0.06f),
            OutlineSize = 6,
            NoDepthTest = true
        };
        root.AddChild(label);
        AddChild(root);

        return new NpcVisualEntry { Root = root, Model = model, Animator = animator, RiggedRifle = rifle, Label = label };
    }

    private static void UpdateLabel(NpcVisualEntry entry, SurvivorRecord s)
    {
        string text;
        Color color;
        if (s.Status == SurvivorStatus.DistressActive)
        {
            text = $"📡 求救·{s.Name} ({s.RoleDisplayName})";
            color = new Color(0.35f, 0.96f, 1.0f);
        }
        else if (s.Infection >= 25f)
        {
            text = $"{s.Name} [{s.JobDisplayName}] ⚠感染{Mathf.CeilToInt(s.Infection)}%";
            color = new Color(1.0f, 0.42f, 0.36f);
        }
        else
        {
            text = $"{s.Name} [{s.JobDisplayName}]";
            color = s.Job switch
            {
                NpcJob.Guard => new Color(0.98f, 0.86f, 0.46f),
                NpcJob.Repair => new Color(0.56f, 0.88f, 1.0f),
                _ => new Color(0.46f, 0.96f, 0.66f)
            };
        }

        if (entry.LastLabelText != text) { entry.LastLabelText = text; entry.Label.Text = text; }
        if (entry.LastLabelColor != color) { entry.LastLabelColor = color; entry.Label.Modulate = color; }
    }
}
