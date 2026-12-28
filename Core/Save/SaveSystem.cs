using System.Text.Json;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Npc;

namespace RainyNightDefense.Core.Save;

public sealed class SaveSnapshot
{
    public int Version { get; set; } = 3;
    public string WorldPresetId { get; set; } = string.Empty;
    public int DayNumber { get; set; } = 1;
    public DayPhase Phase { get; set; } = DayPhase.DayPrep;
    public float DayTimeRemaining { get; set; } = 180f;
    public int NightZombiesToSpawn { get; set; }
    public int KillCount { get; set; }
    public float PlayerX { get; set; }
    public float PlayerZ { get; set; }
    public float PlayerHp { get; set; } = 100f;
    public int ActiveWeaponIndex { get; set; }
    public int Scrap { get; set; }
    public int Parts { get; set; }
    public int Electronics { get; set; }
    public int ReserveAmmo { get; set; }
    public int Medkits { get; set; }
    public int Molotovs { get; set; }
    public int Decoys { get; set; }
    public int Antibiotics { get; set; } = 2;
    public List<SavedWeaponState> Weapons { get; set; } = [];
    public List<SavedBuildingState> Buildings { get; set; } = [];
    public List<SavedLootState> LootContainers { get; set; } = [];
    public List<SavedSurvivorState> Survivors { get; set; } = [];
    public SavedDistressState? ActiveDistress { get; set; }
}

public sealed class SavedWeaponState
{
    public string WeaponId { get; set; } = string.Empty;
    public int AmmoInMagazine { get; set; }
    public int DamageLevel { get; set; }
    public int FireRateLevel { get; set; }
    public int MagazineLevel { get; set; }
    public bool HasArmorPiercing { get; set; }
    public bool HasIncendiary { get; set; }
    public bool HasConcussive { get; set; }
}

public sealed class SavedBuildingState
{
    public string BuildingId { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
    public float Hp { get; set; }
}

public sealed class SavedLootState
{
    public int Id { get; set; }
    public bool IsLooted { get; set; }
}

public sealed class SavedSurvivorState
{
    public int Id { get; set; }
    public SurvivorStatus Status { get; set; }
    public NpcJob Job { get; set; }
    public float X { get; set; }
    public float Z { get; set; }
    public float Hp { get; set; }
    public float Infection { get; set; }
    public bool TurnedSpawned { get; set; }
}

public sealed class SavedDistressState
{
    public int SurvivorId { get; set; }
    public float X { get; set; }
    public float Z { get; set; }
    public float TimeRemaining { get; set; }
    public float MaxDuration { get; set; }
}

public static class SaveSystem
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string Serialize(GameSimulation sim)
    {
        var s = new SaveSnapshot
        {
            WorldPresetId = sim.World.PresetId,
            DayNumber = sim.Director.DayNumber,
            Phase = sim.Director.Phase,
            DayTimeRemaining = sim.Director.DayTimeRemaining,
            NightZombiesToSpawn = sim.Director.NightZombiesToSpawn,
            KillCount = sim.KillCount,
            PlayerX = sim.Player.Position.X,
            PlayerZ = sim.Player.Position.Z,
            PlayerHp = sim.Player.Hp,
            ActiveWeaponIndex = sim.Player.ActiveWeaponIndex,
            Scrap = sim.Inventory.Scrap,
            Parts = sim.Inventory.Parts,
            Electronics = sim.Inventory.Electronics,
            ReserveAmmo = sim.Inventory.ReserveAmmo,
            Medkits = sim.Inventory.Medkits,
            Molotovs = sim.Inventory.Molotovs,
            Decoys = sim.Inventory.Decoys,
            Antibiotics = sim.Inventory.Antibiotics
        };

        foreach (var w in sim.Weapons)
        {
            s.Weapons.Add(new SavedWeaponState
            {
                WeaponId = w.Config.Id,
                AmmoInMagazine = w.AmmoInMagazine,
                DamageLevel = w.Upgrades.DamageLevel,
                FireRateLevel = w.Upgrades.FireRateLevel,
                MagazineLevel = w.Upgrades.MagazineLevel,
                HasArmorPiercing = w.Upgrades.HasArmorPiercing,
                HasIncendiary = w.Upgrades.HasIncendiary,
                HasConcussive = w.Upgrades.HasConcussive
            });
        }

        foreach (var b in sim.Shelter.Buildings)
            s.Buildings.Add(new SavedBuildingState { BuildingId = b.Config.Id, X = b.GridPos.X, Y = b.GridPos.Y, Hp = b.Hp });

        foreach (var l in sim.LootContainers)
            s.LootContainers.Add(new SavedLootState { Id = l.Id, IsLooted = l.IsLooted });

        foreach (var npc in sim.Survivors.All)
        {
            s.Survivors.Add(new SavedSurvivorState
            {
                Id = npc.Id, Status = npc.Status, Job = npc.Job,
                X = npc.Position.X, Z = npc.Position.Z,
                Hp = npc.Hp, Infection = npc.Infection, TurnedSpawned = npc.TurnedSpawned
            });
        }

        if (sim.Survivors.ActiveDistress is { IsActive: true } d)
        {
            s.ActiveDistress = new SavedDistressState
            {
                SurvivorId = d.SurvivorId, X = d.WorldPos.X, Z = d.WorldPos.Z,
                TimeRemaining = d.TimeRemaining, MaxDuration = d.MaxDuration
            };
        }

        return JsonSerializer.Serialize(s, JsonOptions);
    }

    public static void Restore(GameSimulation sim, string json)
    {
        var snap = JsonSerializer.Deserialize<SaveSnapshot>(json)
            ?? throw new InvalidDataException("Invalid save snapshot JSON.");
        sim.RestoreFromSnapshot(snap);
    }
}
