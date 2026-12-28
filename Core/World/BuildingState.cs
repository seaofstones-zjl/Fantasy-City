using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.World;

public sealed class BuildingState
{
    public int Id { get; }
    public BuildingConfig Config { get; }
    public GridPos GridPos { get; }
    public float MaxHp { get; }
    public float Hp { get; private set; }
    public float FacingAngle { get; set; }
    public float FireCooldown { get; set; }
    public float HitFlashTimer { get; private set; }
    public bool IsDestroyed => Hp <= 0f;

    public BuildingState(int id, BuildingConfig config, GridPos gridPos, float? initialHp = null)
    {
        Id = id;
        Config = config ?? throw new ArgumentNullException(nameof(config));
        GridPos = gridPos;
        MaxHp = config.MaxHp;
        Hp = initialHp.HasValue ? System.Math.Clamp(initialHp.Value, 0f, MaxHp) : MaxHp;
    }

    public void TickTimers(float dt)
    {
        if (FireCooldown > 0f)
        {
            FireCooldown = MathF.Max(0f, FireCooldown - dt);
        }

        if (HitFlashTimer > 0f)
        {
            HitFlashTimer = MathF.Max(0f, HitFlashTimer - dt);
        }
    }

    public void ApplyDamage(float amount, bool triggerFlash = true)
    {
        if (IsDestroyed || amount <= 0f)
        {
            return;
        }

        Hp = MathF.Max(0f, Hp - amount);
        if (triggerFlash) HitFlashTimer = 0.08f;
    }

    public void Repair(float amount)
    {
        if (IsDestroyed || amount <= 0f)
        {
            return;
        }

        Hp = MathF.Min(MaxHp, Hp + amount);
    }
}
