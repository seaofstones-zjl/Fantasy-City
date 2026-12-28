namespace RainyNightDefense.Core.World;

public sealed class InventoryState
{
    public int Scrap { get; set; } = 60;
    public int Parts { get; set; } = 18;
    public int Electronics { get; set; } = 10;
    public int ReserveAmmo { get; set; } = 150;
    public int Medkits { get; set; } = 2;
    public int Molotovs { get; set; } = 2;
    public int Decoys { get; set; } = 2;
    public int Antibiotics { get; set; } = 2;

    public bool CanAfford(int scrap, int parts, int electronics = 0) =>
        Scrap >= scrap && Parts >= parts && Electronics >= electronics;

    public bool CanAfford(ResourceCost cost) => CanAfford(cost.Scrap, cost.Parts, cost.Electronics);

    public bool TrySpend(int scrap, int parts, int electronics = 0)
    {
        if (!CanAfford(scrap, parts, electronics)) return false;
        Scrap -= scrap;
        Parts -= parts;
        Electronics -= electronics;
        return true;
    }

    public bool TrySpend(ResourceCost cost) => TrySpend(cost.Scrap, cost.Parts, cost.Electronics);

    public void AddReward(LootReward reward)
    {
        Scrap += reward.Scrap;
        Parts += reward.Parts;
        Electronics += reward.Electronics;
        ReserveAmmo += reward.Ammo;
        Medkits += reward.Medkits;
        Molotovs += reward.Molotovs;
        Decoys += reward.Decoys;
        Antibiotics += reward.Antibiotics;
    }

    public int ConsumeAmmo(int needed)
    {
        var taken = System.Math.Clamp(needed, 0, ReserveAmmo);
        ReserveAmmo -= taken;
        return taken;
    }

    public void ResetDefaults()
    {
        Scrap = 60;
        Parts = 18;
        Electronics = 10;
        ReserveAmmo = 150;
        Medkits = 2;
        Molotovs = 2;
        Decoys = 2;
        Antibiotics = 2;
    }
}
