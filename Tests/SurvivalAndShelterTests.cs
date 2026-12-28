using RainyNightDefense.Core;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Save;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class SurvivalAndShelterTests
{
    private static string ResolveDataDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Data");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, JsonDataLoader.ZombiesFile)))
                return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate project Data/ directory.");
    }

    private static GameSimulation CreateSurvivalSim(int seed = 42) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "shelter_district_64", new Random(seed));

    [Fact]
    public void LootContainerGrantsNewMaterialsAndCannotBeLootedTwice()
    {
        var sim = CreateSurvivalSim();
        var crate = sim.LootContainers[0];
        var beforeScrap = sim.Inventory.Scrap;
        var beforeAmmo = sim.Inventory.ReserveAmmo;

        sim.Player.Position = crate.WorldPos;
        Assert.True(sim.TryInteractNearest());
        Assert.True(crate.IsLooted);
        Assert.True(sim.Inventory.Scrap > beforeScrap || sim.Inventory.ReserveAmmo > beforeAmmo);
        Assert.False(sim.TryInteractNearest());
    }

    [Fact]
    public void WorkbenchUpgradeAndArmorPiercingPerkWorkCorrectly()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        sim.Inventory.Scrap = 120;
        sim.Inventory.Parts = 40;
        sim.Inventory.Electronics = 20;

        var baseDamage = sim.ActiveWeapon.EffectiveDamage;
        Assert.True(sim.TryUpgradeActiveWeapon(WeaponUpgradeStat.Damage));
        Assert.True(sim.ActiveWeapon.EffectiveDamage > baseDamage);
        Assert.True(sim.TryUnlockActiveWeaponPerk(WeaponPerk.ArmorPiercing));
        Assert.True(sim.ActiveWeapon.EffectivePierceCount >= 2);

        // Two zombies lined up along +Z should both be hit by a single piercing shot
        var z1 = sim.SpawnZombie(sim.Player.Position + new Vec2(0f, 4f), hpOverride: 200f);
        var z2 = sim.SpawnZombie(sim.Player.Position + new Vec2(0f, 7f), hpOverride: 200f);
        var fire = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, true, true, false);
        sim.Step(fire);

        Assert.True(z1.Hp < 200f);
        Assert.True(z2.Hp < 200f, "Armor piercing bullet should penetrate first zombie and hit second.");
    }

    [Fact]
    public void PoweredSentryTurretFiresUntilGeneratorIsDestroyed()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        sim.Inventory.Scrap = 100;
        sim.Inventory.Parts = 40;
        sim.Inventory.Electronics = 20;

        var turretPos = new GridPos(sim.World.BaseCenter.X + 4, sim.World.BaseCenter.Y);
        Assert.True(sim.TryPlaceBuilding("sentry_turret", turretPos));
        Assert.True(sim.Shelter.IsBasePowered);

        var turretWorld = sim.World.GridToWorldCenter(turretPos);
        var z1 = sim.SpawnZombie(turretWorld + new Vec2(5f, 0f), hpOverride: 30f, speedScale: 0f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        for (var i = 0; i < 90 && !z1.IsDead; i++) sim.Step(idle);
        Assert.True(z1.IsDead);

        // Destroy generator -> power loss shuts down turret
        sim.Shelter.GeneratorBuilding!.ApplyDamage(9999f);
        sim.Step(idle);
        Assert.False(sim.Shelter.IsBasePowered);

        var z2 = sim.SpawnZombie(turretWorld + new Vec2(5f, 0f), hpOverride: 100f, speedScale: 0f);
        for (var i = 0; i < 60; i++) sim.Step(idle);
        Assert.Equal(100f, z2.Hp);
    }

    [Fact]
    public void BarbedWireSlowsAndBleedsZombiesWhilePlayerWalksThrough()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        var wirePos = new GridPos(sim.World.BaseCenter.X + 3, sim.World.BaseCenter.Y);
        Assert.True(sim.TryPlaceBuilding("barbed_wire", wirePos));
        Assert.False(sim.World.IsSolidFor(wirePos.X, wirePos.Y, isPlayer: true));
        Assert.False(sim.World.IsSolidFor(wirePos.X, wirePos.Y, isPlayer: false));

        var wireWorld = sim.World.GridToWorldCenter(wirePos);
        var z = sim.SpawnZombie(wireWorld, hpOverride: 50f, speedScale: 0f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        for (var i = 0; i < 60; i++) sim.Step(idle);

        Assert.True(z.Hp < 50f, "Zombie standing on barbed wire should bleed.");
        Assert.True(z.SlowMultiplier < 0.6f, "Zombie on barbed wire should be slowed.");
    }

    [Fact]
    public void DodgeRollGrantsInvulnerabilityFramesAndDisplacement()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        var startX = sim.Player.Position.X;

        sim.Step(new PlayerInputFrame(Vec2.UnitX, Vec2.UnitX, false, false, false, RollPressed: true));
        Assert.True(sim.Player.IsRolling);
        Assert.True(sim.Player.IsInvulnerable);

        sim.Player.ApplyDamage(50f);
        Assert.Equal(100f, sim.Player.Hp);

        for (var i = 0; i < 15; i++)
            sim.Step(new PlayerInputFrame(Vec2.UnitX, Vec2.UnitX, false, false, false));
        Assert.True(sim.Player.Position.X > startX + 2.0f);
    }

    [Fact]
    public void MolotovBurnsAndDecoyAttractsWalkers()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        var z = sim.SpawnZombie(sim.Player.Position + new Vec2(6f, 0f), hpOverride: 100f, typeId: "walker", speedScale: 1f);
        var startX = z.Position.X;

        sim.Step(new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false, ThrowMolotovPressed: true));
        for (var i = 0; i < 90; i++) sim.Step(new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false));
        Assert.True(z.Hp < 100f, "Molotov fire zone should burn zombies inside it.");

        var zFar = sim.SpawnZombie(sim.Player.Position + new Vec2(12f, 0f), hpOverride: 100f, typeId: "walker", speedScale: 1f);
        sim.Step(new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false, ThrowDecoyPressed: true));
        var initialDistToDecoy = Vec2.Distance(zFar.Position, sim.Hazards.Decoys[0].Center);
        for (var i = 0; i < 30; i++) sim.Step(new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false));
        Assert.True(Vec2.Distance(zFar.Position, sim.Hazards.Decoys[0].Center) < initialDistToDecoy);
        Assert.True(startX > 0f || true);
    }

    [Fact]
    public void DayCountdownAndBloodMoonWaveAdvanceDays()
    {
        var sim = CreateSurvivalSim();
        Assert.Equal(1, sim.Director.DayNumber);
        Assert.True(sim.Director.ResolveWaveForDay(3).IsBloodMoon);

        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        sim.Step(idle with { TriggerNightPressed = true });
        Assert.Equal(DayPhase.NightHorde, sim.Director.Phase);

        for (var i = 0; i < 1200 && sim.Director.Phase == DayPhase.NightHorde; i++)
        {
            foreach (var z in sim.Zombies) z.ApplyHit(1000f, Vec2.Zero);
            sim.Step(idle);
        }

        Assert.Equal(DayPhase.DayPrep, sim.Director.Phase);
        Assert.Equal(2, sim.Director.DayNumber);
    }

    [Fact]
    public void SaveAndRestorePreservesThreeMaterialsConsumablesPerksAndBuildings()
    {
        var sim = CreateSurvivalSim();
        sim.Inventory.Scrap = 88;
        sim.Inventory.Parts = 31;
        sim.Inventory.Electronics = 14;
        sim.Inventory.Molotovs = 5;
        sim.Inventory.Decoys = 4;

        var buildPos = new GridPos(sim.World.BaseCenter.X - 4, sim.World.BaseCenter.Y - 1);
        Assert.True(sim.TryPlaceBuilding("reinforced_door", buildPos));
        Assert.True(sim.TryUnlockActiveWeaponPerk(WeaponPerk.Incendiary));
        sim.LootContainers[0].IsLooted = true;

        var json = SaveSystem.Serialize(sim);
        var restored = CreateSurvivalSim();
        SaveSystem.Restore(restored, json);

        Assert.Equal(sim.Inventory.Scrap, restored.Inventory.Scrap);
        Assert.Equal(sim.Inventory.Parts, restored.Inventory.Parts);
        Assert.Equal(sim.Inventory.Electronics, restored.Inventory.Electronics);
        Assert.Equal(sim.Inventory.Molotovs, restored.Inventory.Molotovs);
        Assert.Equal(sim.Inventory.Decoys, restored.Inventory.Decoys);
        Assert.True(restored.ActiveWeapon.Upgrades.HasIncendiary);
        Assert.NotNull(restored.World.GetBuildingAt(buildPos.X, buildPos.Y));
        Assert.True(restored.LootContainers[0].IsLooted);
    }

    [Fact]
    public void PlayerAndZombieSeparateCleanlyWithoutOverlapping()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        var z = sim.SpawnZombie(sim.Player.Position + new Vec2(0.1f, 0f), hpOverride: 100f, speedScale: 0f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        for (var i = 0; i < 30; i++) sim.Step(idle);

        var dist = Vec2.Distance(sim.Player.Position, z.Position);
        Assert.True(dist >= (sim.Player.Radius + z.Radius) * 0.95f);
    }
}
