using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.Combat;

public sealed class WeaponState
{
    public WeaponConfig Config { get; }
    public WeaponUpgradeState Upgrades { get; } = new();
    public int AmmoInMagazine { get; private set; }
    public float CooldownRemaining { get; private set; }
    public float ReloadRemaining { get; private set; }
    public bool IsReloading => ReloadRemaining > 0f;

    public float EffectiveDamage => UpgradeSystem.GetEffectiveDamage(Config, Upgrades);
    public float EffectiveFireRate => UpgradeSystem.GetEffectiveFireRate(Config, Upgrades);
    public float EffectiveFireIntervalSeconds => 1f / System.Math.Max(0.1f, EffectiveFireRate);
    public float EffectiveReloadSeconds => UpgradeSystem.GetEffectiveReloadSeconds(Config, Upgrades);
    public int EffectiveMagazineSize => UpgradeSystem.GetEffectiveMagazineSize(Config, Upgrades);
    public int EffectivePierceCount => Config.PierceCount + (Upgrades.HasArmorPiercing ? 2 : 0);
    public float EffectiveKnockback => Config.Knockback * (Upgrades.HasConcussive ? 1.75f : 1.0f);

    public float ReloadProgress =>
        IsReloading
            ? System.Math.Clamp(1f - ReloadRemaining / System.Math.Max(0.01f, EffectiveReloadSeconds), 0f, 1f)
            : 0f;

    public WeaponState(WeaponConfig config)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
        AmmoInMagazine = config.MagazineSize;
    }

    public bool Tick(float dt, InventoryState? inventory = null, bool useFiniteReserve = false)
    {
        if (CooldownRemaining > 0f) CooldownRemaining = MathF.Max(0f, CooldownRemaining - dt);
        if (ReloadRemaining <= 0f) return false;

        ReloadRemaining = MathF.Max(0f, ReloadRemaining - dt);
        if (ReloadRemaining > 0f) return false;

        var needed = System.Math.Max(0, EffectiveMagazineSize - AmmoInMagazine);
        AmmoInMagazine += (useFiniteReserve && inventory is not null) ? inventory.ConsumeAmmo(needed) : needed;
        return true;
    }

    public bool CanFire() => !IsReloading && CooldownRemaining <= 0f && AmmoInMagazine > 0;

    public bool ConsumeShot()
    {
        if (!CanFire()) return false;
        AmmoInMagazine--;
        CooldownRemaining = EffectiveFireIntervalSeconds;
        return true;
    }

    public bool StartReload(InventoryState? inventory = null, bool useFiniteReserve = false)
    {
        if (IsReloading || AmmoInMagazine >= EffectiveMagazineSize) return false;
        if (useFiniteReserve && inventory is not null && inventory.ReserveAmmo <= 0) return false;
        ReloadRemaining = EffectiveReloadSeconds;
        return true;
    }

    public void CancelReload() => ReloadRemaining = 0f;
    public void RefillToEffectiveMagazine() => AmmoInMagazine = EffectiveMagazineSize;

    public void SetAmmoForLoad(int ammo)
    {
        AmmoInMagazine = System.Math.Clamp(ammo, 0, EffectiveMagazineSize);
        ReloadRemaining = 0f;
        CooldownRemaining = 0f;
    }

    public void Reset()
    {
        Upgrades.Reset();
        AmmoInMagazine = Config.MagazineSize;
        CooldownRemaining = 0f;
        ReloadRemaining = 0f;
    }
}
