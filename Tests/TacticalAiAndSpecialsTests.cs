using RainyNightDefense.Core;
using RainyNightDefense.Core.AI;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Math;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class TacticalAiAndSpecialsTests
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

    private static GameSimulation CreateSurvivalSim(int seed = 31) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "shelter_district_64", new Random(seed));

    [Fact]
    public void InfluenceMapEmaSmoothsAndDecaysFirepowerHeat()
    {
        var sim = CreateSurvivalSim();
        var origin = sim.World.BaseCenterWorld;
        var target = origin + new Vec2(12f, 0f);

        sim.InfluenceMap.RecordFireLine(sim.World, origin, target, 2.0f);
        sim.InfluenceMap.StepEmaDecay(GameSimulation.FixedDt);
        var midPointHeat = sim.InfluenceMap.SampleHeat(sim.World, origin + new Vec2(6f, 0f));

        Assert.True(sim.InfluenceMap.HasSignificantHeat);
        Assert.True(midPointHeat > 0.3f, "Fire line should accumulate heat along the firing corridor.");

        // Decay for ~25 simulated seconds with no further fire -> heat fades out
        for (var i = 0; i < 1500; i++) sim.InfluenceMap.StepEmaDecay(GameSimulation.FixedDt);
        Assert.True(sim.InfluenceMap.SampleHeat(sim.World, origin + new Vec2(6f, 0f)) < midPointHeat * 0.05f);
    }

    [Fact]
    public void FlankerRoutesAroundHotFiringLaneWithoutOscillating()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        // Heat up the direct east corridor repeatedly
        var baseC = sim.World.BaseCenterWorld;
        for (var i = 0; i < 10; i++)
        {
            sim.InfluenceMap.RecordFireLine(sim.World, baseC, baseC + new Vec2(18f, 0f), 3.0f);
            sim.InfluenceMap.StepEmaDecay(GameSimulation.FixedDt);
        }
        sim.FlankFlowField.RebuildWithHeat(sim.World, sim.World.BaseCenter, sim.InfluenceMap, 6.0f);

        var hotCost = sim.FlankFlowField.GetIntegrationCost(sim.World.BaseCenter.X + 6, sim.World.BaseCenter.Y);
        var flankCost = sim.FlankFlowField.GetIntegrationCost(sim.World.BaseCenter.X + 6, sim.World.BaseCenter.Y + 4);
        Assert.True(flankCost < hotCost, "Flank FlowField should make hot firing corridor more expensive than cool flank.");

        // Spawn flanker on east side and verify path commitment stays stable without oscillating
        var flanker = sim.SpawnZombie(baseC + new Vec2(12f, 0f), hpOverride: 100f, typeId: "flanker");
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);
        for (var i = 0; i < 12; i++) sim.Step(idle);
        var dir1 = flanker.CommittedDirection;
        Assert.True(dir1.LengthSquared > 0.5f);
        Assert.True(flanker.PathCommitRemaining > 0f);

        var reversals = 0;
        var prev = dir1;
        for (var i = 0; i < 60; i++)
        {
            sim.Step(idle);
            if (Vec2.Dot(flanker.CommittedDirection, prev) < -0.5f) reversals++;
            prev = flanker.CommittedDirection;
        }
        Assert.Equal(0, reversals);
    }

    [Fact]
    public void ScreamerSummonsRunnerReinforcementsWithCooldown()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        var screamEvents = 0;
        sim.OnSonicScream += _ => screamEvents++;
        var screamer = sim.SpawnZombie(sim.Player.Position + new Vec2(9f, 0f), hpOverride: 200f, typeId: "screamer", speedScale: 0f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);
        for (var i = 0; i < 15; i++) sim.Step(idle);

        Assert.Equal(1, screamEvents);
        Assert.True(screamer.SpecialCooldown > 5f);
        Assert.True(sim.Zombies.Count(z => z.TypeId == "runner" && !z.IsDead) >= 2, "Screamer should summon 2 runner reinforcements.");

        // Stepping another second should NOT trigger another scream while on cooldown
        for (var i = 0; i < 60; i++) sim.Step(idle);
        Assert.Equal(1, screamEvents);
    }

    [Fact]
    public void SpitterCreatesAcidPoolDamagingPlayerAndBuildings()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        var spitter = sim.SpawnZombie(sim.Player.Position + new Vec2(8f, 0f), hpOverride: 150f, typeId: "spitter", speedScale: 0f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);
        var hpBefore = sim.Player.Hp;

        for (var i = 0; i < 60; i++) sim.Step(idle);
        Assert.NotEmpty(sim.Hazards.AcidZones);
        Assert.True(sim.Player.Hp < hpBefore, "Acid pool should corrode player standing inside it.");
        Assert.True(spitter.SpecialCooldown > 0f);

        // Verify building corrosion inside acid pool
        var b = sim.Shelter.Buildings.First(x => x.Config.Id == "wood_barricade");
        var bHpBefore = b.Hp;
        sim.Hazards.SpawnAcidPool(sim.World.GridToWorldCenter(b.GridPos));
        for (var i = 0; i < 40; i++) sim.Step(idle);
        Assert.True(b.Hp < bHpBefore, "Acid pool should corrode shelter buildings.");
    }

    [Fact]
    public void FourStageEvolutionAndBloodMoonWavesMatchSchedule()
    {
        var sim = CreateSurvivalSim();
        sim.Director.RestoreState(1, DayPhase.DayPrep, 10f, 0);
        Assert.Equal(1, sim.Director.ThreatStage);

        sim.Director.RestoreState(3, DayPhase.NightHorde, 0f, 10);
        Assert.Equal(2, sim.Director.ThreatStage);
        Assert.True(sim.Director.IsBloodMoon);

        sim.Director.RestoreState(6, DayPhase.NightHorde, 0f, 10);
        Assert.Equal(3, sim.Director.ThreatStage);
        Assert.True(sim.Director.IsBloodMoon);
        Assert.True(sim.Director.CurrentWave.Composition.ContainsKey("screamer"));
        Assert.True(sim.Director.CurrentWave.Composition.ContainsKey("spitter"));

        sim.Director.RestoreState(9, DayPhase.NightHorde, 0f, 10);
        Assert.True(sim.Director.IsBloodMoon);
        Assert.True(sim.Director.CurrentWave.Composition.ContainsKey("flanker"));

        sim.Director.RestoreState(12, DayPhase.NightHorde, 0f, 10);
        Assert.Equal(4, sim.Director.ThreatStage);
        Assert.True(sim.Director.IsBloodMoon);
    }
}
