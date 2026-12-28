using RainyNightDefense.Core;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class CombatAndWorldTests
{
    private static string ResolveDataDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Data");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, JsonDataLoader.WeaponsFile)))
                return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate project Data/ directory.");
    }

    private static GameSimulation CreateSimulation(int seed = 42) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "task1_arena", new Random(seed))
        {
            AutoSpawnEnabled = false
        };

    [Fact]
    public void LoadsWeaponsWorldPresetsZombiesAndAssetsViaDataSource()
    {
        var source = new FileSystemDataSource(ResolveDataDirectory());

        var weapons = JsonDataLoader.LoadWeapons(source);
        Assert.Equal(3, weapons.Count);
        Assert.Contains(weapons, w => w.Id == "m4a1" && w.MagazineSize == 30 && w.Pellets == 1);
        Assert.Contains(weapons, w => w.Id == "shotgun_870" && w.MagazineSize == 6 && w.Pellets == 6);
        Assert.Contains(weapons, w => w.Id == "silenced_pistol" && w.NoiseRadius < 10f);

        var presets = JsonDataLoader.LoadWorldPresets(source);
        var arena = presets.GetPresetOrDefault("task1_arena");
        Assert.Equal(40, arena.Width);
        Assert.Equal(40, arena.Height);

        var zombies = JsonDataLoader.LoadZombies(source);
        Assert.Equal(3.0f, zombies.GetById("breacher").StructureDamageMultiplier);

        var assets = JsonDataLoader.LoadAssets(source);
        Assert.NotNull(assets.FindById("player"));
        Assert.NotNull(assets.FindById("barbed_wire"));
        Assert.NotNull(assets.FindById("sentry_turret"));
    }

    [Fact]
    public void Fixed60HzSimulationAdvances600TicksStablyTo10Seconds()
    {
        var sim = CreateSimulation();
        sim.SpawnZombie(sim.Player.Position + new Vec2(10f, 0f));
        var input = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);
        for (var i = 0; i < 600; i++) sim.Step(input);

        Assert.Equal(600, sim.TickCount);
        Assert.InRange(sim.ElapsedSeconds, 9.99f, 10.01f);
        Assert.True(sim.Player.Position.IsFinite());
        Assert.All(sim.Zombies, z => Assert.True(z.Position.IsFinite()));
    }

    [Fact]
    public void FiringConsumesAmmoBlocksWhenEmptyAndReloadRestoresMagazine()
    {
        var sim = CreateSimulation();
        var shotCount = 0;
        sim.OnShotFired += _ => shotCount++;

        var maxAmmo = sim.ActiveWeapon.Config.MagazineSize;
        var fireInput = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, true, true, false);
        for (var i = 0; i < 400 && shotCount < maxAmmo; i++) sim.Step(fireInput);

        Assert.Equal(maxAmmo, shotCount);
        Assert.Equal(0, sim.ActiveWeapon.AmmoInMagazine);
        Assert.False(sim.ActiveWeapon.CanFire());

        var beforeExtra = shotCount;
        for (var i = 0; i < 30; i++) sim.Step(fireInput);
        Assert.Equal(beforeExtra, shotCount);

        sim.Step(new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, true));
        Assert.True(sim.ActiveWeapon.IsReloading);

        var idleInput = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        var reloadTicks = (int)MathF.Ceiling(sim.ActiveWeapon.Config.ReloadTime / GameSimulation.FixedDt) + 5;
        for (var i = 0; i < reloadTicks; i++) sim.Step(idleInput);

        Assert.False(sim.ActiveWeapon.IsReloading);
        Assert.Equal(maxAmmo, sim.ActiveWeapon.AmmoInMagazine);
    }

    [Fact]
    public void MuzzleHeightRaycastHitsZombieDealsDamageKnockbackAndTriggersKillEvent()
    {
        var sim = CreateSimulation(seed: 7);
        var zombie = sim.SpawnZombie(sim.Player.Position + new Vec2(0f, 6f), hpOverride: 50f);
        var startZ = zombie.Position.Z;

        ShotFiredEvent? lastShot = null;
        var hits = 0;
        ZombieKilledEvent? killedEvent = null;
        sim.OnShotFired += s => lastShot = s;
        sim.OnZombieHit += _ => hits++;
        sim.OnZombieKilled += k => killedEvent = k;

        var aimInput = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, true, true, false);
        for (var i = 0; i < 60 && killedEvent is null; i++) sim.Step(aimInput);

        Assert.NotNull(lastShot);
        Assert.Equal(1.2f, lastShot.Value.MuzzleHeight);
        Assert.True(hits >= 2);
        Assert.True(zombie.IsDead);
        Assert.True(zombie.Position.Z > startZ);
        Assert.NotNull(killedEvent);
        Assert.Equal(1, sim.KillCount);
    }

    [Fact]
    public void ShotgunFiresMultiplePelletsWithHigherCloseRangeDamageThanFarRange()
    {
        var closeSim = CreateSimulation(seed: 123);
        var farSim = CreateSimulation(seed: 123);
        var closeZombie = closeSim.SpawnZombie(closeSim.Player.Position + new Vec2(0f, 3.0f), hpOverride: 500f);
        var farZombie = farSim.SpawnZombie(farSim.Player.Position + new Vec2(0f, 16.0f), hpOverride: 500f);

        ShotFiredEvent? closeShot = null;
        float closeDamage = 0f, farDamage = 0f;
        closeSim.OnShotFired += s => closeShot = s;
        closeSim.OnZombieHit += h => closeDamage += h.Damage;
        farSim.OnZombieHit += h => farDamage += h.Damage;

        var switchAndFire = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, true, true, false, SwitchWeaponIndex: 1);
        closeSim.Step(switchAndFire);
        farSim.Step(switchAndFire);

        Assert.NotNull(closeShot);
        Assert.Equal(6, closeShot.Value.PelletEndPoints.Count);
        Assert.True(closeDamage > farDamage);
        Assert.True(closeZombie.Hp < farZombie.Hp);
    }

    [Fact]
    public void PlayerAndZombieMovementNeverPenetrateWorldBoundariesOrCoverCells()
    {
        var sim = CreateSimulation();
        var world = sim.World;
        int coverX = 0, coverY = 0;
        var found = false;
        for (var y = 2; y < world.Height - 3 && !found; y++)
        {
            for (var x = 2; x < world.Width - 2 && !found; x++)
            {
                if (world.GetCell(x, y) == CellType.Cover && !world.IsSolid(x, y - 1) && !world.IsSolid(x, y + 1))
                {
                    coverX = x; coverY = y; found = true;
                }
            }
        }
        Assert.True(found);

        sim.Player.Position = world.GridToWorldCenter(new GridPos(coverX, coverY + 1));
        var pushNorth = new PlayerInputFrame(new Vec2(0f, -1f), new Vec2(0f, -1f), false, false, false);
        for (var i = 0; i < 120; i++)
        {
            sim.Step(pushNorth);
            var g = world.WorldToGrid(sim.Player.Position);
            Assert.False(world.IsSolid(g.X, g.Y));
        }

        var zombie = sim.SpawnZombie(world.GridToWorldCenter(new GridPos(coverX, coverY - 1)));
        sim.Player.Position = world.GridToWorldCenter(new GridPos(coverX, coverY + 1));
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        for (var i = 0; i < 120; i++)
        {
            sim.Step(idle);
            var zg = world.WorldToGrid(zombie.Position);
            Assert.True(world.InBounds(zg.X, zg.Y) && !world.IsSolid(zg.X, zg.Y));
        }
    }
}
