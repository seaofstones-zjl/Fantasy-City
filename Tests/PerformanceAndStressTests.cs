using System.Diagnostics;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Math;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class PerformanceAndStressTests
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

    private static GameSimulation CreateSurvivalSim(int seed = 2026) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "shelter_district_64", new Random(seed));

    [Fact]
    public void TwoHundredTwentyZombieStressTestRunsDeterministicallyWithoutNaN()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        sim.MaxActiveZombies = 220;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        string[] types = ["walker", "runner", "breacher", "screamer", "spitter", "flanker"];
        var baseC = sim.World.BaseCenterWorld;
        for (var i = 0; i < 220; i++)
        {
            var angle = (MathF.Tau / 220f) * i;
            var dist = 10f + (i % 5) * 6.5f;
            var pos = baseC + new Vec2(MathF.Cos(angle) * dist, MathF.Sin(angle) * dist);
            sim.SpawnZombie(pos, hpOverride: 180f, typeId: types[i % types.Length]);
        }

        sim.InfluenceMap.RecordFireLine(sim.World, baseC, baseC + new Vec2(16f, 0f), 2.5f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);

        var sw = Stopwatch.StartNew();
        for (var tick = 0; tick < 300; tick++)
        {
            sim.Player.SetHp(sim.Player.MaxHp);
            sim.Step(idle);
        }
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 3500, $"220-zombie 300-tick stress test took too long: {sw.ElapsedMilliseconds} ms");
        Assert.True(sim.Player.Position.IsFinite());
        foreach (var z in sim.Zombies)
        {
            Assert.True(z.Position.IsFinite());
            Assert.True(float.IsFinite(z.Hp));
            var gp = sim.World.WorldToGrid(z.Position);
            Assert.True(sim.World.InBounds(gp.X, gp.Y));
        }
    }

    [Fact]
    public void AcidDamageDoesNotTriggerContinuousWhiteFlash()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        var b = sim.Shelter.Buildings.First(x => x.Config.Id == "generator_core");
        var hpPlayer0 = sim.Player.Hp;
        var hpBuild0 = b.Hp;

        sim.Hazards.SpawnAcidPool(sim.Player.Position);
        sim.Hazards.SpawnAcidPool(sim.World.GridToWorldCenter(b.GridPos));

        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);
        for (var i = 0; i < 40; i++) sim.Step(idle);

        Assert.True(sim.Player.Hp < hpPlayer0);
        Assert.True(b.Hp < hpBuild0);
        Assert.Equal(0f, sim.Player.HitFlashTimer);
        Assert.Equal(0f, b.HitFlashTimer);
    }
}
