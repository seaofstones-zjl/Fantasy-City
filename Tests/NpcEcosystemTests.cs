using RainyNightDefense.Core;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Npc;
using RainyNightDefense.Core.Save;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class NpcEcosystemTests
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

    private static GameSimulation CreateSurvivalSim(int seed = 77) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "shelter_district_64", new Random(seed));

    [Fact]
    public void InitializesEighteenSurvivorsAndDayOneDistressEvent()
    {
        var sim = CreateSurvivalSim();
        Assert.Equal(18, sim.Survivors.All.Count);
        Assert.Equal(0, sim.Survivors.RecruitedCount);
        Assert.Equal(18, sim.Survivors.WildAliveCount);
        Assert.Equal(0, sim.Survivors.TurnedCount);
        Assert.NotNull(sim.Survivors.ActiveDistress);
        Assert.True(sim.Survivors.ActiveDistress!.IsActive);
        Assert.True(sim.Survivors.ActiveDistress.GuardZombieIds.Count >= 2);
    }

    [Fact]
    public void ClearingDistressGuardsAndApproachingRecruitsSurvivor()
    {
        var sim = CreateSurvivalSim();
        var sos = sim.Survivors.ActiveDistress!;
        var victim = sim.Survivors.GetById(sos.SurvivorId)!;

        // Move near distress BEFORE clearing guards -> should fail rescue
        sim.Player.Position = sos.WorldPos + new Vec2(1.0f, 0f);
        Assert.False(sim.TryInteractNearest());
        Assert.Equal(SurvivorStatus.DistressActive, victim.Status);

        // Clear all zombies around distress -> rescue succeeds
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);
        Assert.True(sim.Survivors.AreDistressGuardsCleared(sim.Zombies));
        Assert.True(sim.TryInteractNearest());
        Assert.Equal(SurvivorStatus.Recruited, victim.Status);
        Assert.Equal(1, sim.Survivors.RecruitedCount);
        Assert.Equal(17, sim.Survivors.WildAliveCount);
        Assert.Null(sim.Survivors.ActiveDistress);
    }

    [Fact]
    public void DistressTimeoutMovesSurvivorToEliteTurnedPool()
    {
        var sim = CreateSurvivalSim();
        var sos = sim.Survivors.ActiveDistress!;
        var victim = sim.Survivors.GetById(sos.SurvivorId)!;

        sos.TimeRemaining = 0.05f;
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        for (var i = 0; i < 10; i++) sim.Step(idle);

        Assert.Equal(SurvivorStatus.TurnedDead, victim.Status);
        Assert.False(victim.TurnedSpawned);
        Assert.Equal(1, sim.Survivors.TurnedCount);
        Assert.Equal(1, sim.Survivors.PendingEliteTurnedCount);
        Assert.Null(sim.Survivors.ActiveDistress);
    }

    [Fact]
    public void OvernightDecayCreatesEliteTurnedZombieWithBonusLootDrop()
    {
        var sim = CreateSurvivalSim(seed: 12);
        sim.Director.Enabled = true;

        var turned = sim.Survivors.ResolveOvernightDecay(survivedDay: 8, new Random(12), null);
        Assert.True(turned > 0);
        Assert.True(sim.Survivors.PendingEliteTurnedCount > 0);

        var eliteRecord = sim.Survivors.PopNextEliteTurned()!;
        var eliteZombie = sim.SpawnEliteTurnedZombie(eliteRecord, sim.Player.Position + new Vec2(0f, 3.5f));
        Assert.True(eliteZombie.IsEliteTurned);
        Assert.Equal(eliteRecord.Name, eliteZombie.EliteName);

        var scrapBefore = sim.Inventory.Scrap;
        var fire = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, true, true, false);
        sim.ActiveWeapon.SetAmmoForLoad(30);
        for (var i = 0; i < 80 && !eliteZombie.IsDead; i++) sim.Step(fire);

        Assert.True(eliteZombie.IsDead);
        Assert.True(sim.Inventory.Scrap > scrapBefore, "Killing elite turned zombie must grant bonus salvage drop.");
    }

    [Fact]
    public void GuardShootsEngineerRepairsFasterAndMedicSuppressesInfection()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        var gunner = sim.Survivors.All.First(s => s.Role == SurvivorRole.Gunner);
        var engineer = sim.Survivors.All.First(s => s.Role == SurvivorRole.Engineer);
        var medic = sim.Survivors.All.First(s => s.Role == SurvivorRole.Medic);

        gunner.Status = SurvivorStatus.Recruited;
        gunner.Job = NpcJob.Guard;
        gunner.Position = sim.World.BaseCenterWorld + gunner.HomeOffset;

        engineer.Status = SurvivorStatus.Recruited;
        engineer.Job = NpcJob.Repair;
        var targetBuilding = sim.Shelter.Buildings.First(b => b.Config.Id == "wood_barricade");
        engineer.Position = sim.World.GridToWorldCenter(targetBuilding.GridPos);
        targetBuilding.ApplyDamage(100f);
        var hpDamaged = targetBuilding.Hp;

        var targetZombie = sim.SpawnZombie(gunner.Position + new Vec2(4f, 0f), hpOverride: 120f, speedScale: 0f);
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        for (var i = 0; i < 60; i++) sim.Step(idle);

        Assert.True(targetZombie.Hp < 120f, "Guard NPC should shoot nearby zombies.");
        Assert.True(targetBuilding.Hp > hpDamaged + 20f, "Engineer NPC should rapidly repair damaged shelter building.");

        // Medic suppresses infection progression
        medic.Status = SurvivorStatus.Recruited;
        medic.Job = NpcJob.Medic;
        medic.Position = sim.World.BaseCenterWorld;
        gunner.Infection = 50f;
        for (var i = 0; i < 60; i++) sim.Step(idle);
        Assert.True(gunner.Infection < 50f, "Active Medic NPC should suppress base NPC infection.");
    }

    [Fact]
    public void BaseInfectionTurnsNpcInsideShelterWhileAntibioticCuresIt()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        var npc = sim.Survivors.All.First();
        npc.Status = SurvivorStatus.Recruited;
        npc.Job = NpcJob.Guard;
        npc.Position = sim.World.BaseCenterWorld + new Vec2(3f, 0f);
        npc.Infection = 50f;

        // Cure via Antibiotic
        var abBefore = sim.Inventory.Antibiotics;
        Assert.True(sim.TryCureNpc(npc.Id));
        Assert.Equal(abBefore - 1, sim.Inventory.Antibiotics);
        Assert.Equal(0f, npc.Infection);

        // Push infection to 100% -> turns into elite zombie inside shelter
        npc.Infection = 99.8f;
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitZ, false, false, false);
        for (var i = 0; i < 20; i++) sim.Step(idle);

        Assert.Equal(SurvivorStatus.TurnedDead, npc.Status);
        Assert.Contains(sim.Zombies, z => z.IsEliteTurned && z.EliteName == npc.Name);
    }

    [Fact]
    public void SaveSystemV3PreservesSurvivorsJobsInfectionAntibioticsAndDistress()
    {
        var sim = CreateSurvivalSim();
        sim.Inventory.Antibiotics = 5;
        var npc = sim.Survivors.All.First(s => s.Status == SurvivorStatus.WildAlive);
        npc.Status = SurvivorStatus.Recruited;
        npc.Job = NpcJob.Repair;
        npc.Hp = 64f;
        npc.Infection = 43f;
        var distressId = sim.Survivors.ActiveDistress!.SurvivorId;

        var json = SaveSystem.Serialize(sim);
        var restored = CreateSurvivalSim(seed: 99);
        SaveSystem.Restore(restored, json);

        var rn = restored.Survivors.GetById(npc.Id)!;
        Assert.Equal(5, restored.Inventory.Antibiotics);
        Assert.Equal(SurvivorStatus.Recruited, rn.Status);
        Assert.Equal(NpcJob.Repair, rn.Job);
        Assert.Equal(64f, rn.Hp, 1);
        Assert.Equal(43f, rn.Infection, 1);
        Assert.NotNull(restored.Survivors.ActiveDistress);
        Assert.Equal(distressId, restored.Survivors.ActiveDistress!.SurvivorId);
    }
}
