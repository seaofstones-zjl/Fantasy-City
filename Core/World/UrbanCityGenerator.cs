namespace RainyNightDefense.Core.World;

public static class UrbanCityGenerator
{
    public static void PopulatePreset(WorldPreset preset)
    {
        if (!preset.UseProceduralUrbanLayout || preset.EnterableBuildings.Count > 0) return;

        if (string.Equals(preset.LayoutMode, "metro_384", StringComparison.OrdinalIgnoreCase) || preset.Width >= 256)
        {
            MetroCityGenerator.Populate(preset);
            return;
        }

        preset.RoadRows = [22, 23, 24, 25, 26, 27, 40, 41, 42, 43, 57, 58, 59, 60, 61, 62, 76, 77, 78, 79, 92, 93, 94, 95, 96, 97];
        preset.RoadCols = [22, 23, 24, 25, 26, 27, 40, 41, 42, 43, 57, 58, 59, 60, 61, 62, 76, 77, 78, 79, 92, 93, 94, 95, 96, 97];

        // Outer skyline skyscrapers (solid cover blocks mapped to Downtown City MegaKit models)
        preset.CoverBlocks =
        [
            new() { X = 8, Y = 8, W = 7, H = 6 },
            new() { X = 52, Y = 8, W = 7, H = 6 },
            new() { X = 104, Y = 8, W = 7, H = 6 },
            new() { X = 8, Y = 52, W = 6, H = 7 },
            new() { X = 104, Y = 52, W = 6, H = 7 },
            new() { X = 8, Y = 104, W = 7, H = 6 },
            new() { X = 52, Y = 104, W = 7, H = 6 },
            new() { X = 104, Y = 104, W = 7, H = 6 },
            // Street vehicle/container cover along main avenues
            new() { X = 31, Y = 23, W = 4, H = 2 },
            new() { X = 83, Y = 23, W = 4, H = 2 },
            new() { X = 31, Y = 93, W = 4, H = 2 },
            new() { X = 83, Y = 93, W = 4, H = 2 }
        ];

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

        // Keep loot[0] near shelter plaza for deterministic baseline tests
        preset.LootSpawns =
        [
            new() { TableId = "supply_crate", X = c.X - 5, Y = c.Y - 1 },
            new() { TableId = "electronics_cache", X = c.X + 5, Y = c.Y - 2 },
            new() { TableId = "ammo_box", X = 56, Y = 56 },
            new() { TableId = "hardware_cache", X = 64, Y = 64 }
        ];

        // 4 Large Civic / Commercial Buildings framing the central shelter intersection
        BuildSupermarket(preset, "supermarket_nw", "大型连锁超市", 44, 44);
        BuildClinic(preset, "clinic_ne", "社区综合医院", 64, 44);
        BuildPoliceStation(preset, "police_sw", "街区警察局", 44, 65);
        BuildHardwareWarehouse(preset, "hardware_se", "汽修五金仓库", 64, 65);

        // 6 Large Multi-Room Detached Houses surrounding the district (each 4 interconnected rooms!)
        BuildMultiRoomHouse(preset, "house_n1", "独栋住宅·北一", 44, 29, 12, 10, doorSouth: true, mirror: false);
        BuildMultiRoomHouse(preset, "house_n2", "独栋住宅·北二", 64, 29, 12, 10, doorSouth: true, mirror: true);
        BuildMultiRoomHouse(preset, "house_w1", "独栋住宅·西一", 28, 44, 11, 11, doorSouth: true, mirror: false);
        BuildMultiRoomHouse(preset, "house_e1", "独栋住宅·东一", 80, 44, 11, 11, doorSouth: true, mirror: true);
        BuildMultiRoomHouse(preset, "house_s1", "独栋住宅·南一", 44, 81, 12, 10, doorSouth: false, mirror: false);
        BuildMultiRoomHouse(preset, "house_s2", "独栋住宅·南二", 64, 81, 12, 10, doorSouth: false, mirror: true);
    }

    internal static void BuildSupermarket(WorldPreset preset, string id, string name, int x, int y, string district = "")
    {
        const int w = 12, h = 11;
        var b = new EnterableBuildingDef
        {
            Id = id, Name = name, Theme = "mart", District = district, X = x, Y = y, W = w, H = h, IndoorAmbushZombies = 3,
            Doors = [Pt(x + 6, y + h - 1), Pt(x + 7, y + h - 1), Pt(x + 3, y), Pt(x + w - 1, y + 7)],
            SubRooms =
            [
                Sub("零售货架区", "mart", x + 1, y + 1, 6, 9),
                Sub("生鲜冷链区", "clinic", x + 8, y + 1, 3, 5),
                Sub("后仓补给间", "hardware", x + 8, y + 7, 3, 3)
            ]
        };
        AddVLine(b, x + 7, y + 1, y + h - 2, gaps: [y + 3, y + 8]);
        AddHLine(b, y + 6, x + 8, x + w - 2, gaps: [x + 9]);
        AddProp(b, x, y, w, h, x + 2, y + 2, "prop_plant", 0);
        AddProp(b, x, y, w, h, x + 5, y + 8, "prop_table", 0);
        AddProp(b, x, y, w, h, x + 4, y + 8, "prop_chair", 90);
        AddProp(b, x, y, w, h, x + 10, y + 5, "prop_sink", -90);
        preset.EnterableBuildings.Add(b);

        AddLoot(preset, "store_shelf", x + 2, y + 4, "furn_shelf", 0);
        AddLoot(preset, "store_shelf", x + 5, y + 4, "furn_shelf", 0);
        AddLoot(preset, "store_shelf", x + 2, y + 7, "furn_shelf", 180);
        AddLoot(preset, "store_shelf", x + 5, y + 6, "furn_shelf", 180);
        AddLoot(preset, "fridge", x + 10, y + 2, "furn_fridge", -90, "冷链冰柜");
        AddLoot(preset, "fridge", x + 10, y + 4, "furn_fridge", -90, "饮料冰柜");
        AddLoot(preset, "supply_crate", x + 9, y + 9, "loot_crate", 0, "后仓货箱");
    }

    internal static void BuildClinic(WorldPreset preset, string id, string name, int x, int y, string district = "")
    {
        const int w = 12, h = 11;
        var b = new EnterableBuildingDef
        {
            Id = id, Name = name, Theme = "clinic", District = district, X = x, Y = y, W = w, H = h, IndoorAmbushZombies = 2,
            Doors = [Pt(x + 4, y + h - 1), Pt(x + 5, y + h - 1), Pt(x, y + 7), Pt(x + 4, y)],
            SubRooms =
            [
                Sub("候诊大厅", "clinic", x + 1, y + 5, 6, 5),
                Sub("核心药房", "pharmacy", x + 1, y + 1, 6, 3),
                Sub("住院病房", "bedroom", x + 8, y + 1, 3, 9)
            ]
        };
        AddHLine(b, y + 4, x + 1, x + 6, gaps: [x + 3, x + 4]);
        AddVLine(b, x + 7, y + 1, y + h - 2, gaps: [y + 6, y + 7]);
        AddProp(b, x, y, w, h, x + 2, y + 8, "prop_couch_l", 90);
        AddProp(b, x, y, w, h, x + 2, y + 6, "prop_chair", 180);
        AddProp(b, x, y, w, h, x + 1, y + 5, "prop_plant", 0);
        AddProp(b, x, y, w, h, x + 4, y + 7, "prop_table", 0);
        AddProp(b, x, y, w, h, x + 4, y + 7, "prop_lamp_desk", 0);
        AddProp(b, x, y, w, h, x + 9, y + 2, "prop_bed_single", -90);
        AddProp(b, x, y, w, h, x + 9, y + 8, "prop_bed_single", -90);
        AddProp(b, x, y, w, h, x + 10, y + 9, "prop_toilet", -90);
        AddProp(b, x, y, w, h, x + 9, y + 9, "prop_bath_sink", 180);
        AddProp(b, x, y, w, h, x + 6, y + 9, "prop_plant", 0);
        preset.EnterableBuildings.Add(b);

        AddLoot(preset, "med_cabinet", x + 1, y + 1, "furn_med_cabinet", 0, "处方医药柜");
        AddLoot(preset, "med_cabinet", x + 3, y + 1, "furn_med_cabinet", 0, "抗生素药柜");
        AddLoot(preset, "med_cabinet", x + 5, y + 1, "furn_med_cabinet", 0, "急救物资柜");
        AddLoot(preset, "dresser", x + 10, y + 4, "furn_nightstand", -90, "病床柜");
        AddLoot(preset, "dresser", x + 10, y + 6, "furn_dresser", -90, "护士储物柜");
    }

    internal static void BuildPoliceStation(WorldPreset preset, string id, string name, int x, int y, string district = "")
    {
        const int w = 12, h = 11;
        var b = new EnterableBuildingDef
        {
            Id = id, Name = name, Theme = "police", District = district, X = x, Y = y, W = w, H = h, IndoorAmbushZombies = 3,
            Doors = [Pt(x + 6, y), Pt(x + 7, y), Pt(x + w - 1, y + 4), Pt(x + 4, y + h - 1)],
            SubRooms =
            [
                Sub("接警大厅", "police", x + 1, y + 1, 10, 4),
                Sub("警员办公区", "living", x + 6, y + 6, 5, 4),
                Sub("军械装备库", "hardware", x + 1, y + 6, 4, 4)
            ]
        };
        AddHLine(b, y + 5, x + 1, x + w - 2, gaps: [x + 3, x + 8]);
        AddVLine(b, x + 5, y + 6, y + h - 2, gaps: [y + 8]);
        AddProp(b, x, y, w, h, x + 1, y + 1, "prop_plant", 0);
        AddProp(b, x, y, w, h, x + 3, y + 2, "prop_table", 0);
        AddProp(b, x, y, w, h, x + 2, y + 2, "prop_chair", 90);
        AddProp(b, x, y, w, h, x + 9, y + 3, "prop_couch", -90);
        AddProp(b, x, y, w, h, x + 8, y + 8, "prop_table", 0);
        AddProp(b, x, y, w, h, x + 8, y + 9, "prop_chair", 180);
        AddProp(b, x, y, w, h, x + 8, y + 8, "prop_lamp_desk", 0);
        preset.EnterableBuildings.Add(b);

        AddLoot(preset, "gun_locker", x + 1, y + 9, "furn_tool_cabinet", 180, "警用弹药柜");
        AddLoot(preset, "gun_locker", x + 3, y + 9, "furn_wardrobe", 180, "防暴装备柜");
        AddLoot(preset, "gun_locker", x + 1, y + 7, "furn_tool_cabinet", 90, "战术武器柜");
        AddLoot(preset, "dresser", x + 10, y + 7, "furn_dresser", -90, "档案抽屉柜");
    }

    internal static void BuildHardwareWarehouse(WorldPreset preset, string id, string name, int x, int y, string district = "")
    {
        const int w = 12, h = 11;
        var b = new EnterableBuildingDef
        {
            Id = id, Name = name, Theme = "hardware", District = district, X = x, Y = y, W = w, H = h, IndoorAmbushZombies = 2,
            Doors = [Pt(x + 4, y), Pt(x + 5, y), Pt(x, y + 4), Pt(x + 8, y + h - 1)],
            SubRooms =
            [
                Sub("汽修车间", "hardware", x + 1, y + 1, 6, 9),
                Sub("五金零件库", "mart", x + 8, y + 1, 3, 5),
                Sub("值班办公室", "living", x + 8, y + 7, 3, 3)
            ]
        };
        AddVLine(b, x + 7, y + 1, y + h - 2, gaps: [y + 3, y + 8]);
        AddHLine(b, y + 6, x + 8, x + w - 2, gaps: [x + 9]);
        AddProp(b, x, y, w, h, x + 3, y + 2, "prop_table", 0);
        AddProp(b, x, y, w, h, x + 1, y + 2, "prop_lamp_floor", 0);
        AddProp(b, x, y, w, h, x + 3, y + 5, "prop_table", 0);
        AddProp(b, x, y, w, h, x + 3, y + 6, "prop_chair", 180);
        AddProp(b, x, y, w, h, x + 10, y + 8, "prop_lamp_floor", 0);
        preset.EnterableBuildings.Add(b);

        AddLoot(preset, "tool_cabinet", x + 1, y + 9, "furn_tool_cabinet", 180, "重型工具柜");
        AddLoot(preset, "tool_cabinet", x + 4, y + 9, "furn_tool_cabinet", 180, "汽修工具柜");
        AddLoot(preset, "store_shelf", x + 10, y + 2, "furn_bookshelf", -90, "五金零件架");
        AddLoot(preset, "store_shelf", x + 10, y + 4, "furn_shelf", -90, "工业建材架");
        AddLoot(preset, "electronics_cache", x + 9, y + 9, "loot_crate", 0, "值班室电子箱");
    }

    internal static void BuildMultiRoomHouse(WorldPreset preset, string id, string name, int x, int y, int w, int h, bool doorSouth, bool mirror, string district = "")
    {
        var splitX = x + w / 2;
        var splitY = y + h / 2;
        var doorYFront = doorSouth ? y + h - 1 : y;
        var doorYBack = doorSouth ? y : y + h - 1;
        var frontDoorX = mirror ? x + w - 3 : x + 2;
        var backDoorX = mirror ? x + 2 : x + w - 3;

        var b = new EnterableBuildingDef
        {
            Id = id, Name = name, Theme = "apartment", District = district, X = x, Y = y, W = w, H = h, IndoorAmbushZombies = 2,
            Doors = [Pt(frontDoorX, doorYFront), Pt(backDoorX, doorYBack)],
            SubRooms =
            [
                Sub("主卧", "bedroom", x + 1, y + 1, splitX - x - 1, splitY - y - 1),
                Sub("次卧", "bedroom", splitX + 1, y + 1, x + w - splitX - 2, splitY - y - 1),
                Sub("客厅", "living", x + 1, splitY + 1, splitX - x - 1, y + h - splitY - 2),
                Sub("厨卫", "kitchen", splitX + 1, splitY + 1, x + w - splitX - 2, y + h - splitY - 2)
            ]
        };

        // Cross-shaped interior walls with doorways connecting every adjacent room (never dead-end!)
        AddVLine(b, splitX, y + 1, y + h - 2, gaps: [y + 2, y + h - 3]);
        AddHLine(b, splitY, x + 1, x + w - 2, gaps: [x + 2, x + w - 3]);

        // Decorative furniture per room (king bed shifted slightly to leave a clean aisle next to wardrobe)
        AddProp(b, x, y, w, h, x + 2.65f, y + 2.35f, "prop_bed_king", 0);
        AddProp(b, x, y, w, h, x + w - 3, y + 2, "prop_bed_single", 0);
        AddProp(b, x, y, w, h, x + w - 3, y + 3, "prop_carpet_2", 0);
        AddProp(b, x, y, w, h, splitX + 1, y + 1, "prop_plant", 0);
        AddProp(b, x, y, w, h, x + 3, y + h - 3, "prop_carpet_1", 0);
        AddProp(b, x, y, w, h, x + 2, y + h - 3, "prop_couch", 90);
        AddProp(b, x, y, w, h, x + 3.85f, y + h - 3.0f, "prop_table", 0);
        AddProp(b, x, y, w, h, x + 4.65f, y + h - 3.0f, "prop_chair", -90);
        AddProp(b, x, y, w, h, x + 1, y + h - 2, "prop_lamp_floor", 0);
        AddProp(b, x, y, w, h, splitX + 1, y + h - 2, "prop_toilet", 90);
        AddProp(b, x, y, w, h, splitX + 1, y + h - 3, "prop_bath_sink", 90);
        AddProp(b, x, y, w, h, x + w - 2, y + h - 3, "prop_oven", -90);
        AddProp(b, x, y, w, h, x + w - 3, y + h - 2, "prop_sink", 180);
        AddProp(b, x, y, w, h, x + w - 2, y + h - 2, "prop_washer", 180);
        preset.EnterableBuildings.Add(b);

        // Searchable containers inside the 4 rooms
        AddLoot(preset, "wardrobe", x + 1, y + 1, "furn_wardrobe", 0, "主卧大衣柜");
        AddLoot(preset, "dresser", x + 4, y + 1, "furn_nightstand", 0, "床头抽屉");
        AddLoot(preset, "dresser", x + w - 2, y + 1, "furn_dresser", 0, "次卧衣橱");
        AddLoot(preset, "fridge", x + w - 2, y + h - 4, "furn_fridge", -90, "家用冰箱");
        if ((x + y) % 2 == 0)
            AddLoot(preset, "med_cabinet", x + 4, y + h - 2, "furn_med_cabinet", 180, "家庭药箱柜");
    }

    private static GridPosDto Pt(int x, int y) => new() { X = x, Y = y };

    private static SubRoomDef Sub(string name, string theme, int x, int y, int w, int h) =>
        new() { Name = name, Theme = theme, X = x, Y = y, W = w, H = h };

    private static void AddVLine(EnterableBuildingDef b, int gx, int y0, int y1, int[] gaps)
    {
        for (var y = y0; y <= y1; y++)
            if (!gaps.Contains(y)) b.InteriorWalls.Add(Pt(gx, y));
    }

    private static void AddHLine(EnterableBuildingDef b, int gy, int x0, int x1, int[] gaps)
    {
        for (var x = x0; x <= x1; x++)
            if (!gaps.Contains(x)) b.InteriorWalls.Add(Pt(x, gy));
    }

    private static void AddProp(EnterableBuildingDef b, int bx, int by, int bw, int bh, float gx, float gy, string assetId, float yaw)
    {
        var cx = bx + (bw - 1) * 0.5f;
        var cy = by + (bh - 1) * 0.5f;
        b.Props.Add(new RoomPropDef { AssetId = assetId, OffsetX = (gx - cx) * 1.5f, OffsetY = (gy - cy) * 1.5f, YawDeg = yaw });
    }

    private static void AddLoot(WorldPreset preset, string tableId, int gx, int gy, string assetId, float yaw, string? displayName = null)
    {
        preset.LootSpawns.Add(new LootSpawnDef { TableId = tableId, X = gx, Y = gy, AssetId = assetId, YawDeg = yaw, DisplayName = displayName });
    }
}
