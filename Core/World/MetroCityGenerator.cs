namespace RainyNightDefense.Core.World;

public static class MetroCityGenerator
{
    public const int ChunkCells = 32;

    public static readonly int[] MainRoadCenters = [64, 128, 192, 256, 320];
    public static readonly int[] SecondaryRoadCenters = [32, 96, 160, 224, 288, 352];

    public static void Populate(WorldPreset preset)
    {
        var rng = new Random(preset.ProceduralSeed);
        BuildRoadNetwork(preset);
        BuildDistricts(preset);
        BuildCentralShelterAndLoot(preset);
        BuildCentralLandmarks(preset);
        PopulateCityBlocks(preset, rng);
        BuildOuterSkyline(preset);
        BuildAvenueVehicleCover(preset, rng);
    }

    private static void BuildRoadNetwork(WorldPreset preset)
    {
        var roads = new SortedSet<int>();
        foreach (var c in MainRoadCenters)
            for (var d = -3; d <= 2; d++)
                roads.Add(c + d);
        foreach (var c in SecondaryRoadCenters)
            for (var d = -2; d <= 1; d++)
                roads.Add(c + d);

        preset.RoadRows = [.. roads];
        preset.RoadCols = [.. roads];
    }

    private static void BuildDistricts(WorldPreset preset)
    {
        // Exact non-overlapping pinwheel partition covering all 10x10 city blocks (32..351)
        preset.Districts =
        [
            new() { Id = "central_downtown", Name = "市中心核心商圈", Theme = "mart", X = 128, Y = 128, W = 128, H = 128 },
            new() { Id = "north_residential", Name = "北城住宅社区", Theme = "apartment", X = 32, Y = 32, W = 224, H = 96 },
            new() { Id = "east_civic_med", Name = "东城医疗市政区", Theme = "clinic", X = 256, Y = 32, W = 96, H = 224 },
            new() { Id = "south_industrial", Name = "南城工业物流区", Theme = "hardware", X = 128, Y = 256, W = 224, H = 96 },
            new() { Id = "west_oldtown", Name = "西城老街生活区", Theme = "police", X = 32, Y = 128, W = 96, H = 224 }
        ];
    }

    private static void BuildCentralShelterAndLoot(WorldPreset preset)
    {
        var c = new GridPosDto { X = preset.BaseCenterX, Y = preset.BaseCenterY };
        preset.InitialBuildings =
        [
            new() { BuildingId = "generator_core", X = c.X, Y = c.Y },
            new() { BuildingId = "workbench", X = c.X - 3, Y = c.Y - 1 },
            new() { BuildingId = "searchlight", X = c.X + 3, Y = c.Y + 1 },
            new() { BuildingId = "wood_barricade", X = c.X - 4, Y = c.Y - 4 },
            new() { BuildingId = "wood_barricade", X = c.X - 3, Y = c.Y - 4 },
            new() { BuildingId = "wood_barricade", X = c.X + 3, Y = c.Y - 4 },
            new() { BuildingId = "wood_barricade", X = c.X + 4, Y = c.Y - 4 },
            new() { BuildingId = "barbed_wire", X = c.X - 1, Y = c.Y - 4 },
            new() { BuildingId = "barbed_wire", X = c.X, Y = c.Y - 4 },
            new() { BuildingId = "wood_barricade", X = c.X - 4, Y = c.Y + 4 },
            new() { BuildingId = "wood_barricade", X = c.X - 3, Y = c.Y + 4 },
            new() { BuildingId = "wood_barricade", X = c.X + 3, Y = c.Y + 4 },
            new() { BuildingId = "wood_barricade", X = c.X + 4, Y = c.Y + 4 },
            new() { BuildingId = "barbed_wire", X = c.X, Y = c.Y + 4 },
            new() { BuildingId = "barbed_wire", X = c.X + 1, Y = c.Y + 4 }
        ];

        preset.LootSpawns =
        [
            new() { TableId = "supply_crate", X = c.X - 5, Y = c.Y - 1 },
            new() { TableId = "electronics_cache", X = c.X + 5, Y = c.Y - 2 },
            new() { TableId = "ammo_box", X = c.X - 5, Y = c.Y + 5 },
            new() { TableId = "hardware_cache", X = c.X + 5, Y = c.Y + 5 }
        ];
    }

    private static void BuildCentralLandmarks(WorldPreset preset)
    {
        const string dist = "central_downtown";
        UrbanCityGenerator.BuildSupermarket(preset, "supermarket_central", "中心连锁超市", 168, 168, dist);
        UrbanCityGenerator.BuildClinic(preset, "clinic_central", "中心综合医院", 204, 168, dist);
        UrbanCityGenerator.BuildPoliceStation(preset, "police_central", "市中心警察总局", 168, 204, dist);
        UrbanCityGenerator.BuildHardwareWarehouse(preset, "hardware_central", "中心五金汽修城", 204, 204, dist);
    }

    private static void PopulateCityBlocks(WorldPreset preset, Random rng)
    {
        var idx = 0;
        for (var cy = 1; cy <= 10; cy++)
        {
            for (var cx = 1; cx <= 10; cx++)
            {
                if (cx is 5 or 6 && cy is 5 or 6) continue;

                var lotX = cx * ChunkCells + (cx % 2 == 0 ? 4 : 3);
                var lotY = cy * ChunkCells + (cy % 2 == 0 ? 4 : 3);
                var district = ResolveDistrictId(cx * ChunkCells + 16, cy * ChunkCells + 16, preset);

                // Leave a few breathing plazas/parking lots for authentic urban rhythm
                if ((cx == 2 && cy == 2) || (cx == 9 && cy == 2) || (cx == 3 && cy == 9) || (cx == 9 && cy == 8))
                {
                    TryAddCover(preset, lotX + 4, lotY + 5, 4, 2, "prop_pickup", 0f);
                    TryAddCover(preset, lotX + 14, lotY + 14, 4, 2, "prop_container_green", 90f);
                    continue;
                }

                idx++;
                switch (district)
                {
                    case "north_residential":
                        PopulateResidentialBlock(preset, lotX, lotY, idx, rng, district);
                        break;
                    case "east_civic_med":
                        PopulateCivicMedBlock(preset, lotX, lotY, idx, rng, district);
                        break;
                    case "south_industrial":
                        PopulateIndustrialBlock(preset, lotX, lotY, idx, rng, district);
                        break;
                    case "west_oldtown":
                        PopulateOldtownBlock(preset, lotX, lotY, idx, rng, district);
                        break;
                    default:
                        PopulateDowntownBlock(preset, lotX, lotY, idx, rng, district);
                        break;
                }
            }
        }
    }

    private static void PopulateResidentialBlock(WorldPreset preset, int lotX, int lotY, int idx, Random rng, string dist)
    {
        var roll = rng.Next(100);
        if (roll < 15)
        {
            UrbanCityGenerator.BuildClinic(preset, $"clinic_nr_{idx}", "社区卫生室", lotX + 2, lotY + 2, dist);
            TryAddCover(preset, lotX + 16, lotY + 4, 4, 2, "prop_pickup", 90f);
            return;
        }
        if (roll < 28)
        {
            UrbanCityGenerator.BuildSupermarket(preset, $"mart_nr_{idx}", "社区便利超市", lotX + 2, lotY + 12, dist);
            TryAddCover(preset, lotX + 16, lotY + 3, 4, 2, "prop_pickup", 0f);
            return;
        }

        // Single-family detached houses (mostly 1 per lot, occasionally 2 side-by-side)
        UrbanCityGenerator.BuildMultiRoomHouse(preset, $"house_nr_{idx}a", $"北城住宅 {idx}-A", lotX, lotY + 2, 11, 10, doorSouth: true, mirror: idx % 2 == 0, dist);
        if (roll < 62)
        {
            UrbanCityGenerator.BuildMultiRoomHouse(preset, $"house_nr_{idx}b", $"北城住宅 {idx}-B", lotX + 13, lotY + 12, 11, 10, doorSouth: false, mirror: idx % 2 == 1, dist);
        }
        else
        {
            TryAddCover(preset, lotX + 15, lotY + 5, 4, 2, "prop_pickup", 0f);
            TryAddCover(preset, lotX + 2, lotY + 17, 4, 2, "prop_container_green", 0f);
        }
    }

    private static void PopulateCivicMedBlock(WorldPreset preset, int lotX, int lotY, int idx, Random rng, string dist)
    {
        var roll = idx % 4;
        if (roll == 0)
            UrbanCityGenerator.BuildClinic(preset, $"clinic_ec_{idx}", $"东城诊所 {idx}", lotX + 2, lotY + 2, dist);
        else if (roll == 1)
            UrbanCityGenerator.BuildPoliceStation(preset, $"police_ec_{idx}", $"东城警务所 {idx}", lotX + 10, lotY + 11, dist);
        else if (roll == 2)
            UrbanCityGenerator.BuildMultiRoomHouse(preset, $"house_ec_{idx}", $"东城公寓 {idx}", lotX + 2, lotY + 11, 12, 10, doorSouth: false, mirror: true, dist);
        else
        {
            TryAddCover(preset, lotX + 3, lotY + 3, 7, 6, "city_building_medium", 90f);
            TryAddCover(preset, lotX + 14, lotY + 14, 7, 6, "city_building_small", -90f);
            return;
        }

        if (rng.Next(100) < 65)
        {
            var towerAsset = rng.Next(2) == 0 ? "city_building_small" : "city_building_medium";
            var tx = roll == 0 ? lotX + 15 : lotX + 2;
            var ty = roll == 0 ? lotY + 14 : lotY + 2;
            TryAddCover(preset, tx, ty, 7, 6, towerAsset, roll * 90f);
        }
    }

    private static void PopulateIndustrialBlock(WorldPreset preset, int lotX, int lotY, int idx, Random rng, string dist)
    {
        var roll = idx % 3;
        if (roll != 2)
        {
            UrbanCityGenerator.BuildHardwareWarehouse(preset, $"wh_si_{idx}", $"物流仓库 {idx}", lotX + (roll == 0 ? 1 : 10), lotY + (roll == 0 ? 2 : 11), dist);
            TryAddCover(preset, lotX + (roll == 0 ? 16 : 3), lotY + (roll == 0 ? 15 : 4), 4, 2, rng.Next(2) == 0 ? "prop_container_green" : "prop_container_red", 0f);
            TryAddCover(preset, lotX + (roll == 0 ? 3 : 16), lotY + (roll == 0 ? 17 : 4), 4, 2, "prop_truck", roll == 0 ? 0f : 180f);
        }
        else
        {
            // Container yard block
            TryAddCover(preset, lotX + 2, lotY + 3, 4, 2, "prop_container_green", 0f);
            TryAddCover(preset, lotX + 10, lotY + 3, 4, 2, "prop_container_red", 0f);
            TryAddCover(preset, lotX + 18, lotY + 3, 4, 2, "prop_container_green", 0f);
            TryAddCover(preset, lotX + 6, lotY + 15, 4, 2, "prop_truck", 90f);
            TryAddCover(preset, lotX + 15, lotY + 15, 4, 2, "prop_container_red", 0f);
        }
    }

    private static void PopulateOldtownBlock(WorldPreset preset, int lotX, int lotY, int idx, Random rng, string dist)
    {
        var roll = idx % 4;
        if (roll == 0)
            UrbanCityGenerator.BuildSupermarket(preset, $"mart_wo_{idx}", $"老街商超 {idx}", lotX + 2, lotY + 11, dist);
        else if (roll == 1)
            UrbanCityGenerator.BuildPoliceStation(preset, $"police_wo_{idx}", $"老街分局 {idx}", lotX + 10, lotY + 2, dist);
        else if (roll == 2)
            UrbanCityGenerator.BuildMultiRoomHouse(preset, $"house_wo_{idx}", $"老街民宅 {idx}", lotX + 2, lotY + 2, 12, 10, doorSouth: true, mirror: false, dist);
        else
            UrbanCityGenerator.BuildMultiRoomHouse(preset, $"house_wo_{idx}b", $"老街民宅 {idx}", lotX + 10, lotY + 12, 12, 10, doorSouth: false, mirror: true, dist);

        if (rng.Next(100) < 55)
            TryAddCover(preset, lotX + 15, lotY + 16, 4, 2, rng.Next(2) == 0 ? "prop_pickup" : "prop_container_red", 0f);
    }

    private static void PopulateDowntownBlock(WorldPreset preset, int lotX, int lotY, int idx, Random rng, string dist)
    {
        var roll = idx % 5;
        if (roll == 0)
            UrbanCityGenerator.BuildSupermarket(preset, $"mart_dt_{idx}", $"商圈超市 {idx}", lotX + 2, lotY + 2, dist);
        else if (roll == 1)
            UrbanCityGenerator.BuildClinic(preset, $"clinic_dt_{idx}", $"商圈诊所 {idx}", lotX + 10, lotY + 11, dist);
        else if (roll == 2)
            UrbanCityGenerator.BuildPoliceStation(preset, $"police_dt_{idx}", $"治安驿站 {idx}", lotX + 2, lotY + 11, dist);
        else
        {
            TryAddCover(preset, lotX + 2, lotY + 2, 7, 6, "city_building_medium", 0f);
            TryAddCover(preset, lotX + 14, lotY + 14, 7, 6, "city_building_small", 180f);
            TryAddCover(preset, lotX + 15, lotY + 4, 4, 2, "prop_pickup", 0f);
            return;
        }

        if (rng.Next(100) < 70)
            TryAddCover(preset, lotX + 15, lotY + 2, 7, 6, "city_building_small", 90f);
    }

    private static void BuildOuterSkyline(WorldPreset preset)
    {
        for (var i = 0; i <= 11; i++)
        {
            if (i % 2 != 0 && i != 0 && i != 11) continue;
            var offset = i * ChunkCells + 10;
            var asset = (i % 4 == 0) ? "city_building_medium" : "city_building_small";
            TryAddCover(preset, offset, 8, 7, 6, asset, 0f);
            TryAddCover(preset, offset, 370, 7, 6, asset, 180f);
            if (i is > 0 and < 11)
            {
                TryAddCover(preset, 8, offset, 6, 7, asset, 90f);
                TryAddCover(preset, 370, offset, 6, 7, asset, -90f);
            }
        }
    }

    private static void BuildAvenueVehicleCover(WorldPreset preset, Random rng)
    {
        string[] vehicles = ["prop_pickup", "prop_truck", "prop_container_green", "prop_container_red"];
        foreach (var rc in MainRoadCenters)
        {
            foreach (var seg in new[] { 46, 110, 174, 238, 302, 338 })
            {
                if (System.Math.Abs(seg - preset.BaseCenterX) < 22 && System.Math.Abs(rc - preset.BaseCenterY) < 22) continue;
                var asset = vehicles[rng.Next(vehicles.Length)];
                TryAddCover(preset, seg, rc - 1, 4, 2, asset, 0f);
                if (rng.Next(2) == 0)
                    TryAddCover(preset, rc - 1, seg, 2, 4, vehicles[rng.Next(vehicles.Length)], 90f);
            }
        }
    }

    private static string ResolveDistrictId(int gx, int gy, WorldPreset preset)
    {
        foreach (var d in preset.Districts)
            if (gx >= d.X && gx < d.X + d.W && gy >= d.Y && gy < d.Y + d.H)
                return d.Id;
        return "central_downtown";
    }

    private static void TryAddCover(WorldPreset preset, int x, int y, int w, int h, string assetId, float yawDeg)
    {
        if (x < 2 || y < 2 || x + w > preset.Width - 2 || y + h > preset.Height - 2) return;

        var clearR = preset.BaseClearRadius + 2;
        var bx0 = preset.BaseCenterX - clearR;
        var bx1 = preset.BaseCenterX + clearR;
        var by0 = preset.BaseCenterY - clearR;
        var by1 = preset.BaseCenterY + clearR;
        if (x < bx1 && x + w > bx0 && y < by1 && y + h > by0) return;

        foreach (var eb in preset.EnterableBuildings)
        {
            if (x < eb.X + eb.W + 2 && x + w > eb.X - 2 && y < eb.Y + eb.H + 2 && y + h > eb.Y - 2)
                return;
        }

        foreach (var cb in preset.CoverBlocks)
        {
            if (x < cb.X + cb.W + 1 && x + w > cb.X - 1 && y < cb.Y + cb.H + 1 && y + h > cb.Y - 1)
                return;
        }

        preset.CoverBlocks.Add(new CoverBlockDef { X = x, Y = y, W = w, H = h, AssetId = assetId, YawDeg = yawDeg });
    }
}
