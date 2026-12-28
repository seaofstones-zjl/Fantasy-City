using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Game;

public partial class EntityViewPool : Node3D
{
    private sealed class TracerVisual
    {
        public MeshInstance3D Node = null!;
        public float LifeRemaining;
    }

    private sealed class ZombieVisualEntry
    {
        public Node3D Root = null!;
        public CharacterAnimator Animator = null!;
        public Label3D? Badge;
        public bool Flashing;
        public float SpeedJitter;
    }

    private const int MaxTier0Skeletons = 60;
    public (int Tier0, int Tier1, int Tier2) LastLodCounts { get; private set; }

    private ModelRegistry _models = null!;
    private Node3D _playerRoot = null!;
    private Node3D _playerModel = null!;
    private CharacterAnimator _playerAnimator = null!;
    private Node3D? _riggedRifle;
    private Node3D? _riggedShotgun;
    private Node3D? _pistolMount;
    private Node3D? _fallbackWeaponMount;
    private Node3D? _activeWeaponModel;
    private string _activeWeaponAssetId = string.Empty;
    private OmniLight3D _muzzleLight = null!;
    private float _muzzleFlashTimer;
    private bool _playerFlashing;
    private MeshInstance3D _aimReticle = null!;

    private readonly Dictionary<int, ZombieVisualEntry> _zombieViews = [];
    private readonly List<TracerVisual> _tracers = [];
    private StandardMaterial3D _tracerMat = null!;
    private readonly RandomNumberGenerator _rng = new();

    public void Initialize(ModelRegistry models)
    {
        _rng.Randomize();
        _models = models;
        _tracerMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.92f, 0.56f),
            EmissionEnabled = true, Emission = new Color(1.0f, 0.82f, 0.34f),
            EmissionEnergyMultiplier = 4.0f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };

        _playerRoot = new Node3D { Name = "PlayerView" };
        _playerModel = _models.InstantiateModel("player");
        _riggedRifle = CharacterAnimator.FindChildByName(_playerModel, "Rifle");
        _riggedShotgun = CharacterAnimator.FindChildByName(_playerModel, "Shotgun");
        CharacterAnimator.HideAllBuiltInWeapons(_playerModel);
        _playerRoot.AddChild(_playerModel);
        _playerAnimator = new CharacterAnimator(_playerModel);
        _playerAnimator.PlayBest("Idle_Gun", "Idle");

        if (_riggedRifle is not null && _riggedRifle.GetParent() is Node handParent)
        {
            _pistolMount = new Node3D { Name = "PistolMount", Transform = _riggedRifle.Transform, Visible = false };
            _pistolMount.AddChild(_models.InstantiateModel("silenced_pistol"));
            handParent.AddChild(_pistolMount);
        }
        else
        {
            _fallbackWeaponMount = new Node3D { Name = "WeaponMount", Position = new Vector3(0.24f, 1.04f, 0.32f) };
            _playerRoot.AddChild(_fallbackWeaponMount);
        }

        _playerRoot.AddChild(new SpotLight3D
        {
            Name = "TacticalFlashlight",
            Position = new Vector3(0.20f, 1.32f, 0.45f),
            RotationDegrees = new Vector3(-6f, 180f, 0f),
            LightColor = new Color(1.0f, 0.95f, 0.82f),
            LightEnergy = 7.5f, SpotRange = 24f, SpotAngle = 32f, SpotAttenuation = 1.2f,
            ShadowEnabled = false
        });

        _muzzleLight = new OmniLight3D
        {
            Name = "MuzzleFlashLight",
            Position = new Vector3(0.24f, 1.2f, 0.95f),
            LightColor = new Color(1.0f, 0.78f, 0.32f), LightEnergy = 0f, OmniRange = 8.0f,
            ShadowEnabled = false
        };
        _playerRoot.AddChild(_muzzleLight);
        AddChild(_playerRoot);

        _aimReticle = new MeshInstance3D
        {
            Name = "AimReticle",
            Mesh = new TorusMesh { InnerRadius = 0.22f, OuterRadius = 0.28f },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.32f, 0.96f, 1.0f),
                EmissionEnabled = true, Emission = new Color(0.26f, 0.92f, 1.0f),
                EmissionEnergyMultiplier = 2.2f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
            }
        };
        AddChild(_aimReticle);
    }

    public void SyncViews(GameSimulation sim, float alpha, Vector3 aimWorldPoint, bool showReticle, double delta)
    {
        var pPos = Vec2.Lerp(sim.Player.PreviousPosition, sim.Player.Position, alpha);
        var pAngle = Vec2.LerpAngle(sim.Player.PreviousAimAngle, sim.Player.AimAngle, alpha);
        _playerRoot.Position = new Vector3(pPos.X, 0f, pPos.Z);
        var rollPitch = sim.Player.IsRolling && !_playerAnimator.HasAnimations ? 0.55f : 0f;
        _playerRoot.Rotation = new Vector3(rollPitch, pAngle, 0f);

        var movedDist = Vec2.Distance(sim.Player.PreviousPosition, sim.Player.Position);
        if (sim.Player.IsDead) _playerAnimator.PlayBest("Death");
        else if (sim.Player.IsRolling) _playerAnimator.PlayBest("Duck", "Run");
        else if (movedDist > 0.015f) _playerAnimator.PlayBest("Run_Gun", "Walk_Gun", "Run");
        else _playerAnimator.PlayBest("Idle_Gun", "Idle");

        SyncPlayerWeaponVisual(sim.ActiveWeapon.Config.AssetId, !sim.Player.IsDead);

        var pFlash = sim.Player.HitFlashTimer > 0f;
        if (pFlash != _playerFlashing)
        {
            _playerFlashing = pFlash;
            ModelRegistry.SetHitFlash(_playerModel, pFlash, _models.HitFlashMaterial);
        }

        _aimReticle.Visible = showReticle;
        _aimReticle.Position = new Vector3(aimWorldPoint.X, 1.2f, aimWorldPoint.Z);

        SyncZombies(sim, alpha, (float)delta);
        UpdateEffects((float)delta);
    }

    public void SpawnShotEffect(ShotFiredEvent shot)
    {
        if (shot.WeaponId != "sentry_turret") { _muzzleFlashTimer = 0.055f; _muzzleLight.LightEnergy = 6.0f; }

        var start = new Vector3(shot.MuzzleOrigin.X, shot.MuzzleHeight, shot.MuzzleOrigin.Z);
        foreach (var end2D in shot.PelletEndPoints)
        {
            var end = new Vector3(end2D.X, shot.MuzzleHeight, end2D.Z);
            var len = (end - start).Length();
            if (len < 0.08f) continue;
            var mesh = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.028f, 0.028f, len) },
                MaterialOverride = _tracerMat,
                Position = (start + end) * 0.5f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            AddChild(mesh);
            mesh.LookAt(end, Vector3.Up);
            _tracers.Add(new TracerVisual { Node = mesh, LifeRemaining = 0.06f });
        }
    }

    public void ClearAllZombies()
    {
        foreach (var entry in _zombieViews.Values) entry.Root.QueueFree();
        _zombieViews.Clear();
    }

    private void SyncPlayerWeaponVisual(string assetId, bool alive)
    {
        if (_riggedRifle is not null)
        {
            _riggedRifle.Visible = alive && string.Equals(assetId, "m4a1", StringComparison.OrdinalIgnoreCase);
            if (_riggedShotgun is not null) _riggedShotgun.Visible = alive && string.Equals(assetId, "shotgun_870", StringComparison.OrdinalIgnoreCase);
            if (_pistolMount is not null) _pistolMount.Visible = alive && string.Equals(assetId, "silenced_pistol", StringComparison.OrdinalIgnoreCase);
            return;
        }
        if (_fallbackWeaponMount is null) return;
        _fallbackWeaponMount.Visible = alive;
        if (alive) EnsureWeaponModel(assetId);
    }

    private void EnsureWeaponModel(string assetId)
    {
        if (_fallbackWeaponMount is null) return;
        if (string.Equals(_activeWeaponAssetId, assetId, StringComparison.OrdinalIgnoreCase)) return;
        _activeWeaponModel?.QueueFree();
        _activeWeaponModel = _models.InstantiateModel(assetId);
        _fallbackWeaponMount.AddChild(_activeWeaponModel);
        _activeWeaponAssetId = assetId;
    }

    private void SyncZombies(GameSimulation sim, float alpha, float dt)
    {
        var aliveIds = new HashSet<int>();
        var t0 = 0; var t1 = 0; var t2 = 0;
        var pPos = sim.Player.Position;

        foreach (var z in sim.Zombies)
        {
            if (z.IsDead) continue;
            aliveIds.Add(z.Id);
            if (!_zombieViews.TryGetValue(z.Id, out var entry))
            {
                var assetId = z.TypeId switch
                {
                    "breacher" => "zombie_breacher",
                    "screamer" => "zombie_screamer",
                    "spitter" => "zombie_spitter",
                    "flanker" => "zombie_flanker",
                    "runner" => "zombie_runner",
                    _ => "zombie_basic"
                };
                var view = _models.InstantiateModel(assetId);
                view.Name = $"Zombie_{z.Id}_{z.TypeId}";
                Label3D? badge = null;
                if (z.IsEliteTurned)
                {
                    view.Scale = Vector3.One * 1.18f;
                    badge = AddZombieBadge(view, $"★ 尸变·{z.EliteName} ({z.EliteRoleTag})", new Color(1.0f, 0.38f, 0.30f), 2.35f);
                }
                else if (z.TypeId == "screamer") badge = AddZombieBadge(view, "尖啸者", new Color(0.84f, 0.46f, 1.0f), 2.15f);
                else if (z.TypeId == "spitter") badge = AddZombieBadge(view, "吐酸者", new Color(0.42f, 1.0f, 0.34f), 2.15f);
                else if (z.TypeId == "flanker") badge = AddZombieBadge(view, "潜行者", new Color(0.34f, 0.94f, 1.0f), 2.10f);
                else if (z.TypeId == "breacher") badge = AddZombieBadge(view, "破门巨尸", new Color(1.0f, 0.68f, 0.24f), 2.55f);

                AddChild(view);
                var jitter = _rng.RandfRange(0.86f, 1.15f);
                entry = new ZombieVisualEntry
                {
                    Root = view,
                    Animator = new CharacterAnimator(view, jitter),
                    Badge = badge,
                    SpeedJitter = jitter
                };
                _zombieViews[z.Id] = entry;
            }

            var pos = Vec2.Lerp(z.PreviousPosition, z.Position, alpha);
            var angle = Vec2.LerpAngle(z.PreviousFacingAngle, z.FacingAngle, alpha);
            entry.Root.Position = new Vector3(pos.X, 0f, pos.Z);
            entry.Root.Rotation = new Vector3(0f, angle, 0f);

            var dist = Vec2.Distance(pPos, pos);
            int tier;
            if (dist < 20f && t0 < MaxTier0Skeletons) { tier = 0; t0++; }
            else if (dist < 35f) { tier = 1; t1++; }
            else { tier = 2; t2++; }

            if (tier < 2)
            {
                if (z.HitFlashTimer > 0f) entry.Animator.PlayBest("HitReact", "Idle");
                else if (z.AttackCooldown > z.AttackInterval * 0.6f) entry.Animator.PlayBest("Run_Attack", "Idle_Attack", "Run");
                else if (z.TypeId is "runner" or "flanker") entry.Animator.PlayBest("Run", "Run_Arms", "Walk");
                else entry.Animator.PlayBest("Run_Arms", "Walk", "Run");
            }
            entry.Animator.SetLodMode(tier, dt);
            if (entry.Badge is not null) entry.Badge.Visible = tier < 2;

            var flash = z.HitFlashTimer > 0f;
            if (entry.Flashing != flash)
            {
                entry.Flashing = flash;
                ModelRegistry.SetHitFlash(entry.Root, flash, _models.HitFlashMaterial);
            }
        }
        LastLodCounts = (t0, t1, t2);

        foreach (var id in _zombieViews.Keys.Where(id => !aliveIds.Contains(id)).ToList())
        {
            _zombieViews[id].Root.QueueFree();
            _zombieViews.Remove(id);
        }
    }

    private static Label3D AddZombieBadge(Node3D view, string text, Color color, float yHeight)
    {
        var label = new Label3D
        {
            Text = text,
            Position = new Vector3(0f, yHeight, 0f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 24,
            PixelSize = 0.0085f,
            Modulate = color,
            OutlineModulate = new Color(0.04f, 0.02f, 0.04f),
            OutlineSize = 6,
            NoDepthTest = true
        };
        view.AddChild(label);
        return label;
    }

    private void UpdateEffects(float dt)
    {
        if (_muzzleFlashTimer > 0f)
        {
            _muzzleFlashTimer = Mathf.Max(0f, _muzzleFlashTimer - dt);
            if (_muzzleFlashTimer <= 0f) _muzzleLight.LightEnergy = 0f;
        }
        for (var i = _tracers.Count - 1; i >= 0; i--)
        {
            _tracers[i].LifeRemaining -= dt;
            if (_tracers[i].LifeRemaining <= 0f) { _tracers[i].Node.QueueFree(); _tracers.RemoveAt(i); }
        }
    }
}
