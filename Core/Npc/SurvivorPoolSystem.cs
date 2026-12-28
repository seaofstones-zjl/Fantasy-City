using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.Npc;

public sealed class SurvivorPoolSystem
{
    public const int InitialPoolSize = 18;
    private const float DistressDurationSeconds = 110f;
    private const float GuardClearRadius = 6.5f;
    private const float RescueInteractRadius = 4.0f;

    private static readonly string[] SurvivorNames =
    [
        "林岚", "陈默", "周锐", "苏晴", "陆川", "沈妍",
        "顾野", "程晓", "唐风", "叶宁", "韩烈", "温言",
        "江北", "白露", "许燃", "季明", "方舟", "夏桐"
    ];

    private static readonly string[] ModelKeys = ["npc_lis", "npc_sam", "npc_shaun"];

    private readonly List<SurvivorRecord> _survivors = [];

    public IReadOnlyList<SurvivorRecord> All => _survivors;
    public DistressEvent? ActiveDistress { get; private set; }
    public int RecruitedCount => _survivors.Count(s => s.Status == SurvivorStatus.Recruited);
    public int WildAliveCount => _survivors.Count(s => s.Status is SurvivorStatus.WildAlive or SurvivorStatus.DistressActive);
    public int TurnedCount => _survivors.Count(s => s.Status == SurvivorStatus.TurnedDead);
    public int PendingEliteTurnedCount => _survivors.Count(s => s.Status == SurvivorStatus.TurnedDead && !s.TurnedSpawned);
    public int ScavengerCount => _survivors.Count(s => s.Status == SurvivorStatus.Recruited && s.Role == SurvivorRole.Scavenger);
    public float LootBonusMultiplier => 1.0f + ScavengerCount * 0.20f;

    public SurvivorRecord? GetById(int id) => _survivors.FirstOrDefault(s => s.Id == id);

    public void InitializePool(WorldGrid world, Random rng)
    {
        _survivors.Clear();
        ActiveDistress = null;

        SurvivorRole[] roles =
        [
            SurvivorRole.Gunner, SurvivorRole.Engineer, SurvivorRole.Medic, SurvivorRole.Scavenger
        ];

        for (var i = 0; i < InitialPoolSize; i++)
        {
            var angle = (MathF.Tau / InitialPoolSize) * i;
            var dist = i % 2 == 0 ? 4.2f : 5.4f;
            var offset = new Vec2(MathF.Cos(angle) * dist, MathF.Sin(angle) * dist);
            var role = roles[i % roles.Length];
            var modelKey = ModelKeys[i % ModelKeys.Length];
            var name = SurvivorNames[i % SurvivorNames.Length];
            var startPos = world.BaseCenterWorld + offset;
            _survivors.Add(new SurvivorRecord(i + 1, name, role, modelKey, offset, startPos));
        }
    }

    public void Clear()
    {
        _survivors.Clear();
        ActiveDistress = null;
    }

    public bool TrySpawnDayDistress(
        WorldGrid world,
        Random rng,
        Func<Vec2, string, ZombieState> spawnGuardZombie,
        Action<string>? onToast)
    {
        if (ActiveDistress is { IsActive: true }) return false;
        var candidates = _survivors.Where(s => s.Status == SurvivorStatus.WildAlive).ToList();
        if (candidates.Count == 0) return false;

        var chosen = candidates[rng.Next(candidates.Count)];
        var spot = FindDistressSpot(world, rng);
        chosen.Status = SurvivorStatus.DistressActive;
        chosen.Position = spot;
        chosen.PreviousPosition = spot;

        var guardCount = 2 + rng.Next(2);
        var guardIds = new List<int>(guardCount);
        for (var i = 0; i < guardCount; i++)
        {
            var a = rng.NextSingle() * MathF.Tau;
            var r = 2.5f + rng.NextSingle() * 2.0f;
            var zPos = world.ResolveCircleMovement(spot, spot + new Vec2(MathF.Cos(a) * r, MathF.Sin(a) * r), 0.42f, isPlayer: false);
            var zType = i == 2 ? "runner" : "walker";
            var z = spawnGuardZombie(zPos, zType);
            guardIds.Add(z.Id);
        }

        ActiveDistress = new DistressEvent(chosen.Id, spot, DistressDurationSeconds, guardIds);
        onToast?.Invoke($"📡 收到无线电求救：{chosen.Name}（{chosen.RoleDisplayName}）正在街区呼救！清理周围丧尸即可营救");
        return true;
    }

    public bool AreDistressGuardsCleared(IReadOnlyList<ZombieState> zombies)
    {
        if (ActiveDistress is null) return false;
        foreach (var z in zombies)
        {
            if (z.IsDead) continue;
            if (ActiveDistress.GuardZombieIds.Contains(z.Id)) return false;
            if (Vec2.DistanceSquared(z.Position, ActiveDistress.WorldPos) <= GuardClearRadius * GuardClearRadius) return false;
        }
        return true;
    }

    public bool TryRescueActiveDistress(Vec2 playerPos, WorldGrid world, IReadOnlyList<ZombieState> zombies, out string message)
    {
        if (ActiveDistress is null) { message = string.Empty; return false; }
        var survivor = GetById(ActiveDistress.SurvivorId);
        if (survivor is null) { ActiveDistress = null; message = string.Empty; return false; }
        if (Vec2.Distance(playerPos, ActiveDistress.WorldPos) > RescueInteractRadius)
        {
            message = string.Empty;
            return false;
        }
        if (!AreDistressGuardsCleared(zombies))
        {
            message = $"请先清理 {survivor.Name} 周围的丧尸！";
            return false;
        }

        CompleteRescue(survivor, world);
        message = $"✓ 已营救 {survivor.Name}（{survivor.RoleDisplayName}），已加入庇护所 [{survivor.JobDisplayName}]！";
        return true;
    }

    public void Tick(
        float dt,
        WorldGrid world,
        PlayerState player,
        ShelterSystem shelter,
        InventoryState inventory,
        List<ZombieState> zombies,
        bool isGameOver,
        Func<SurvivorRecord, Vec2, ZombieState> spawnEliteTurned,
        Action<ShotFiredEvent>? onShot,
        Action<ZombieHitEvent>? onHit,
        Action<ZombieKilledEvent>? onKilled,
        Action<string>? onToast)
    {
        TickActiveDistress(dt, world, player.Position, zombies, isGameOver, onToast);
        if (isGameOver) return;

        var hasMedic = _survivors.Any(s => s.IsAliveInBase && s.Job == NpcJob.Medic);
        var medicIsSpecialist = _survivors.Any(s => s.IsAliveInBase && s.Job == NpcJob.Medic && s.Role == SurvivorRole.Medic);

        foreach (var s in _survivors)
        {
            if (s.Status != SurvivorStatus.Recruited) continue;
            s.SnapshotPrevious();
            s.TickTimers(dt);

            if (s.Infection > 0f)
            {
                if (!hasMedic) s.Infection = MathF.Min(100f, s.Infection + 1.6f * dt);
                else s.Infection = MathF.Max(0f, s.Infection - (medicIsSpecialist ? 7.0f : 4.0f) * dt);

                if (s.Infection >= 40f && !s.InfectionWarned)
                {
                    s.InfectionWarned = true;
                    onToast?.Invoke($"⚠ 警告：{s.Name} 感染度已达 {MathF.Ceiling(s.Infection)}%，请在 [N] 面板使用抗生素！");
                }
            }

            if (s.BiteCooldown <= 0f)
            {
                foreach (var z in zombies)
                {
                    if (z.IsDead || Vec2.DistanceSquared(z.Position, s.Position) > 1.35f * 1.35f) continue;
                    if (!z.TryConsumeAttack()) continue;
                    s.ApplyDamageAndInfection(z.AttackDamage * 0.85f, 22f);
                    break;
                }
            }

            if (s.Infection >= 100f || s.Hp <= 0f)
            {
                s.Status = SurvivorStatus.TurnedDead;
                s.TurnedSpawned = true;
                s.Hp = 0f;
                spawnEliteTurned(s, s.Position);
                onToast?.Invoke($"🚨 危机！{s.Name} 感染失控，已在庇护所内部尸变！");
                continue;
            }

            switch (s.Job)
            {
                case NpcJob.Guard: TickGuard(s, dt, world, shelter, zombies, onShot, onHit, onKilled); break;
                case NpcJob.Repair: TickRepair(s, dt, world, shelter); break;
                case NpcJob.Medic: TickMedic(s, dt, world, player, inventory, onToast); break;
            }
        }
    }

    public int ResolveOvernightDecay(int survivedDay, Random rng, Action<string>? onToast)
    {
        ActiveDistress = null;
        var deathProb = System.Math.Clamp(0.08f + survivedDay * 0.045f, 0.08f, 0.72f);
        var turnedNames = new List<string>();

        foreach (var s in _survivors)
        {
            if (s.Status is not (SurvivorStatus.WildAlive or SurvivorStatus.DistressActive)) continue;
            if (rng.NextDouble() < deathProb)
            {
                s.Status = SurvivorStatus.TurnedDead;
                s.TurnedSpawned = false;
                s.Hp = 0f;
                turnedNames.Add(s.Name);
            }
            else if (s.Status == SurvivorStatus.DistressActive)
            {
                s.Status = SurvivorStatus.WildAlive;
            }
        }

        if (turnedNames.Count > 0)
        {
            var preview = string.Join("、", turnedNames.Take(3));
            var suffix = turnedNames.Count > 3 ? $" 等 {turnedNames.Count} 人" : "";
            onToast?.Invoke($"☠ 昨夜野外失联：{preview}{suffix} 已转化为尸变精英！");
        }
        return turnedNames.Count;
    }

    public SurvivorRecord? PopNextEliteTurned()
    {
        var next = _survivors.FirstOrDefault(s => s.Status == SurvivorStatus.TurnedDead && !s.TurnedSpawned);
        if (next is not null) next.TurnedSpawned = true;
        return next;
    }

    public bool SetJob(int survivorId, NpcJob job, out string message)
    {
        var s = GetById(survivorId);
        if (s is null || s.Status != SurvivorStatus.Recruited) { message = "无法切换该幸存者岗位"; return false; }
        s.Job = job;
        message = $"{s.Name} 已调至【{s.JobDisplayName}】岗位";
        return true;
    }

    public bool TryCureWithAntibiotic(int survivorId, InventoryState inventory, out string message)
    {
        var s = GetById(survivorId);
        if (s is null || s.Status != SurvivorStatus.Recruited) { message = "目标不在庇护所内"; return false; }
        if (s.Infection <= 0.1f) { message = $"{s.Name} 目前未受感染"; return false; }
        if (inventory.Antibiotics <= 0) { message = "抗生素不足"; return false; }
        inventory.Antibiotics--;
        s.CureInfection();
        s.Heal(35f);
        message = $"已为 {s.Name} 注射抗生素，感染清除！";
        return true;
    }

    public static LootReward BuildEliteDrop(SurvivorRole role, out int bonusAntibiotics)
    {
        bonusAntibiotics = role == SurvivorRole.Medic ? 1 : 0;
        return role switch
        {
            SurvivorRole.Gunner => new LootReward(20, 8, 2, 45, 0, 1, 0),
            SurvivorRole.Engineer => new LootReward(35, 14, 5, 15, 0, 0, 0),
            SurvivorRole.Medic => new LootReward(15, 5, 3, 15, 1, 0, 0),
            _ => new LootReward(28, 10, 4, 25, 0, 0, 1)
        };
    }

    public void RestoreFromSave(
        List<(int Id, SurvivorStatus Status, NpcJob Job, float X, float Z, float Hp, float Infection, bool TurnedSpawned)> savedSurvivors,
        (int SurvivorId, float X, float Z, float TimeRemaining, float MaxDuration)? savedDistress,
        WorldGrid world)
    {
        if (savedSurvivors.Count > 0)
        {
            foreach (var item in savedSurvivors)
            {
                var s = GetById(item.Id);
                if (s is null) continue;
                s.Status = item.Status;
                s.Job = item.Job;
                s.Position = new Vec2(item.X, item.Z);
                s.PreviousPosition = s.Position;
                s.Hp = System.Math.Clamp(item.Hp, 0f, s.MaxHp);
                s.Infection = System.Math.Clamp(item.Infection, 0f, 100f);
                s.InfectionWarned = s.Infection >= 40f;
                s.TurnedSpawned = item.TurnedSpawned;
            }
        }

        if (savedDistress.HasValue && savedDistress.Value.TimeRemaining > 0f)
        {
            var d = savedDistress.Value;
            ActiveDistress = new DistressEvent(d.SurvivorId, new Vec2(d.X, d.Z), d.MaxDuration, [])
            {
                TimeRemaining = d.TimeRemaining
            };
        }
        else
        {
            ActiveDistress = null;
        }
        _ = world;
    }

    private void TickActiveDistress(float dt, WorldGrid world, Vec2 playerPos, List<ZombieState> zombies, bool isGameOver, Action<string>? onToast)
    {
        if (ActiveDistress is null || isGameOver) return;
        ActiveDistress.TimeRemaining = MathF.Max(0f, ActiveDistress.TimeRemaining - dt);
        var survivor = GetById(ActiveDistress.SurvivorId);
        if (survivor is null) { ActiveDistress = null; return; }

        if (Vec2.Distance(playerPos, ActiveDistress.WorldPos) <= RescueInteractRadius && AreDistressGuardsCleared(zombies))
        {
            CompleteRescue(survivor, world);
            onToast?.Invoke($"✓ 成功营救 {survivor.Name}（{survivor.RoleDisplayName}）！已前往庇护所");
            return;
        }

        if (ActiveDistress.TimeRemaining <= 0f)
        {
            survivor.Status = SurvivorStatus.TurnedDead;
            survivor.TurnedSpawned = false;
            survivor.Hp = 0f;
            ActiveDistress = null;
            onToast?.Invoke($"☠ 求救信号中断！{survivor.Name} 遇难并进入尸变精英池");
        }
    }

    private void CompleteRescue(SurvivorRecord survivor, WorldGrid world)
    {
        survivor.Status = SurvivorStatus.Recruited;
        survivor.Job = SurvivorRecord.DefaultJobForRole(survivor.Role);
        survivor.Hp = survivor.MaxHp;
        survivor.CureInfection();
        survivor.Position = world.ResolveCircleMovement(world.BaseCenterWorld, world.BaseCenterWorld + survivor.HomeOffset, 0.42f, isPlayer: true);
        survivor.PreviousPosition = survivor.Position;
        ActiveDistress = null;
    }

    private static void TickGuard(
        SurvivorRecord s, float dt, WorldGrid world, ShelterSystem shelter, List<ZombieState> zombies,
        Action<ShotFiredEvent>? onShot, Action<ZombieHitEvent>? onHit, Action<ZombieKilledEvent>? onKilled)
    {
        MoveToward(s, world.BaseCenterWorld + s.HomeOffset, 3.0f, dt, world);
        if (s.ActionCooldown > 0f) return;

        var range = s.Role == SurvivorRole.Gunner ? 17.0f : 14.0f;
        ZombieState? best = null;
        var bestDist = range;
        foreach (var z in zombies)
        {
            if (z.IsDead) continue;
            var dist = Vec2.Distance(s.Position, z.Position);
            if (dist > bestDist) continue;
            if (world.RaycastBlocked(s.Position, (z.Position - s.Position).Normalized(), dist, out _)) continue;
            bestDist = dist;
            best = z;
        }
        if (best is null) return;

        var aim = (best.Position - s.Position).Normalized();
        s.FacingAngle = aim.ToAngle();
        s.ActionCooldown = s.Role == SurvivorRole.Gunner ? 0.40f : 0.62f;
        var baseDmg = s.Role == SurvivorRole.Gunner ? 24f : 16f;
        var lightBonus = shelter.GetLightCritBonus(world, best.Position);
        var dmg = baseDmg * (lightBonus > 0f ? 1.25f : 1.0f);
        best.ApplyHit(dmg, aim * 0.85f);
        onShot?.Invoke(new ShotFiredEvent("npc_guard", s.Position + aim * 0.45f, 1.15f, [best.Position]));
        onHit?.Invoke(new ZombieHitEvent(best.Id, "npc_guard", best.Position, aim * 0.85f, dmg, best.Hp, lightBonus > 0f));
        if (best.IsDead) onKilled?.Invoke(new ZombieKilledEvent(best.Id, "npc_guard", best.Position));
    }

    private static void TickRepair(SurvivorRecord s, float dt, WorldGrid world, ShelterSystem shelter)
    {
        BuildingState? target = null;
        var lowestRatio = 0.999f;
        foreach (var b in shelter.Buildings)
        {
            if (b.IsDestroyed) continue;
            var ratio = b.Hp / MathF.Max(1f, b.MaxHp);
            if (ratio < lowestRatio) { lowestRatio = ratio; target = b; }
        }
        if (target is null) { MoveToward(s, world.BaseCenterWorld + s.HomeOffset, 2.8f, dt, world); return; }

        var targetPos = world.GridToWorldCenter(target.GridPos);
        MoveToward(s, targetPos, 3.2f, dt, world, stopDist: 2.0f);
        if (Vec2.Distance(s.Position, targetPos) <= 2.4f)
            target.Repair((s.Role == SurvivorRole.Engineer ? 28f : 14f) * dt);
    }

    private void TickMedic(SurvivorRecord s, float dt, WorldGrid world, PlayerState player, InventoryState inventory, Action<string>? onToast)
    {
        MoveToward(s, world.BaseCenterWorld + s.HomeOffset * 0.6f, 2.8f, dt, world);
        var isSpec = s.Role == SurvivorRole.Medic;
        if (!player.IsDead && player.Hp < player.MaxHp)
            player.Heal((isSpec ? 10f : 6f) * dt);

        foreach (var mate in _survivors)
        {
            if (!mate.IsAliveInBase) continue;
            if (mate.Hp < mate.MaxHp) mate.Heal((isSpec ? 14f : 8f) * dt);
            if (mate.Infection >= 80f && inventory.Antibiotics > 0)
            {
                inventory.Antibiotics--;
                mate.CureInfection();
                onToast?.Invoke($"✚ 医务人员 {s.Name} 紧急为 {mate.Name} 注射抗生素！");
            }
        }
    }

    private static void MoveToward(SurvivorRecord s, Vec2 target, float speed, float dt, WorldGrid world, float stopDist = 0.35f)
    {
        var diff = target - s.Position;
        var dist = diff.Length;
        if (dist <= stopDist) return;
        var dir = diff / dist;
        s.FacingAngle = dir.ToAngle();
        s.Position = world.ResolveCircleMovement(s.Position, s.Position + dir * MathF.Min(dist - stopDist, speed * dt), 0.40f, isPlayer: true);
    }

    private static Vec2 FindDistressSpot(WorldGrid world, Random rng)
    {
        var baseC = world.BaseCenterWorld;
        var isLargeCity = world.Width > 120;
        var minDist = isLargeCity ? 18f : 14f;
        var maxDist = isLargeCity ? 40f : 24f;
        var span = isLargeCity ? 30 : 20;
        for (var attempt = 0; attempt < 60; attempt++)
        {
            var gx = System.Math.Clamp(world.BaseCenter.X + rng.Next(-span, span + 1), 4, world.Width - 5);
            var gy = System.Math.Clamp(world.BaseCenter.Y + rng.Next(-span, span + 1), 4, world.Height - 5);
            if (world.IsTerrainSolid(gx, gy) || world.GetBuildingAt(gx, gy) is not null) continue;
            var pos = world.GridToWorldCenter(new GridPos(gx, gy));
            var dist = Vec2.Distance(pos, baseC);
            if (dist >= minDist && dist <= maxDist) return pos;
        }
        return baseC + new Vec2(16f, 0f);
    }
}
