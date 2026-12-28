using System.Diagnostics;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.World;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class UrbanCityGeneratorTests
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

    private static GameSimulation CreateUrban120Sim(int seed = 2026) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "urban_zomboid_120", new Random(seed));

    [Fact]
    public void UrbanZomboid120GeneratesLargeMultiRoomBuildingsWithSubRoomsAndDualExits()
    {
        var sim = CreateUrban120Sim();
        Assert.Equal("urban_zomboid_120", sim.World.PresetId);
        Assert.Equal(120, sim.World.Width);
        Assert.Equal(120, sim.World.Height);
        Assert.True(sim.World.EnterableBuildings.Count >= 10);

        foreach (var b in sim.World.EnterableBuildings)
        {
            Assert.True(b.W * b.H >= 110, $"Building '{b.Id}' too small: {b.W}x{b.H}");
            Assert.True(b.SubRooms.Count >= 3, $"Building '{b.Id}' should have >= 3 sub-rooms.");
            Assert.True(b.Doors.Count >= 2, $"Building '{b.Id}' should have >= 2 exterior exits (no dead-end traps).");
            Assert.NotEmpty(b.InteriorWalls);
        }
    }

    [Fact]
    public void EveryBuildingInteriorAndLootFurnitureIsReachableFromBaseCenter()
    {
        var sim = CreateUrban120Sim();
        sim.FlowField.Rebuild(sim.World, sim.World.BaseCenter);

        foreach (var b in sim.World.EnterableBuildings)
        {
            foreach (var d in b.Doors)
            {
                var cost = sim.FlowField.GetIntegrationCost(d.X, d.Y);
                Assert.True(float.IsFinite(cost), $"Door ({d.X},{d.Y}) of '{b.Id}' is unreachable from base center!");
            }
        }

        foreach (var loot in sim.LootContainers)
        {
            var cost = sim.FlowField.GetIntegrationCost(loot.GridPos.X, loot.GridPos.Y);
            Assert.True(float.IsFinite(cost), $"Loot '{loot.DisplayName}' ({loot.TableId}) at ({loot.GridPos.X},{loot.GridPos.Y}) is unreachable!");
        }
    }

    [Fact]
    public void SubRoomDetectionIdentifiesExactRoomAndFurnitureMatchesTheme()
    {
        var sim = CreateUrban120Sim();

        var house = sim.World.EnterableBuildings.First(b => b.Id == "house_n1");
        var masterBed = house.SubRooms.First(sr => sr.Name == "主卧");
        var masterCenter = sim.World.GridToWorldCenter(new(masterBed.X + 1, masterBed.Y + 1));
        Assert.Equal("主卧", sim.World.FindSubRoomContaining(masterCenter)?.Name);

        var clinic = sim.World.EnterableBuildings.First(b => b.Id == "clinic_ne");
        var pharmacy = clinic.SubRooms.First(sr => sr.Name == "核心药房");
        Assert.Contains(sim.LootContainers, l =>
            l.TableId == "med_cabinet" &&
            l.GridPos.X >= pharmacy.X && l.GridPos.X < pharmacy.X + pharmacy.W &&
            l.GridPos.Y >= pharmacy.Y && l.GridPos.Y < pharmacy.Y + pharmacy.H);

        var police = sim.World.EnterableBuildings.First(b => b.Id == "police_sw");
        var armory = police.SubRooms.First(sr => sr.Name == "军械装备库");
        Assert.Contains(sim.LootContainers, l =>
            l.TableId == "gun_locker" &&
            l.GridPos.X >= armory.X && l.GridPos.X < armory.X + armory.W &&
            l.GridPos.Y >= armory.Y && l.GridPos.Y < armory.Y + armory.H);
    }

    [Fact]
    public void UrbanZomboid120TickAndFlowFieldPerformanceWithinBudget()
    {
        var sim = CreateUrban120Sim();
        sim.Director.Enabled = false;
        var idle = new PlayerInputFrame(Core.Math.Vec2.Zero, Core.Math.Vec2.UnitX, false, false, false);

        var sw = Stopwatch.StartNew();
        sim.FlowField.Rebuild(sim.World, sim.World.BaseCenter);
        for (var i = 0; i < 120; i++) sim.Step(idle);
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 2500, $"120x120 FlowField + 120 ticks took too long: {sw.ElapsedMilliseconds} ms");
    }
}
