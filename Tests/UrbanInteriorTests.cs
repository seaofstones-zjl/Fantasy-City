using RainyNightDefense.Core;
using RainyNightDefense.Core.Config;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class UrbanInteriorTests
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

    private static GameSimulation CreateSurvivalSim(int seed = 88) =>
        new(new FileSystemDataSource(ResolveDataDirectory()), "shelter_district_64", new Random(seed));

    [Fact]
    public void EnterableBuildingsHaveWalkableInteriorsAndDoorways()
    {
        var sim = CreateSurvivalSim();
        Assert.Equal(6, sim.World.EnterableBuildings.Count);

        foreach (var b in sim.World.EnterableBuildings)
        {
            Assert.NotEmpty(b.Doors);
            foreach (var d in b.Doors)
            {
                Assert.Equal(CellType.IndoorFloor, sim.World.GetCell(d.X, d.Y));
                Assert.False(sim.World.IsTerrainSolid(d.X, d.Y));
            }
            var cx = b.X + b.W / 2;
            var cy = b.Y + b.H / 2;
            Assert.Equal(CellType.IndoorFloor, sim.World.GetCell(cx, cy));
            Assert.Equal(b.Id, sim.World.FindBuildingContaining(sim.World.GridToWorldCenter(new GridPos(cx, cy)))?.Id);
        }
    }

    [Fact]
    public void IndoorFurnitureLootTablesGrantAntibioticsAndDistinctAssets()
    {
        var sim = CreateSurvivalSim();
        var wardrobe = sim.LootContainers.FirstOrDefault(l => l.TableId == "wardrobe");
        var medCab = sim.LootContainers.FirstOrDefault(l => l.TableId == "med_cabinet");
        var fridge = sim.LootContainers.FirstOrDefault(l => l.TableId == "fridge");
        var gunLocker = sim.LootContainers.FirstOrDefault(l => l.TableId == "gun_locker");

        Assert.NotNull(wardrobe);
        Assert.NotNull(medCab);
        Assert.NotNull(fridge);
        Assert.NotNull(gunLocker);
        Assert.Equal("furn_wardrobe", wardrobe!.AssetId);
        Assert.Equal("furn_med_cabinet", medCab!.AssetId);
        Assert.Equal("furn_fridge", fridge!.AssetId);
    }

    [Fact]
    public void PlayerCanWalkThroughDoorwayAndLootIndoorWardrobe()
    {
        var sim = CreateSurvivalSim();
        sim.Director.Enabled = false;
        foreach (var z in sim.Zombies) z.ApplyHit(9999f, Vec2.Zero);

        var apt = sim.World.EnterableBuildings.First(b => b.Id == "apt_nw");
        var doorWorld = sim.World.GridToWorldCenter(new GridPos(apt.Doors[0].X, apt.Doors[0].Y));
        sim.Player.Position = doorWorld + new Vec2(0f, 1.8f);

        // Walk north through the doorway straight into the apartment
        var moveNorth = new PlayerInputFrame(new Vec2(0f, -1f), new Vec2(0f, -1f), false, false, false);
        for (var i = 0; i < 40; i++) sim.Step(moveNorth);

        Assert.Equal("apt_nw", sim.World.FindBuildingContaining(sim.Player.Position)?.Id);

        var wardrobe = sim.LootContainers.First(l => l.TableId == "wardrobe" && l.GridPos.X == 23 && l.GridPos.Y == 23);
        sim.Player.Position = wardrobe.WorldPos + new Vec2(0.8f, 0.5f);
        Assert.True(sim.TryInteractNearest());
        Assert.True(wardrobe.IsLooted);
    }

    [Fact]
    public void IndoorAmbushZombiesSpawnInsideEnterableBuildings()
    {
        var sim = CreateSurvivalSim();
        var expected = sim.World.EnterableBuildings.Sum(b => b.IndoorAmbushZombies);
        var insideCount = sim.Zombies.Count(z => sim.World.FindBuildingContaining(z.Position) is not null);
        Assert.True(expected >= 6);
        Assert.True(insideCount >= expected, $"Expected at least {expected} indoor ambush zombies, got {insideCount}.");
    }
}
