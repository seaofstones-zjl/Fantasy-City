using RainyNightDefense.Core.AI;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Npc;
using RainyNightDefense.Core.Save;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core;

public readonly record struct PlayerInputFrame(
    Vec2 MoveDirection,
    Vec2 AimDirection,
    bool FireHeld,
    bool FireJustPressed,
    bool ReloadPressed,
    int? SwitchWeaponIndex = null,
    bool InteractPressed = false,
    bool HealPressed = false,
    bool TriggerNightPressed = false,
    bool RollPressed = false,
    bool AdsHeld = false,
    bool ThrowMolotovPressed = false,
    bool ThrowDecoyPressed = false);

public sealed class GameSimulation
{
    public const float FixedDt = 1f / 60f;
    public const int AiSubTickInterval = 6;
    public int MaxActiveZombies { get; set; } = 80;

    private readonly CombatSystem _combat;
    private readonly Random _rng;
    private readonly WorldPreset _preset;
    private readonly LootCatalog _lootCatalog;
    private readonly ZombieCatalog _zombieCatalog;
    private readonly List<GridPos> _spawnCells;
    private readonly List<ZombieState> _zombies = [];
    private readonly List<WeaponState> _weapons = [];
    private readonly List<LootContainerState> _lootContainers = [];
    private readonly HashSet<int> _rewardedEliteZombieIds = [];
    private readonly HashSet<string> _populatedBuildingIds = [];
    private int _nextZombieId = 1;
    private float _arenaSpawnTimer = 1.0f;

    public WorldGrid World { get; }
    public PlayerState Player { get; }
    public InventoryState Inventory { get; } = new();
    public ShelterSystem Shelter { get; }
    public HordeDirector Director { get; }
    public FlowField FlowField { get; }
    public FlowField FlankFlowField { get; }
    public InfluenceMap InfluenceMap { get; }
    public TacticalHazardSystem Hazards { get; } = new();
    public SurvivorPoolSystem Survivors { get; } = new();
    public IReadOnlyList<ZombieState> Zombies => _zombies;
    public IReadOnlyList<WeaponState> Weapons => _weapons;
    public IReadOnlyList<LootContainerState> LootContainers => _lootContainers;
    public WeaponState ActiveWeapon => _weapons[Player.ActiveWeaponIndex];
    public bool IsSurvivalMode { get; }
    public bool UseFiniteReserveAmmo { get; set; }
    public int TickCount { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public int KillCount { get; private set; }
    public bool AutoSpawnEnabled { get; set; } = true;
    public bool IsCoreDestroyed => Shelter.IsGeneratorDestroyed;
    public bool IsGameOver => Player.IsDead || IsCoreDestroyed;

    public event Action<ShotFiredEvent>? OnShotFired;
    public event Action<ZombieHitEvent>? OnZombieHit;
    public event Action<ZombieKilledEvent>? OnZombieKilled;
    public event Action<PlayerDamagedEvent>? OnPlayerDamaged;
    public event Action<BuildingDamagedEvent>? OnBuildingDamaged;
    public event Action? OnBuildingChanged;
    public event Action<DayPhase, int>? OnPhaseChanged;
    public event Action<string>? OnToastMessage;
    public event Action<Vec2>? OnSonicScream;
    public event Action<Vec2, Vec2>? OnAcidSpit;

    public GameSimulation(IDataSource dataSource, string? worldPresetId = null, Random? rng = null)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        _rng = rng ?? new Random();
        _combat = new CombatSystem(_rng);

        foreach (var cfg in JsonDataLoader.LoadWeapons(dataSource)) _weapons.Add(new WeaponState(cfg));
        _preset = JsonDataLoader.LoadWorldPresets(dataSource).GetPresetOrDefault(worldPresetId);
        World = new WorldGrid(_preset);
        _spawnCells = World.GetEdgeSpawnCells();
        Shelter = new ShelterSystem(JsonDataLoader.LoadBuildings(dataSource));
        _lootCatalog = JsonDataLoader.LoadLootTables(dataSource);
        _zombieCatalog = JsonDataLoader.LoadZombies(dataSource);
        Director = new HordeDirector(JsonDataLoader.LoadWaves(dataSource));
        FlowField = new FlowField(World);
        FlankFlowField = new FlowField(World);
        InfluenceMap = new InfluenceMap(World.Width, World.Height);

        IsSurvivalMode = _preset.InitialBuildings.Count > 0 || _preset.LootSpawns.Count > 0;
        UseFiniteReserveAmmo = IsSurvivalMode;
        Director.Enabled = IsSurvivalMode;
        Director.OnPhaseChanged += (phase, day) => OnPhaseChanged?.Invoke(phase, day);
        Director.OnDaySurvived += HandleDaySurvived;

        var spawn = IsSurvivalMode ? World.GridToWorldCenter(new GridPos(World.BaseCenter.X, World.BaseCenter.Y + 2)) : World.BaseCenterWorld;
        Player = new PlayerState(spawn);
        InitializeShelterAndLoot();
    }

    public void Step(PlayerInputFrame input)
    {
        TickCount++;
        ElapsedSeconds += FixedDt;
        Player.SnapshotPrevious();
        foreach (var z in _zombies) z.SnapshotPrevious();

        Player.TickTimers(FixedDt);
        foreach (var w in _weapons) w.Tick(FixedDt, Inventory, UseFiniteReserveAmmo);

        HandleWeaponSwitch(input.SwitchWeaponIndex);
        UpdatePlayerMovementAndAim(input);
        HandleUtilityInputs(input);
        HandleCombatInput(input);

        Hazards.Tick(FixedDt, _zombies, h => OnZombieHit?.Invoke(h), HandleZombieKilled);
        Hazards.TickAcidZones(FixedDt, World, Player, Shelter, IsGameOver,
            d => OnPlayerDamaged?.Invoke(d),
            bd => { OnBuildingDamaged?.Invoke(bd); OnBuildingChanged?.Invoke(); });

        if (TickCount % 36 == 0 && InfluenceMap.HasSignificantHeat && _zombies.Any(z => z.FlankWeight > 0f))
            FlankFlowField.RebuildWithHeat(World, World.BaseCenter, InfluenceMap, 4.5f);

        if (TickCount % AiSubTickInterval == 0)
        {
            InfluenceMap.StepEmaDecay(FixedDt * AiSubTickInterval);
            FlowField.EnsureUpdated(World, World.BaseCenter);
            ZombieSteeringSystem.RefreshDirections(_zombies, World, FlowField, FlankFlowField, InfluenceMap, Shelter, Hazards, Player.Position, IsSurvivalMode, Director.DayNumber, Director.IsBloodMoon);
        }

        if (TickCount % 30 == 0 && World.Width > 160 && !IsGameOver)
            PopulateNearbyBuildings(Player.Position, 54f);

        SpecialZombieSystem.Tick(_zombies, World, Player, Shelter, Hazards, IsGameOver,
            (pos, typeId) => { if (_zombies.Count >= MaxActiveZombies) return false; SpawnZombie(pos, null, typeId); return true; },
            p => OnSonicScream?.Invoke(p),
            (from, to) => OnAcidSpit?.Invoke(from, to),
            msg => OnToastMessage?.Invoke(msg));

        ZombieSteeringSystem.StepZombies(
            FixedDt, _zombies, World, Player, IsGameOver,
            d => OnPlayerDamaged?.Invoke(d),
            bd => { OnBuildingDamaged?.Invoke(bd); OnBuildingChanged?.Invoke(); },
            HandleZombieKilled);
        ZombieSteeringSystem.ResolvePlayerSeparation(_zombies, World, Player, IsGameOver);

        Shelter.TickTurretsAndCleanup(
            FixedDt, World, _zombies,
            HandleShotRecorded,
            h => OnZombieHit?.Invoke(h),
            HandleZombieKilled,
            destroyed =>
            {
                OnBuildingChanged?.Invoke();
                var note = destroyed.Config.ProvidesPower ? "发电机被毁，全基地断电！" : $"{destroyed.Config.Name} 已被摧毁！";
                OnToastMessage?.Invoke(note);
            });

        if (IsSurvivalMode)
        {
            Survivors.Tick(
                FixedDt, World, Player, Shelter, Inventory, _zombies, IsGameOver,
                (s, pos) => SpawnEliteTurnedZombie(s, pos),
                HandleShotRecorded,
                h => OnZombieHit?.Invoke(h),
                HandleZombieKilled,
                msg => OnToastMessage?.Invoke(msg));
        }

        UpdateSpawning();
    }

    public LootContainerState? FindNearestUnlootedContainer(float maxDist = 2.6f) =>
        _lootContainers.Where(l => !l.IsLooted && Vec2.Distance(Player.Position, l.WorldPos) <= maxDist)
            .OrderBy(l => Vec2.DistanceSquared(Player.Position, l.WorldPos)).FirstOrDefault();

    public bool IsNearWorkbench(float maxDist = 3.0f) =>
        Shelter.WorkbenchBuilding is { IsDestroyed: false } wb &&
        Vec2.Distance(Player.Position, World.GridToWorldCenter(wb.GridPos)) <= maxDist;

    public bool TryInteractNearest()
    {
        if (IsSurvivalMode)
        {
            if (Survivors.TryRescueActiveDistress(Player.Position, World, _zombies, out var rescueMsg))
            {
                OnToastMessage?.Invoke(rescueMsg);
                return true;
            }
            if (!string.IsNullOrEmpty(rescueMsg))
            {
                OnToastMessage?.Invoke(rescueMsg);
                return false;
            }
        }

        var loot = FindNearestUnlootedContainer();
        if (loot is not null)
        {
            var raw = _lootCatalog.GetById(loot.TableId).Roll(_rng);
            var mult = Survivors.LootBonusMultiplier;
            var reward = new LootReward(
                (int)MathF.Ceiling(raw.Scrap * mult),
                (int)MathF.Ceiling(raw.Parts * mult),
                (int)MathF.Ceiling(raw.Electronics * mult),
                raw.Ammo, raw.Medkits, raw.Molotovs, raw.Decoys, raw.Antibiotics);
            loot.IsLooted = true;
            Inventory.AddReward(reward);
            var extra = (reward.Medkits > 0 ? " +医疗" : "") + (reward.Molotovs > 0 ? " +燃烧瓶" : "") + (reward.Decoys > 0 ? " +诱饵" : "") + (reward.Antibiotics > 0 ? " +抗生素" : "");
            OnToastMessage?.Invoke($"翻找 {loot.DisplayName}：+{reward.Scrap}废 +{reward.Parts}零 +{reward.Electronics}电 +{reward.Ammo}弹{extra}");
            return true;
        }
        if (Shelter.TryRepairNearest(World, Player.Position, Inventory, out var msg))
        {
            OnBuildingChanged?.Invoke();
            OnToastMessage?.Invoke(msg);
            return true;
        }
        return false;
    }

    public bool SetNpcJob(int survivorId, NpcJob job)
    {
        var ok = Survivors.SetJob(survivorId, job, out var msg);
        OnToastMessage?.Invoke(msg);
        return ok;
    }

    public bool TryCureNpc(int survivorId)
    {
        var ok = Survivors.TryCureWithAntibiotic(survivorId, Inventory, out var msg);
        OnToastMessage?.Invoke(msg);
        return ok;
    }

    public bool TryUseMedkit()
    {
        if (IsGameOver || Inventory.Medkits <= 0 || Player.Hp >= Player.MaxHp - 0.1f) return false;
        Inventory.Medkits--;
        Player.Heal(55f);
        OnToastMessage?.Invoke("使用医疗包，生命恢复 +55");
        return true;
    }

    public bool TryThrowMolotov(Vec2 aimDirection)
    {
        if (IsGameOver || Inventory.Molotovs <= 0) return false;
        Inventory.Molotovs--;
        var dir = aimDirection.LengthSquared > 1e-4f ? aimDirection.Normalized() : Vec2.FromAngle(Player.AimAngle);
        Hazards.SpawnMolotov(World.ResolveCircleMovement(Player.Position, Player.Position + dir * 6.0f, 0.35f, isPlayer: true));
        OnToastMessage?.Invoke("投掷燃烧瓶！");
        return true;
    }

    public bool TryThrowDecoy(Vec2 aimDirection)
    {
        if (IsGameOver || Inventory.Decoys <= 0) return false;
        Inventory.Decoys--;
        var dir = aimDirection.LengthSquared > 1e-4f ? aimDirection.Normalized() : Vec2.FromAngle(Player.AimAngle);
        Hazards.SpawnDecoy(World.ResolveCircleMovement(Player.Position, Player.Position + dir * 7.5f, 0.3f, isPlayer: true));
        OnToastMessage?.Invoke("投掷诱饵鞭炮！吸引尸群聚堆");
        return true;
    }

    public bool TryPlaceBuilding(string id, GridPos pos)
    {
        var built = Shelter.TryBuild(World, Player, Inventory, id, pos, out var msg);
        OnToastMessage?.Invoke(msg);
        if (built is null) return false;
        OnBuildingChanged?.Invoke();
        return true;
    }

    public bool TryDemolishBuilding(GridPos pos)
    {
        var ok = Shelter.TryDemolish(World, Inventory, pos, out var msg);
        OnToastMessage?.Invoke(msg);
        if (ok) OnBuildingChanged?.Invoke();
        return ok;
    }

    public bool TryUpgradeActiveWeapon(WeaponUpgradeStat stat)
    {
        var ok = UpgradeSystem.TryUpgrade(ActiveWeapon, stat, Inventory, out var msg);
        OnToastMessage?.Invoke(msg);
        return ok;
    }

    public bool TryUnlockActiveWeaponPerk(WeaponPerk perk)
    {
        var ok = UpgradeSystem.TryUnlockPerk(ActiveWeapon, perk, Inventory, out var msg);
        OnToastMessage?.Invoke(msg);
        return ok;
    }

    public ZombieState SpawnZombie(Vec2 worldPos, float? hpOverride = null, string typeId = "walker", float hpScale = 1f, float speedScale = 1f)
    {
        var cfg = _zombieCatalog.GetById(typeId);
        var hp = hpOverride ?? (cfg.MaxHp * hpScale);
        var spd = cfg.Speed * speedScale;
        var safePos = World.ResolveCircleMovement(worldPos, worldPos, cfg.Id == "breacher" ? 0.56f : 0.42f, isPlayer: false);
        var z = new ZombieState(_nextZombieId++, safePos, hp, spd, cfg.Id, cfg.Damage, cfg.StructureDamageMultiplier, flankWeight: cfg.FlankWeight);
        _zombies.Add(z);
        return z;
    }

    public ZombieState SpawnEliteTurnedZombie(SurvivorRecord s, Vec2 worldPos)
    {
        var typeId = s.Role == SurvivorRole.Engineer ? "breacher" : "runner";
        var baseHp = s.Role == SurvivorRole.Engineer ? 260f : 155f;
        var spd = s.Role == SurvivorRole.Gunner ? 3.2f : (s.Role == SurvivorRole.Engineer ? 2.25f : 3.55f);
        var dmg = s.Role == SurvivorRole.Gunner ? 20f : 16f;
        var structMult = s.Role == SurvivorRole.Engineer ? 2.4f : 1.15f;
        var safePos = World.ResolveCircleMovement(worldPos, worldPos, typeId == "breacher" ? 0.56f : 0.48f, isPlayer: false);
        var z = new ZombieState(_nextZombieId++, safePos, baseHp, spd, typeId, dmg, structMult, true, s.Name, s.RoleDisplayName);
        _zombies.Add(z);
        return z;
    }

    public void Reset()
    {
        _zombies.Clear();
        _rewardedEliteZombieIds.Clear();
        Hazards.Clear();
        InfluenceMap.Clear();
        _nextZombieId = 1;
        TickCount = 0;
        ElapsedSeconds = 0f;
        KillCount = 0;
        _arenaSpawnTimer = 1.0f;
        Inventory.ResetDefaults();
        Director.Reset();
        var spawn = IsSurvivalMode ? World.GridToWorldCenter(new GridPos(World.BaseCenter.X, World.BaseCenter.Y + 2)) : World.BaseCenterWorld;
        Player.Reset(spawn);
        foreach (var w in _weapons) w.Reset();
        InitializeShelterAndLoot();
        OnBuildingChanged?.Invoke();
    }

    internal void RestoreFromSnapshot(SaveSnapshot snap)
    {
        _zombies.Clear();
        _rewardedEliteZombieIds.Clear();
        Hazards.Clear();
        InfluenceMap.Clear();
        Inventory.Scrap = snap.Scrap;
        Inventory.Parts = snap.Parts;
        Inventory.Electronics = snap.Electronics;
        Inventory.ReserveAmmo = snap.ReserveAmmo;
        Inventory.Medkits = snap.Medkits;
        Inventory.Molotovs = snap.Molotovs;
        Inventory.Decoys = snap.Decoys;
        Inventory.Antibiotics = snap.Antibiotics;
        KillCount = snap.KillCount;
        Director.RestoreState(snap.DayNumber, snap.Phase, snap.DayTimeRemaining, snap.NightZombiesToSpawn);
        Player.Position = new Vec2(snap.PlayerX, snap.PlayerZ);
        Player.PreviousPosition = Player.Position;
        Player.SetHp(snap.PlayerHp);
        Player.ActiveWeaponIndex = System.Math.Clamp(snap.ActiveWeaponIndex, 0, _weapons.Count - 1);
        foreach (var sw in snap.Weapons)
        {
            var w = _weapons.FirstOrDefault(x => string.Equals(x.Config.Id, sw.WeaponId, StringComparison.OrdinalIgnoreCase));
            if (w is null) continue;
            w.Upgrades.DamageLevel = sw.DamageLevel;
            w.Upgrades.FireRateLevel = sw.FireRateLevel;
            w.Upgrades.MagazineLevel = sw.MagazineLevel;
            w.Upgrades.HasArmorPiercing = sw.HasArmorPiercing;
            w.Upgrades.HasIncendiary = sw.HasIncendiary;
            w.Upgrades.HasConcussive = sw.HasConcussive;
            w.SetAmmoForLoad(sw.AmmoInMagazine);
        }
        Shelter.Clear(World);
        foreach (var sb in snap.Buildings) Shelter.PlaceFreeBuilding(World, sb.BuildingId, new GridPos(sb.X, sb.Y), sb.Hp);
        foreach (var sl in snap.LootContainers)
        {
            var found = _lootContainers.FirstOrDefault(c => c.Id == sl.Id);
            if (found is not null) found.IsLooted = sl.IsLooted;
        }
        if (IsSurvivalMode)
        {
            Survivors.RestoreFromSave(
                snap.Survivors.Select(x => (x.Id, x.Status, x.Job, x.X, x.Z, x.Hp, x.Infection, x.TurnedSpawned)).ToList(),
                snap.ActiveDistress is { } ad ? (ad.SurvivorId, ad.X, ad.Z, ad.TimeRemaining, ad.MaxDuration) : null,
                World);
        }
        FlowField.Rebuild(World, World.BaseCenter);
        FlankFlowField.Rebuild(World, World.BaseCenter);
        OnBuildingChanged?.Invoke();
        OnToastMessage?.Invoke($"已读取存档：第 {Director.DayNumber} 天");
    }

    private void InitializeShelterAndLoot()
    {
        Shelter.Clear(World);
        _lootContainers.Clear();
        foreach (var b in _preset.InitialBuildings) Shelter.PlaceFreeBuilding(World, b.BuildingId, new GridPos(b.X, b.Y));
        var lootId = 1;
        foreach (var l in _preset.LootSpawns)
        {
            var gp = new GridPos(l.X, l.Y);
            if (!World.InBounds(gp.X, gp.Y) || World.IsTerrainSolid(gp.X, gp.Y)) continue;
            var t = _lootCatalog.GetById(l.TableId);
            _lootContainers.Add(new LootContainerState(lootId++, t.Id, l.DisplayName ?? t.DisplayName, gp, World.GridToWorldCenter(gp), false, l.AssetId, l.YawDeg));
        }
        _populatedBuildingIds.Clear();
        PopulateNearbyBuildings(World.BaseCenterWorld, World.Width > 160 ? 55f : 9999f);
        if (IsSurvivalMode)
        {
            Survivors.InitializePool(World, _rng);
            Survivors.TrySpawnDayDistress(World, _rng, (pos, typeId) => SpawnZombie(pos, null, typeId), msg => OnToastMessage?.Invoke(msg));
        }
        FlowField.Rebuild(World, World.BaseCenter);
        FlankFlowField.Rebuild(World, World.BaseCenter);
    }

    private void PopulateNearbyBuildings(Vec2 origin, float radiusMeters)
    {
        var radSq = radiusMeters * radiusMeters;
        foreach (var eb in World.EnterableBuildings)
        {
            if (_populatedBuildingIds.Contains(eb.Id)) continue;
            var center = World.GridToWorldCenter(new GridPos(eb.X + eb.W / 2, eb.Y + eb.H / 2));
            if (Vec2.DistanceSquared(origin, center) > radSq) continue;
            if (_zombies.Count >= MaxActiveZombies && World.Width > 160) continue;

            _populatedBuildingIds.Add(eb.Id);
            var spawned = 0;
            for (var attempt = 0; attempt < eb.IndoorAmbushZombies * 10 && spawned < eb.IndoorAmbushZombies; attempt++)
            {
                if (_zombies.Count >= MaxActiveZombies && World.Width > 160) break;
                var gx = eb.X + 1 + _rng.Next(System.Math.Max(1, eb.W - 2));
                var gy = eb.Y + 1 + _rng.Next(System.Math.Max(1, eb.H - 2));
                if (World.GetCell(gx, gy) != CellType.IndoorFloor) continue;
                SpawnZombie(World.GridToWorldCenter(new GridPos(gx, gy)), null, "walker");
                spawned++;
            }
        }
    }

    private void HandleDaySurvived(int survivedDay)
    {
        Inventory.Scrap += 20;
        Inventory.Parts += 6;
        Inventory.Electronics += 3;
        Inventory.ReserveAmmo += 50;
        if (survivedDay % 2 == 0) Inventory.Antibiotics++;
        foreach (var l in _lootContainers) l.IsLooted = false;
        OnToastMessage?.Invoke($"熬过第 {survivedDay} 夜！物资刷新并获补给");
        if (IsSurvivalMode)
        {
            Survivors.ResolveOvernightDecay(survivedDay, _rng, msg => OnToastMessage?.Invoke(msg));
            Survivors.TrySpawnDayDistress(World, _rng, (pos, typeId) => SpawnZombie(pos, null, typeId), msg => OnToastMessage?.Invoke(msg));
        }
    }

    private void HandleShotRecorded(ShotFiredEvent shot)
    {
        foreach (var end in shot.PelletEndPoints)
            InfluenceMap.RecordFireLine(World, shot.MuzzleOrigin, end, shot.WeaponId == "sentry_turret" ? 0.7f : 1.0f);
        OnShotFired?.Invoke(shot);
    }

    private void HandleZombieKilled(ZombieKilledEvent k)
    {
        KillCount++;
        InfluenceMap.RecordKillHotspot(World, k.Position);
        var z = _zombies.FirstOrDefault(x => x.Id == k.ZombieId);
        if (z is { IsEliteTurned: true } && _rewardedEliteZombieIds.Add(k.ZombieId))
        {
            var role = z.EliteRoleTag switch
            {
                "工程师" => SurvivorRole.Engineer,
                "医生" => SurvivorRole.Medic,
                "拾荒者" => SurvivorRole.Scavenger,
                _ => SurvivorRole.Gunner
            };
            var drop = SurvivorPoolSystem.BuildEliteDrop(role, out var ab);
            Inventory.AddReward(drop);
            Inventory.Antibiotics += ab;
            var abText = ab > 0 ? $" +{ab}抗生素" : "";
            OnToastMessage?.Invoke($"★ 击杀尸变精英【{z.EliteName}】：+{drop.Scrap}废 +{drop.Parts}零 +{drop.Electronics}电{abText}");
        }
        OnZombieKilled?.Invoke(k);
    }

    private void HandleWeaponSwitch(int? switchIndex)
    {
        if (!switchIndex.HasValue) return;
        var idx = switchIndex.Value;
        if (idx >= 0 && idx < _weapons.Count && idx != Player.ActiveWeaponIndex) { ActiveWeapon.CancelReload(); Player.ActiveWeaponIndex = idx; }
    }

    private void UpdatePlayerMovementAndAim(PlayerInputFrame input)
    {
        if (IsGameOver) return;
        Player.IsAimingFocused = input.AdsHeld && !Player.IsRolling;
        if (input.AimDirection.LengthSquared > 1e-6f) Player.AimAngle = input.AimDirection.Normalized().ToAngle();
        var moveDir = input.MoveDirection.LengthSquared > 1f ? input.MoveDirection.Normalized() : input.MoveDirection;
        if (input.RollPressed) Player.TryStartRoll(moveDir);

        var speed = Player.IsRolling ? PlayerState.RollSpeed : (Player.IsAimingFocused ? Player.MoveSpeed * 0.72f : Player.MoveSpeed);
        var dir = Player.IsRolling ? Player.RollDirection : moveDir;
        if (dir.LengthSquared > 1e-6f)
            Player.Position = World.ResolveCircleMovement(Player.Position, Player.Position + dir * (speed * FixedDt), Player.Radius, isPlayer: true);
    }

    private void HandleUtilityInputs(PlayerInputFrame input)
    {
        if (input.InteractPressed) TryInteractNearest();
        if (input.HealPressed) TryUseMedkit();
        if (input.ThrowMolotovPressed) TryThrowMolotov(input.AimDirection);
        if (input.ThrowDecoyPressed) TryThrowDecoy(input.AimDirection);
        if (input.TriggerNightPressed && Director.TriggerNightEarly())
            OnToastMessage?.Invoke(Director.IsBloodMoon ? $"第 {Director.DayNumber} 夜 · 血月大潮来袭！" : $"第 {Director.DayNumber} 夜尸潮来袭！");
    }

    private void HandleCombatInput(PlayerInputFrame input)
    {
        if (IsGameOver || Player.IsRolling) return;
        if (input.ReloadPressed) ActiveWeapon.StartReload(Inventory, UseFiniteReserveAmmo);
        if (!(ActiveWeapon.Config.Automatic ? input.FireHeld : (input.FireJustPressed || input.FireHeld))) return;
        var shot = _combat.TryFire(Player, ActiveWeapon, input.AimDirection, World, Shelter, _zombies,
            h => OnZombieHit?.Invoke(h), HandleZombieKilled);
        if (shot.HasValue) HandleShotRecorded(shot.Value);
    }

    private void UpdateSpawning()
    {
        if (!AutoSpawnEnabled || IsGameOver) return;
        if (IsSurvivalMode)
        {
            Director.Tick(FixedDt, _zombies.Count, (count, wave) =>
            {
                for (var i = 0; i < count && _zombies.Count < MaxActiveZombies; i++)
                {
                    var spawnPos = World.GridToWorldCenter(_spawnCells[_rng.Next(_spawnCells.Count)]);
                    if (Survivors.PendingEliteTurnedCount > 0 && (Director.IsBloodMoon || _rng.NextDouble() < 0.25))
                    {
                        var elite = Survivors.PopNextEliteTurned();
                        if (elite is not null) { SpawnEliteTurnedZombie(elite, spawnPos); continue; }
                    }
                    SpawnZombie(spawnPos, null, Director.RollZombieType(_rng), wave.HpScale, wave.SpeedScale);
                }
            });
            return;
        }
        _arenaSpawnTimer -= FixedDt;
        if (_arenaSpawnTimer <= 0f && _zombies.Count < MaxActiveZombies)
        {
            for (var i = 0; i < 3 && _zombies.Count < MaxActiveZombies; i++)
                SpawnZombie(World.GridToWorldCenter(_spawnCells[_rng.Next(_spawnCells.Count)]), 75f);
            _arenaSpawnTimer = 2.6f;
        }
    }
}
