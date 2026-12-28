using RainyNightDefense.Core.AI;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;
using Xunit;

namespace RainyNightDefense.Tests;

public sealed class FlowFieldTests
{
    private static WorldGrid CreateOpenGrid(int size = 24) => new(new WorldPreset
    {
        Id = "flow_test", Width = size, Height = size, CellSize = 1.5f,
        BaseCenterX = size / 2, BaseCenterY = size / 2, BaseClearRadius = 2, SpawnMargin = 1
    });

    private static BuildingConfig MakeWall(string id, float breakCost, bool blocksMovement = true, bool blocksZombie = true) => new()
    {
        Id = id, Name = id, MaxHp = 100f, BreakCost = breakCost,
        BlocksMovement = blocksMovement, BlocksZombie = blocksZombie
    };

    [Fact]
    public void FlowFieldRoutesAroundWallToOpenGap()
    {
        var grid = CreateOpenGrid(20);
        var center = grid.BaseCenter;
        var wallCfg = MakeWall("thick_wall", breakCost: 25f);
        for (var x = 8; x <= 15; x++)
            grid.SetBuildingAt(x, center.Y - 2, new BuildingState(x, wallCfg, new GridPos(x, center.Y - 2)));

        var field = new FlowField(grid);
        field.Rebuild(grid, center);
        var startDir = field.SampleDirection(new GridPos(10, center.Y - 3));
        Assert.True(startDir.X < -0.5f, $"Expected detour toward gap (-X), got {startDir}.");
    }

    [Fact]
    public void FlowFieldTargetsWeakestDoorWhenCompletelyEnclosed()
    {
        var grid = CreateOpenGrid(20);
        var center = grid.BaseCenter;
        var strongWall = MakeWall("reinforced", breakCost: 30f);
        var weakDoor = MakeWall("door", breakCost: 5f, blocksMovement: false, blocksZombie: true);
        var id = 1;

        for (var x = center.X - 2; x <= center.X + 2; x++)
        {
            for (var y = center.Y - 2; y <= center.Y + 2; y++)
            {
                var isEdge = x == center.X - 2 || x == center.X + 2 || y == center.Y - 2 || y == center.Y + 2;
                if (!isEdge) continue;
                var cfg = (x == center.X && y == center.Y - 2) ? weakDoor : strongWall;
                grid.SetBuildingAt(x, y, new BuildingState(id++, cfg, new GridPos(x, y)));
            }
        }

        var field = new FlowField(grid);
        field.Rebuild(grid, center);
        Assert.True(field.SampleDirection(new GridPos(center.X, center.Y - 3)).Z > 0.5f);
        Assert.True(field.SampleDirection(new GridPos(center.X + 2, center.Y - 3)).X < -0.5f);
    }

    [Fact]
    public void FlowFieldBreaksThroughWallInsteadOfWalkingExcessiveMaze()
    {
        var grid = CreateOpenGrid(30);
        var center = grid.BaseCenter;
        var woodWall = MakeWall("wood_wall", breakCost: 8f);
        var id = 1;
        for (var x = 5; x <= 25; x++)
            grid.SetBuildingAt(x, center.Y - 2, new BuildingState(id++, woodWall, new GridPos(x, center.Y - 2)));

        var field = new FlowField(grid);
        field.Rebuild(grid, center);
        Assert.True(field.SampleDirection(new GridPos(center.X, center.Y - 3)).Z > 0.5f);
    }

    [Fact]
    public void FlowFieldPrefersBarbedWireFunnelOverWoodBarricade()
    {
        var grid = CreateOpenGrid(20);
        var center = grid.BaseCenter;
        var barricade = MakeWall("wood_barricade", breakCost: 14f);
        var wire = MakeWall("barbed_wire", breakCost: 2f, blocksMovement: false, blocksZombie: false);
        var id = 1;

        for (var x = 5; x <= 15; x++)
        {
            var cfg = (x == center.X - 1) ? wire : barricade;
            grid.SetBuildingAt(x, center.Y - 2, new BuildingState(id++, cfg, new GridPos(x, center.Y - 2)));
        }

        var field = new FlowField(grid);
        field.Rebuild(grid, center);
        var dir = field.SampleDirection(new GridPos(center.X, center.Y - 3));
        Assert.True(dir.X < -0.5f, $"Expected zombies to funnel toward low-cost barbed wire (-X), got {dir}.");
    }
}
