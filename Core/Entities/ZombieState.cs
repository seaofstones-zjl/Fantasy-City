using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.Entities;

public sealed class ZombieState
{
    public int Id { get; }
    public string TypeId { get; }
    public Vec2 Position { get; set; }
    public Vec2 PreviousPosition { get; set; }
    public float FacingAngle { get; set; }
    public float PreviousFacingAngle { get; set; }
    public Vec2 KnockbackVelocity { get; set; }
    public Vec2 CachedMoveDirection { get; set; }
    public float Radius { get; }
    public float MoveSpeed { get; set; }
    public float MaxHp { get; }
    public float Hp { get; private set; }
    public float AttackDamage { get; }
    public float StructureDamageMultiplier { get; }
    public float FlankWeight { get; }
    public bool IsEliteTurned { get; }
    public string? EliteName { get; }
    public string? EliteRoleTag { get; }
    public float SpecialCooldown { get; set; }
    public Vec2 CommittedDirection { get; set; }
    public float PathCommitRemaining { get; set; }
    public float AttackRange { get; } = 1.15f;
    public float AttackCooldown { get; private set; }
    public float AttackInterval { get; } = 0.9f;
    public float HitFlashTimer { get; private set; }
    public float SlowMultiplier { get; set; } = 1.0f;
    public float BurnTimeRemaining { get; private set; }
    public float BurnDps { get; private set; }
    public bool IsBurning => BurnTimeRemaining > 0f;
    public bool IsDead => Hp <= 0f;

    public ZombieState(
        int id,
        Vec2 spawnPos,
        float maxHp = 70f,
        float moveSpeed = 2.6f,
        string typeId = "walker",
        float attackDamage = 12f,
        float structureDamageMultiplier = 1.0f,
        bool isEliteTurned = false,
        string? eliteName = null,
        string? eliteRoleTag = null,
        float flankWeight = 0f)
    {
        Id = id;
        TypeId = typeId;
        Position = spawnPos;
        PreviousPosition = spawnPos;
        MaxHp = maxHp;
        Hp = maxHp;
        MoveSpeed = moveSpeed;
        AttackDamage = attackDamage;
        StructureDamageMultiplier = structureDamageMultiplier;
        FlankWeight = flankWeight;
        IsEliteTurned = isEliteTurned;
        EliteName = eliteName;
        EliteRoleTag = eliteRoleTag;
        Radius = typeId == "breacher" ? 0.56f : (isEliteTurned ? 0.48f : 0.42f);
    }

    public void SnapshotPrevious()
    {
        PreviousPosition = Position;
        PreviousFacingAngle = FacingAngle;
    }

    public void TickTimers(float dt)
    {
        if (HitFlashTimer > 0f) HitFlashTimer = MathF.Max(0f, HitFlashTimer - dt);
        if (AttackCooldown > 0f) AttackCooldown = MathF.Max(0f, AttackCooldown - dt);
        if (BurnTimeRemaining > 0f) BurnTimeRemaining = MathF.Max(0f, BurnTimeRemaining - dt);
        if (SpecialCooldown > 0f) SpecialCooldown = MathF.Max(0f, SpecialCooldown - dt);
        if (PathCommitRemaining > 0f) PathCommitRemaining = MathF.Max(0f, PathCommitRemaining - dt);
        SlowMultiplier = 1.0f;
    }

    public bool TryConsumeAttack()
    {
        if (IsDead || AttackCooldown > 0f) return false;
        AttackCooldown = AttackInterval;
        return true;
    }

    public void ApplyHit(float damage, Vec2 knockbackImpulse)
    {
        if (IsDead) return;
        Hp = MathF.Max(0f, Hp - MathF.Max(0f, damage));
        KnockbackVelocity += knockbackImpulse;
        HitFlashTimer = 0.08f;
    }

    public void ApplyDotDamage(float damage)
    {
        if (IsDead || damage <= 0f) return;
        Hp = MathF.Max(0f, Hp - damage);
    }

    public void ApplyBurn(float duration, float dps)
    {
        BurnTimeRemaining = MathF.Max(BurnTimeRemaining, duration);
        BurnDps = MathF.Max(BurnDps, dps);
    }
}
