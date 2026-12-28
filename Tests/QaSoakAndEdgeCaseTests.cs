using RainyNightDefense.Core;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Math;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class QaSoakAndEdgeCaseTests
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

    private static GameSimulation CreateSurvivalSim(int seed = 101) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "shelter_district_64", new Random(seed));

    [Fact]
    public void TenDayFullSurvivalSoakTest()
    {
        var sim = CreateSurvivalSim();
        var bloodMoonDays = new List<int>();
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);

        for (var expectedDay = 1; expectedDay <= 10; expectedDay++)
        {
            Assert.Equal(expectedDay, sim.Director.DayNumber);
            Assert.Equal(DayPhase.DayPrep, sim.Director.Phase);

            // Loot one container on Day 1 and verify dawn respawns it each day
            var loot = sim.LootContainers[0];
            Assert.False(loot.IsLooted, $"Loot container should be respawned at dawn of Day {expectedDay}.");
            sim.Player.Position = loot.WorldPos;
            Assert.True(sim.TryInteractNearest());
            Assert.True(loot.IsLooted);

            // Advance into night horde
            sim.Step(idle with { TriggerNightPressed = true });
            Assert.Equal(DayPhase.NightHorde, sim.Director.Phase);
            if (sim.Director.IsBloodMoon) bloodMoonDays.Add(expectedDay);

            // Run ticks until wave finishes; clear spawned zombies while verifying bounds & finite values
            var completedNight = false;
            for (var tick = 0; tick < 18000; tick++)
            {
                sim.Player.SetHp(sim.Player.MaxHp);
                foreach (var z in sim.Zombies)
                {
                    Assert.True(z.Position.IsFinite(), $"Non-finite zombie position on Day {expectedDay} tick {tick}");
                    Assert.True(float.IsFinite(z.Hp), $"Non-finite zombie HP on Day {expectedDay} tick {tick}");
                    var gp = sim.World.WorldToGrid(z.Position);
                    Assert.True(sim.World.InBounds(gp.X, gp.Y), $"Zombie escaped map bounds on Day {expectedDay} at {z.Position}");
                    z.ApplyHit(10000f, Vec2.Zero);
                }

                sim.Step(idle);
                Assert.True(sim.Player.Position.IsFinite(), $"Non-finite player position on Day {expectedDay}");
                if (sim.Director.Phase == DayPhase.DayPrep)
                {
                    completedNight = true;
                    break;
                }
            }

            Assert.True(completedNight, $"Night wave on Day {expectedDay} failed to complete (possible spawn/deadlock).");
        }

        Assert.Equal(11, sim.Director.DayNumber);
        Assert.Equal(DayPhase.DayPrep, sim.Director.Phase);
        Assert.Equal(new[] { 3, 6, 9 }, bloodMoonDays);
        Assert.False(sim.LootContainers[0].IsLooted);
    }

    [Fact]
    public void WeaponSwitchReloadAndReserveExhaustionTest()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        sim.UseFiniteReserveAmmo = true;
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);

        // Verify slot switching 0 -> 1 -> 2
        Assert.Equal("m4a1", sim.ActiveWeapon.Config.Id);
        sim.Step(idle with { SwitchWeaponIndex = 1 });
        Assert.Equal("shotgun_870", sim.ActiveWeapon.Config.Id);
        sim.Step(idle with { SwitchWeaponIndex = 2 });
        Assert.Equal("silenced_pistol", sim.ActiveWeapon.Config.Id);
        sim.Step(idle with { SwitchWeaponIndex = 0 });
        Assert.Equal("m4a1", sim.ActiveWeapon.Config.Id);

        // Spend 5 rounds from m4a1, start reload, then switch weapon mid-reload -> reload cancels
        sim.ActiveWeapon.SetAmmoForLoad(sim.ActiveWeapon.EffectiveMagazineSize - 5);
        sim.Inventory.ReserveAmmo = 10;
        sim.Step(idle with { ReloadPressed = true });
        Assert.True(sim.ActiveWeapon.IsReloading);

        sim.Step(idle with { SwitchWeaponIndex = 1 });
        Assert.False(sim.Weapons[0].IsReloading, "Switching weapons must cancel active reload.");
        Assert.Equal(10, sim.Inventory.ReserveAmmo);

        // Switch back and complete reload -> consumes 5 rounds from reserve
        sim.Step(idle with { SwitchWeaponIndex = 0 });
        var magBefore = sim.ActiveWeapon.AmmoInMagazine;
        sim.Step(idle with { ReloadPressed = true });
        Assert.True(sim.ActiveWeapon.IsReloading);
        for (var i = 0; i < 300 && sim.ActiveWeapon.IsReloading; i++) sim.Step(idle);
        Assert.Equal(magBefore + 5, sim.ActiveWeapon.AmmoInMagazine);
        Assert.Equal(5, sim.Inventory.ReserveAmmo);

        // Exhaust reserve completely and verify reload is blocked
        sim.ActiveWeapon.SetAmmoForLoad(0);
        sim.Inventory.ReserveAmmo = 0;
        sim.Step(idle with { ReloadPressed = true });
        Assert.False(sim.ActiveWeapon.IsReloading, "Reload must be blocked when reserve ammo is 0.");
        Assert.Equal(0, sim.ActiveWeapon.AmmoInMagazine);
    }

    [Fact]
    public void DemolishRefundRepairAndGameOverResetTest()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        sim.Inventory.Scrap = 100;
        sim.Inventory.Parts = 50;
        sim.Inventory.Electronics = 30;

        var buildPos = new GridPos(sim.World.BaseCenter.X + 4, sim.World.BaseCenter.Y + 2);
        var cfg = sim.Shelter.Catalog.GetById("sentry_turret");
        var scrap0 = sim.Inventory.Scrap;
        var parts0 = sim.Inventory.Parts;
        var elec0 = sim.Inventory.Electronics;

        Assert.True(sim.TryPlaceBuilding("sentry_turret", buildPos));
        Assert.Equal(scrap0 - cfg.Cost.Scrap, sim.Inventory.Scrap);
        Assert.Equal(parts0 - cfg.Cost.Parts, sim.Inventory.Parts);
        Assert.Equal(elec0 - cfg.Cost.Electronics, sim.Inventory.Electronics);

        // Damage building then repair using 3 scrap
        var placed = sim.World.GetBuildingAt(buildPos.X, buildPos.Y)!;
        placed.ApplyDamage(60f);
        var damagedHp = placed.Hp;
        Assert.True(damagedHp < placed.MaxHp);
        sim.Player.Position = sim.World.GridToWorldCenter(buildPos) + new Vec2(1.0f, 0f);
        var scrapBeforeRepair = sim.Inventory.Scrap;
        Assert.True(sim.TryInteractNearest());
        Assert.True(placed.Hp > damagedHp);
        Assert.Equal(scrapBeforeRepair - 3, sim.Inventory.Scrap);

        // Demolish and verify exact 50% refund across all 3 materials
        var sPreDem = sim.Inventory.Scrap;
        var pPreDem = sim.Inventory.Parts;
        var ePreDem = sim.Inventory.Electronics;
        Assert.True(sim.TryDemolishBuilding(buildPos));
        Assert.Null(sim.World.GetBuildingAt(buildPos.X, buildPos.Y));
        Assert.Equal(sPreDem + cfg.Cost.Scrap / 2, sim.Inventory.Scrap);
        Assert.Equal(pPreDem + cfg.Cost.Parts / 2, sim.Inventory.Parts);
        Assert.Equal(ePreDem + cfg.Cost.Electronics / 2, sim.Inventory.Electronics);

        // Kill player -> Game Over, then Reset restores Day 1, full HP, and starting shelter buildings
        var initialBuildingCount = sim.Shelter.Buildings.Count;
        sim.Player.ApplyDamage(9999f);
        Assert.True(sim.Player.IsDead);
        Assert.True(sim.IsGameOver);

        sim.Reset();
        Assert.False(sim.IsGameOver);
        Assert.False(sim.Player.IsDead);
        Assert.Equal(sim.Player.MaxHp, sim.Player.Hp);
        Assert.Equal(1, sim.Director.DayNumber);
        Assert.Equal(DayPhase.DayPrep, sim.Director.Phase);
        Assert.Equal(initialBuildingCount, sim.Shelter.Buildings.Count);
        Assert.True(sim.Shelter.IsBasePowered);

        // Destroy generator -> cleanup removes it, but IsCoreDestroyed & IsGameOver stay latched until Reset()
        sim.Shelter.GeneratorBuilding!.ApplyDamage(9999f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        sim.Step(idle);
        sim.Step(idle);
        Assert.True(sim.IsCoreDestroyed);
        Assert.True(sim.IsGameOver);

        sim.Reset();
        Assert.False(sim.IsCoreDestroyed);
        Assert.False(sim.IsGameOver);
        Assert.True(sim.Shelter.IsBasePowered);
    }
}
