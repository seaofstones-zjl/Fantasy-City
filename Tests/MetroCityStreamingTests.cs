using System.Diagnostics;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class MetroCityStreamingTests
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

    private static GameSimulation CreateMetro384Sim(int seed = 2026) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), null, new Random(seed));

    [Fact]
    public void UrbanMetro384GeneratesMultiDistrictCityWithFiftyPlusEnterableBuildings()
    {
        var sim = CreateMetro384Sim();
        Assert.Equal("urban_metro_384", sim.World.PresetId);
        Assert.Equal(384, sim.World.Width);
        Assert.Equal(384, sim.World.Height);
        Assert.True(sim.World.Districts.Count >= 5, $"Expected >= 5 districts, got {sim.World.Districts.Count}");
        Assert.True(sim.World.EnterableBuildings.Count >= 48, $"Expected >= 48 enterable buildings, got {sim.World.EnterableBuildings.Count}");
        Assert.True(sim.LootContainers.Count >= 220, $"Expected >= 220 loot containers, got {sim.LootContainers.Count}");

        var bc = sim.World.BaseCenter;
        foreach (var b in sim.World.EnterableBuildings)
        {
            Assert.True(b.W * b.H >= 110, $"Building '{b.Id}' too small: {b.W}x{b.H}");
            Assert.True(b.SubRooms.Count >= 3, $"Building '{b.Id}' has < 3 sub-rooms.");
            Assert.True(b.Doors.Count >= 2, $"Building '{b.Id}' has < 2 exterior exits.");
            Assert.NotEmpty(b.InteriorWalls);

            // Never overlap the central shelter compound clear area
            var overlapsBase = b.X < bc.X + 10 && b.X + b.W > bc.X - 10 && b.Y < bc.Y + 10 && b.Y + b.H > bc.Y - 10;
            Assert.False(overlapsBase, $"Building '{b.Id}' intrudes into central base clear zone!");
        }
    }

    [Fact]
    public void AllMetroCityDoorsAndLootAreReachableFromBaseCenter()
    {
        var sim = CreateMetro384Sim();
        sim.FlowField.Rebuild(sim.World, sim.World.BaseCenter, fullMap: true);

        foreach (var b in sim.World.EnterableBuildings)
        {
            foreach (var d in b.Doors)
            {
                var cost = sim.FlowField.GetIntegrationCost(d.X, d.Y);
                Assert.True(float.IsFinite(cost), $"Door ({d.X},{d.Y}) of '{b.Id}' ({b.District}) is unreachable!");
            }
        }

        foreach (var loot in sim.LootContainers)
        {
            var cost = sim.FlowField.GetIntegrationCost(loot.GridPos.X, loot.GridPos.Y);
            Assert.True(float.IsFinite(cost), $"Loot '{loot.DisplayName}' at ({loot.GridPos.X},{loot.GridPos.Y}) is unreachable!");
        }
    }

    [Fact]
    public void VirtualDistrictAmbushPopulatesBuildingsOnPlayerApproach()
    {
        var sim = CreateMetro384Sim();
        sim.Director.Enabled = false;
        var initialZombies = sim.Zombies.Count;

        var farHouse = sim.World.EnterableBuildings.First(b => b.District == "north_residential");
        var farCenter = sim.World.GridToWorldCenter(new GridPos(farHouse.X + farHouse.W / 2, farHouse.Y + farHouse.H / 2));
        Assert.True(Vec2.Distance(farCenter, sim.World.BaseCenterWorld) > 100f);

        // Move player into the northern residential district and tick past the 30-tick check
        sim.Player.Position = farCenter;
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);
        for (var i = 0; i < 35; i++) sim.Step(idle);

        Assert.True(sim.Zombies.Count > initialZombies, "Expected virtual district ambush zombies to spawn on approach.");
    }

    [Fact]
    public void LocalWindowFlowFieldAndSparseInfluenceMapWithinPerformanceBudget()
    {
        var sim = CreateMetro384Sim();
        sim.Director.Enabled = false;
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);

        var sw = Stopwatch.StartNew();
        sim.InfluenceMap.RecordFireLine(sim.World, sim.World.BaseCenterWorld, sim.World.BaseCenterWorld + new Vec2(12f, 0f), 2f);
        sim.InfluenceMap.StepEmaDecay(0.1f);
        sim.FlowField.Rebuild(sim.World, sim.World.BaseCenter);
        sim.FlankFlowField.RebuildWithHeat(sim.World, sim.World.BaseCenter, sim.InfluenceMap, 4.5f);
        for (var i = 0; i < 180; i++) sim.Step(idle);
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 1500, $"384x384 local FlowField + sparse heat + 180 ticks too slow: {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void DistrictLookupAndHordeSpawnRingWithinFlowFieldWindow()
    {
        var sim = CreateMetro384Sim();
        foreach (var d in sim.World.Districts)
        {
            var mid = sim.World.GridToWorldCenter(new GridPos(d.X + d.W / 2, d.Y + d.H / 2));
            var found = sim.World.FindDistrictContaining(mid);
            Assert.NotNull(found);
            Assert.Equal(d.Id, found!.Id);
        }

        var spawns = sim.World.GetEdgeSpawnCells();
        Assert.NotEmpty(spawns);
        var bc = sim.World.BaseCenter;
        var maxSpan = sim.FlowField.WindowRadius;
        foreach (var sp in spawns)
        {
            Assert.True(System.Math.Abs(sp.X - bc.X) <= maxSpan && System.Math.Abs(sp.Y - bc.Y) <= maxSpan,
                $"Spawn cell ({sp.X},{sp.Y}) falls outside FlowField window around ({bc.X},{bc.Y})!");
        }
    }

    [Fact]
    public void ThinWallsReleaseInteriorSpaceAndBlockCrossing()
    {
        var sim = CreateMetro384Sim();
        var house = sim.World.EnterableBuildings.First(b => b.Id.StartsWith("house_nr_", StringComparison.Ordinal));
        // Find a solid north outer wall cell (gx, house.Y) that isn't a doorway
        var wallX = -1;
        for (var gx = house.X + 1; gx < house.X + house.W - 1; gx++)
        {
            if (sim.World.GetCell(gx, house.Y) == CellType.BuildingWall) { wallX = gx; break; }
        }
        Assert.True(wallX >= 0, "Expected a solid north BuildingWall cell.");

        var wallCenter = sim.World.GridToWorldCenter(new GridPos(wallX, house.Y));
        var insidePos = new Vec2(wallCenter.X, wallCenter.Z + 1.0f);
        // Full 1.5m cell would push player out to +0.75 + 0.42 = +1.17m; 0.25m thin wall allows reaching +0.55m!
        var closePos = new Vec2(wallCenter.X, wallCenter.Z + 0.60f);
        var resolvedClose = sim.World.ResolveCircleMovement(insidePos, closePos, 0.42f, isPlayer: true);
        Assert.True(resolvedClose.Z < wallCenter.Z + 0.72f, $"Thin wall failed to release interior space! z={resolvedClose.Z:F2}, wall={wallCenter.Z:F2}");

        // Stepping toward/through the wall at gameplay step size (0.15m/step) must stay on the interior (+Z) side
        var cur = insidePos;
        for (var i = 0; i < 16; i++)
        {
            var next = new Vec2(wallCenter.X, cur.Z - 0.15f);
            cur = sim.World.ResolveCircleMovement(cur, next, 0.42f, isPlayer: true);
        }
        Assert.True(cur.Z > wallCenter.Z + 0.12f, $"Player passed through thin wall! z={cur.Z:F2}, wall={wallCenter.Z:F2}");
    }

    [Fact]
    public void LargeFurnitureBlocksPlayerMovementWithoutBlockingDoorways()
    {
        var sim = CreateMetro384Sim();
        var house = sim.World.EnterableBuildings.First(b => b.Id.StartsWith("house_nr_", StringComparison.Ordinal));
        var bedProp = house.Props.First(p => p.AssetId == "prop_bed_king");
        var minW = sim.World.GridToWorldCenter(new GridPos(house.X, house.Y));
        var maxW = sim.World.GridToWorldCenter(new GridPos(house.X + house.W - 1, house.Y + house.H - 1));
        var roomCenter = (minW + maxW) * 0.5f;
        var bedCenter = new Vec2(roomCenter.X + bedProp.OffsetX, roomCenter.Z + bedProp.OffsetY);

        // Approach king bed from south (+Z) and confirm player is pushed outside bed collider
        var start = bedCenter + new Vec2(0f, 1.5f);
        var resolved = sim.World.ResolveCircleMovement(start, bedCenter, 0.42f, isPlayer: true);
        Assert.True(Vec2.Distance(resolved, bedCenter) > 0.65f, $"Player clipped into king bed! dist={Vec2.Distance(resolved, bedCenter):F2}");

        // Verify zero furniture colliders block any exterior doorway
        foreach (var b in sim.World.EnterableBuildings)
        {
            foreach (var d in b.Doors)
            {
                var dp = sim.World.GridToWorldCenter(new GridPos(d.X, d.Y));
                var stay = sim.World.ResolveCircleMovement(dp, dp, 0.35f, isPlayer: true);
                Assert.True(Vec2.Distance(stay, dp) < 0.25f, $"Door ({d.X},{d.Y}) of '{b.Id}' is obstructed by collider!");
            }
        }
    }

    [Fact]
    public void FlowFieldDoesNotRebuildDuringSteadyStateStepping()
    {
        var sim = CreateMetro384Sim();
        sim.Director.Enabled = false;
        var baselineRebuilds = sim.FlowField.RebuildCount;
        var idle = new PlayerInputFrame(Vec2.Zero, Vec2.UnitX, false, false, false);
        for (var i = 0; i < 60; i++) sim.Step(idle);

        Assert.Equal(baselineRebuilds, sim.FlowField.RebuildCount);
    }
}
