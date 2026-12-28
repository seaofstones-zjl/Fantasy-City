using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.Npc;

public enum SurvivorRole
{
    Gunner = 0,
    Engineer = 1,
    Medic = 2,
    Scavenger = 3
}

public enum SurvivorStatus
{
    WildAlive = 0,
    DistressActive = 1,
    Recruited = 2,
    TurnedDead = 3
}

public enum NpcJob
{
    Guard = 0,
    Repair = 1,
    Medic = 2
}

public sealed class SurvivorRecord
{
    public int Id { get; }
    public string Name { get; }
    public SurvivorRole Role { get; }
    public string ModelKey { get; }
    public SurvivorStatus Status { get; set; } = SurvivorStatus.WildAlive;
    public NpcJob Job { get; set; }
    public Vec2 Position { get; set; }
    public Vec2 PreviousPosition { get; set; }
    public float FacingAngle { get; set; }
    public float PreviousFacingAngle { get; set; }
    public Vec2 HomeOffset { get; }
    public float MaxHp { get; }
    public float Hp { get; set; }
    public float Infection { get; set; }
    public float ActionCooldown { get; set; }
    public float BiteCooldown { get; set; }
    public float HitFlashTimer { get; set; }
    public bool InfectionWarned { get; set; }
    public bool TurnedSpawned { get; set; }

    public bool IsAliveInBase => Status == SurvivorStatus.Recruited && Hp > 0f;
    public string RoleDisplayName => GetRoleDisplayName(Role);
    public string JobDisplayName => GetJobDisplayName(Job);

    public SurvivorRecord(int id, string name, SurvivorRole role, string modelKey, Vec2 homeOffset, Vec2 startPos)
    {
        Id = id;
        Name = name;
        Role = role;
        ModelKey = modelKey;
        HomeOffset = homeOffset;
        Position = startPos;
        PreviousPosition = startPos;
        Job = DefaultJobForRole(role);
        MaxHp = role == SurvivorRole.Gunner ? 110f : 100f;
        Hp = MaxHp;
    }

    public void SnapshotPrevious()
    {
        PreviousPosition = Position;
        PreviousFacingAngle = FacingAngle;
    }

    public void TickTimers(float dt)
    {
        if (ActionCooldown > 0f) ActionCooldown = MathF.Max(0f, ActionCooldown - dt);
        if (BiteCooldown > 0f) BiteCooldown = MathF.Max(0f, BiteCooldown - dt);
        if (HitFlashTimer > 0f) HitFlashTimer = MathF.Max(0f, HitFlashTimer - dt);
    }

    public void ApplyDamageAndInfection(float damage, float infectionGain)
    {
        if (Status != SurvivorStatus.Recruited) return;
        Hp = MathF.Max(0f, Hp - MathF.Max(0f, damage));
        Infection = System.Math.Clamp(Infection + MathF.Max(0f, infectionGain), 0f, 100f);
        HitFlashTimer = 0.14f;
        BiteCooldown = 1.05f;
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || Hp <= 0f) return;
        Hp = MathF.Min(MaxHp, Hp + amount);
    }

    public void CureInfection()
    {
        Infection = 0f;
        InfectionWarned = false;
    }

    public static NpcJob DefaultJobForRole(SurvivorRole role) => role switch
    {
        SurvivorRole.Engineer => NpcJob.Repair,
        SurvivorRole.Medic => NpcJob.Medic,
        _ => NpcJob.Guard
    };

    public static string GetRoleDisplayName(SurvivorRole role) => role switch
    {
        SurvivorRole.Gunner => "枪手",
        SurvivorRole.Engineer => "工程师",
        SurvivorRole.Medic => "医生",
        SurvivorRole.Scavenger => "拾荒者",
        _ => "幸存者"
    };

    public static string GetJobDisplayName(NpcJob job) => job switch
    {
        NpcJob.Guard => "警戒",
        NpcJob.Repair => "维修",
        NpcJob.Medic => "医疗",
        _ => "待命"
    };
}

public sealed class DistressEvent
{
    public int SurvivorId { get; }
    public Vec2 WorldPos { get; }
    public float MaxDuration { get; }
    public float TimeRemaining { get; set; }
    public List<int> GuardZombieIds { get; }

    public bool IsActive => TimeRemaining > 0f;

    public DistressEvent(int survivorId, Vec2 worldPos, float duration, List<int> guardZombieIds)
    {
        SurvivorId = survivorId;
        WorldPos = worldPos;
        MaxDuration = MathF.Max(1f, duration);
        TimeRemaining = MaxDuration;
        GuardZombieIds = guardZombieIds;
    }
}
