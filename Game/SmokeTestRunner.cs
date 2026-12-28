using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;
using RainyNightDefense.Game.UI;

namespace RainyNightDefense.Game;

public sealed class SmokeTestRunner
{
    private readonly string _outputDir;
    private int _frame;
    private int _stage;
    private bool _firePulse;
    private double _fpsSum;
    private double _fpsMin = double.MaxValue;
    private double _fpsMax;
    private int _fpsSamples;

    public EntityViewPool? Pool { get; set; }
    public WorldRenderer? WorldRenderer { get; set; }
    public UrbanInteriorLayer? UrbanLayer { get; set; }
    public Vector3 LastAimWorldPoint { get; private set; } = new(5f, 1.2f, 2f);

    private SmokeTestRunner(string outputDir)
    {
        _outputDir = outputDir;
        Directory.CreateDirectory(_outputDir);
    }

    public static SmokeTestRunner? TryCreateFromCmdline()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            const string prefix = "--smoke-test-dir=";
            if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var dir = arg[prefix.Length..].Trim().Trim('"');
                if (!string.IsNullOrWhiteSpace(dir)) return new SmokeTestRunner(dir);
            }
        }
        return null;
    }

    public void ApplyScriptedActions(GameSimulation sim, ref bool buildMode, ref int selectedBuildIndex, HudRoot hud)
    {
        _firePulse = false;
        if (_frame == 32 && _stage < 1) { _stage = 1; JumpToGrid(sim, 192, 128); } // Full 6x6 main boulevard intersection
        if (_frame == 52 && _stage < 2) { _stage = 2; JumpOutsideBuilding(sim, "supermarket_central", 0, 5); } // Supermarket ext + parking
        if (_frame == 72 && _stage < 3) { _stage = 3; JumpInside(sim, "supermarket_central", 4, 6); } // Supermarket int + shelves
        if (_frame == 92 && _stage < 4) { _stage = 4; JumpInside(sim, "clinic_central", 4, 3); } // Clinic pharmacy
        if (_frame == 112 && _stage < 5) { _stage = 5; JumpInside(sim, "police_central", 4, 7); } // Police armory
        if (_frame == 132 && _stage < 6)
        {
            _stage = 6;
            var h = sim.World.EnterableBuildings.First(b => b.Id.StartsWith("house_nr_", StringComparison.Ordinal));
            JumpOutsideBuilding(sim, h.Id, 0, 4); // Residential exterior + lawn/fence
        }
        if (_frame == 152 && _stage < 7)
        {
            _stage = 7;
            var h = sim.World.EnterableBuildings.First(b => b.Id.StartsWith("house_nr_", StringComparison.Ordinal));
            JumpInside(sim, h.Id, 3, 2); // Residential 4-room interior
        }
        if (_frame == 172 && _stage < 8)
        {
            _stage = 8;
            var wh = sim.World.EnterableBuildings.First(b => b.District == "south_industrial");
            JumpOutsideBuilding(sim, wh.Id, 0, 5); // South industrial apron + trucks
        }
        if (_frame == 192 && _stage < 9)
        {
            _stage = 9;
            // Combat + loot playtest right at shelter plaza
            var crate = sim.LootContainers.First(l => l.TableId == "supply_crate");
            var safe = sim.World.ResolveCircleMovement(crate.WorldPos + new Vec2(1.2f, 1.2f), crate.WorldPos + new Vec2(1.2f, 1.2f), sim.Player.Radius, true);
            sim.Player.Position = safe;
            sim.TryInteractNearest();
            sim.SpawnZombie(safe + new Vec2(6.5f, -1.5f), 85f, "walker");
            sim.SpawnZombie(safe + new Vec2(7.5f, 1.0f), 65f, "runner");
            LastAimWorldPoint = new Vector3(safe.X + 6.5f, 1.2f, safe.Z - 1.5f);
        }
        if (_frame is >= 198 and <= 202) _firePulse = true;
        if (_frame == 212 && _stage < 10)
        {
            _stage = 10;
            sim.Director.TriggerNightEarly();
            var bc = sim.World.BaseCenterWorld;
            sim.Player.Position = bc + new Vec2(-2.5f, 3.0f);
            for (var i = 0; i < 6; i++)
                sim.SpawnZombie(bc + new Vec2(9f + (i % 3) * 1.6f, -4f + (i / 3) * 2.2f), 70f, i % 3 == 0 ? "screamer" : "walker");
        }
        if (_frame == 232 && _stage < 11)
        {
            _stage = 11;
            hud.ToggleHelpTips();
            hud.SetMapOpen(true);
        }
    }

    public PlayerInputFrame BuildInputFrame(GameSimulation sim)
    {
        var aim = _firePulse ? new Vec2(0.95f, -0.22f).Normalized() : new Vec2(0.6f, -0.8f).Normalized();
        return new PlayerInputFrame(Vec2.Zero, aim, _firePulse, _firePulse, false);
    }

    public void OnFrameRendered(Viewport viewport, SceneTree tree, GameSimulation sim)
    {
        _frame++;
        if (_frame is >= 15 and <= 240)
        {
            var fps = Engine.GetFramesPerSecond();
            if (fps > 0)
            {
                _fpsSum += fps;
                _fpsSamples++;
                if (fps < _fpsMin) _fpsMin = fps;
                if (fps > _fpsMax) _fpsMax = fps;
            }
        }

        switch (_frame)
        {
            case 24: SaveScreenshot(viewport, "01_downtown_shelter_day.png"); break;
            case 44: SaveScreenshot(viewport, "02_downtown_boulevard_intersection.png"); break;
            case 64: SaveScreenshot(viewport, "03_supermarket_exterior_parking.png"); break;
            case 84: SaveScreenshot(viewport, "04_supermarket_interior_aisles.png"); break;
            case 104: SaveScreenshot(viewport, "05_clinic_interior_pharmacy.png"); break;
            case 124: SaveScreenshot(viewport, "06_police_interior_armory.png"); break;
            case 144: SaveScreenshot(viewport, "07_north_suburb_exterior_yards.png"); break;
            case 164: SaveScreenshot(viewport, "08_north_house_interior_full.png"); break;
            case 184: SaveScreenshot(viewport, "09_south_industrial_warehouse.png"); break;
            case 202: SaveScreenshot(viewport, "10_combat_playtest_shoot_and_loot.png"); break;
            case 224: SaveScreenshot(viewport, "11_night_horde_rain_atmosphere.png"); break;
            case 240: SaveScreenshot(viewport, "12_full_city_map_and_hud.png"); break;
            case >= 246:
                var avg = _fpsSamples > 0 ? _fpsSum / _fpsSamples : 0;
                var min = _fpsSamples > 0 ? _fpsMin : 0;
                var draws = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
                var objs = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame);
                GD.Print($"[PZ_QA_SUMMARY] frames={_frame} fps_avg={avg:F1} fps_min={min:F1} fps_max={_fpsMax:F1} draw_calls={draws} objects={objs} chunks={WorldRenderer?.LoadedChunkCount ?? 0} bldgs={UrbanLayer?.LoadedBuildingCount ?? 0} kills={sim.KillCount} loot={sim.LootContainers.Count(l => l.IsLooted)}");
                tree.Quit(0);
                break;
        }
    }

    private static void JumpToGrid(GameSimulation sim, int gx, int gy)
    {
        var p = sim.World.GridToWorldCenter(new GridPos(gx, gy));
        sim.Player.Position = sim.World.ResolveCircleMovement(p, p, sim.Player.Radius, true);
    }

    private static void JumpOutsideBuilding(GameSimulation sim, string id, int offX, int offY)
    {
        var b = sim.World.EnterableBuildings.First(x => x.Id == id);
        JumpToGrid(sim, b.X + b.W / 2 + offX, b.Y + b.H + offY);
    }

    private static void JumpInside(GameSimulation sim, string id, int lx, int ly)
    {
        var b = sim.World.EnterableBuildings.First(x => x.Id == id);
        JumpToGrid(sim, b.X + lx, b.Y + ly);
    }

    private void SaveScreenshot(Viewport viewport, string fileName)
    {
        var image = viewport.GetTexture().GetImage();
        var path = Path.Combine(_outputDir, fileName);
        var err = image.SavePng(path);
        GD.Print($"[SMOKE_TEST_CAPTURE] {path} err={err} size={image.GetWidth()}x{image.GetHeight()}");
    }
}
