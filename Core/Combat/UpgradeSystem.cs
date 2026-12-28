using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.Combat;

public enum WeaponUpgradeStat
{
    Damage = 0,
    FireRate = 1,
    Magazine = 2
}

public enum WeaponPerk
{
    ArmorPiercing = 0,
    Incendiary = 1,
    Concussive = 2
}

public sealed class WeaponUpgradeState
{
    public const int MaxLevel = 4;

    public int DamageLevel { get; set; }
    public int FireRateLevel { get; set; }
    public int MagazineLevel { get; set; }
    public bool HasArmorPiercing { get; set; }
    public bool HasIncendiary { get; set; }
    public bool HasConcussive { get; set; }

    public int GetLevel(WeaponUpgradeStat stat) => stat switch
    {
        WeaponUpgradeStat.Damage => DamageLevel,
        WeaponUpgradeStat.FireRate => FireRateLevel,
        WeaponUpgradeStat.Magazine => MagazineLevel,
        _ => 0
    };

    public bool HasPerk(WeaponPerk perk) => perk switch
    {
        WeaponPerk.ArmorPiercing => HasArmorPiercing,
        WeaponPerk.Incendiary => HasIncendiary,
        WeaponPerk.Concussive => HasConcussive,
        _ => false
    };

    public void UnlockPerk(WeaponPerk perk)
    {
        switch (perk)
        {
            case WeaponPerk.ArmorPiercing: HasArmorPiercing = true; break;
            case WeaponPerk.Incendiary: HasIncendiary = true; break;
            case WeaponPerk.Concussive: HasConcussive = true; break;
        }
    }

    public void IncrementLevel(WeaponUpgradeStat stat)
    {
        switch (stat)
        {
            case WeaponUpgradeStat.Damage: DamageLevel = System.Math.Min(MaxLevel, DamageLevel + 1); break;
            case WeaponUpgradeStat.FireRate: FireRateLevel = System.Math.Min(MaxLevel, FireRateLevel + 1); break;
            case WeaponUpgradeStat.Magazine: MagazineLevel = System.Math.Min(MaxLevel, MagazineLevel + 1); break;
        }
    }

    public int TotalLevel => DamageLevel + FireRateLevel + MagazineLevel;

    public string FormatPerkBadges()
    {
        var badges = new List<string>();
        if (HasArmorPiercing) badges.Add("穿甲");
        if (HasIncendiary) badges.Add("燃烧");
        if (HasConcussive) badges.Add("震荡");
        return badges.Count == 0 ? string.Empty : " [" + string.Join("][", badges) + "]";
    }

    public void Reset()
    {
        DamageLevel = 0;
        FireRateLevel = 0;
        MagazineLevel = 0;
        HasArmorPiercing = false;
        HasIncendiary = false;
        HasConcussive = false;
    }
}

public static class UpgradeSystem
{
    public static ResourceCost GetUpgradeCost(WeaponUpgradeStat stat, int currentLevel)
    {
        var tier = currentLevel + 1;
        return stat switch
        {
            WeaponUpgradeStat.Damage => new ResourceCost { Scrap = 12 * tier, Parts = 3 * tier, Electronics = 0 },
            WeaponUpgradeStat.FireRate => new ResourceCost { Scrap = 10 * tier, Parts = 2 * tier, Electronics = 1 * tier },
            WeaponUpgradeStat.Magazine => new ResourceCost { Scrap = 10 * tier, Parts = 3 * tier, Electronics = 0 },
            _ => new ResourceCost { Scrap = 10 * tier, Parts = 2 * tier, Electronics = 0 }
        };
    }

    public static ResourceCost GetPerkCost(WeaponPerk perk) => perk switch
    {
        WeaponPerk.ArmorPiercing => new ResourceCost { Scrap = 18, Parts = 6, Electronics = 2 },
        WeaponPerk.Incendiary => new ResourceCost { Scrap = 16, Parts = 4, Electronics = 4 },
        WeaponPerk.Concussive => new ResourceCost { Scrap = 16, Parts = 5, Electronics = 2 },
        _ => new ResourceCost { Scrap = 18, Parts = 5, Electronics = 3 }
    };

    public static bool TryUpgrade(WeaponState weapon, WeaponUpgradeStat stat, InventoryState inventory, out string message)
    {
        var cur = weapon.Upgrades.GetLevel(stat);
        if (cur >= WeaponUpgradeState.MaxLevel)
        {
            message = "该属性已升至最高级 (Lv.4)";
            return false;
        }

        var cost = GetUpgradeCost(stat, cur);
        if (!inventory.TrySpend(cost))
        {
            message = $"材料不足：废金属{cost.Scrap}/零件{cost.Parts}/电子{cost.Electronics}";
            return false;
        }

        weapon.Upgrades.IncrementLevel(stat);
        if (stat == WeaponUpgradeStat.Magazine) weapon.RefillToEffectiveMagazine();
        var label = stat switch
        {
            WeaponUpgradeStat.Damage => "伤害强化",
            WeaponUpgradeStat.FireRate => "射速/换弹",
            WeaponUpgradeStat.Magazine => "弹匣扩容",
            _ => "强化"
        };
        message = $"{weapon.Config.Name} [{label}] 升至 Lv.{cur + 1}";
        return true;
    }

    public static bool TryUnlockPerk(WeaponState weapon, WeaponPerk perk, InventoryState inventory, out string message)
    {
        if (weapon.Upgrades.HasPerk(perk))
        {
            message = "该词条已装配";
            return false;
        }

        var cost = GetPerkCost(perk);
        if (!inventory.TrySpend(cost))
        {
            message = $"材料不足：废金属{cost.Scrap}/零件{cost.Parts}/电子{cost.Electronics}";
            return false;
        }

        weapon.Upgrades.UnlockPerk(perk);
        var label = perk switch
        {
            WeaponPerk.ArmorPiercing => "穿甲弹",
            WeaponPerk.Incendiary => "燃烧弹头",
            WeaponPerk.Concussive => "震荡弹",
            _ => "词条"
        };
        message = $"{weapon.Config.Name} 已装配词条 [{label}]！";
        return true;
    }

    public static float GetEffectiveDamage(WeaponConfig baseCfg, WeaponUpgradeState up) =>
        baseCfg.Damage * (1f + 0.20f * up.DamageLevel);

    public static float GetEffectiveFireRate(WeaponConfig baseCfg, WeaponUpgradeState up) =>
        baseCfg.FireRate * (1f + 0.15f * up.FireRateLevel);

    public static float GetEffectiveReloadSeconds(WeaponConfig baseCfg, WeaponUpgradeState up) =>
        MathF.Max(0.45f, baseCfg.ReloadTime * (1f - 0.10f * up.FireRateLevel));

    public static int GetEffectiveMagazineSize(WeaponConfig baseCfg, WeaponUpgradeState up) =>
        (int)MathF.Ceiling(baseCfg.MagazineSize * (1f + 0.25f * up.MagazineLevel));
}
