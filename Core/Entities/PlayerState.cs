using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.Entities;

public sealed class PlayerState
{
    public const float RollDurationSeconds = 0.35f;
    public const float RollCooldownSeconds = 1.6f;
    public const float RollSpeed = 13.5f;

    public Vec2 Position { get; set; }
    public Vec2 PreviousPosition { get; set; }
    public float AimAngle { get; set; }
    public float PreviousAimAngle { get; set; }
    public float Radius { get; } = 0.45f;
    public float MoveSpeed { get; } = 7.0f;
    public float MaxHp { get; } = 100f;
    public float Hp { get; private set; } = 100f;
    public bool IsDead => Hp <= 0f;
    public float HitFlashTimer { get; private set; }
    public float MuzzleHeight { get; } = 1.2f;
    public int ActiveWeaponIndex { get; set; }
    public bool IsAimingFocused { get; set; }

    public float RollTimeRemaining { get; private set; }
    public float RollCooldownRemaining { get; private set; }
    public Vec2 RollDirection { get; private set; }
    public bool IsRolling => RollTimeRemaining > 0f;
    public bool IsInvulnerable => IsRolling;
    public float RollReadyProgress =>
        RollCooldownRemaining <= 0f ? 1f : System.Math.Clamp(1f - RollCooldownRemaining / RollCooldownSeconds, 0f, 1f);

    public PlayerState(Vec2 spawnPos)
    {
        Position = spawnPos;
        PreviousPosition = spawnPos;
    }

    public void SnapshotPrevious()
    {
        PreviousPosition = Position;
        PreviousAimAngle = AimAngle;
    }

    public void TickTimers(float dt)
    {
        if (HitFlashTimer > 0f) HitFlashTimer = MathF.Max(0f, HitFlashTimer - dt);
        if (RollTimeRemaining > 0f) RollTimeRemaining = MathF.Max(0f, RollTimeRemaining - dt);
        if (RollCooldownRemaining > 0f) RollCooldownRemaining = MathF.Max(0f, RollCooldownRemaining - dt);
    }

    public bool TryStartRoll(Vec2 direction)
    {
        if (IsDead || IsRolling || RollCooldownRemaining > 0f) return false;
        var dir = direction.LengthSquared > 1e-4f ? direction.Normalized() : Vec2.FromAngle(AimAngle);
        RollDirection = dir;
        RollTimeRemaining = RollDurationSeconds;
        RollCooldownRemaining = RollCooldownSeconds;
        return true;
    }

    public void ApplyDamage(float amount, bool triggerFlash = true)
    {
        if (IsDead || IsInvulnerable || amount <= 0f) return;
        Hp = MathF.Max(0f, Hp - amount);
        if (triggerFlash) HitFlashTimer = 0.14f;
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        Hp = MathF.Min(MaxHp, Hp + amount);
    }

    public void SetHp(float hp) => Hp = System.Math.Clamp(hp, 0f, MaxHp);

    public void Reset(Vec2 spawnPos)
    {
        Position = spawnPos;
        PreviousPosition = spawnPos;
        AimAngle = 0f;
        PreviousAimAngle = 0f;
        Hp = MaxHp;
        HitFlashTimer = 0f;
        ActiveWeaponIndex = 0;
        IsAimingFocused = false;
        RollTimeRemaining = 0f;
        RollCooldownRemaining = 0f;
        RollDirection = Vec2.Zero;
    }
}
