using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.World;

public sealed class ShelterSystem
{
    private readonly List<BuildingState> _buildings = [];
    private int _nextBuildingId = 1;
    private bool _hasGenerator;

    public BuildingCatalog Catalog { get; }
    public IReadOnlyList<BuildingState> Buildings => _buildings;
    public BuildingState? GeneratorBuilding => _buildings.FirstOrDefault(b => b.Config.ProvidesPower);
    public BuildingState? CoreBuilding => GeneratorBuilding;
    public BuildingState? WorkbenchBuilding => _buildings.FirstOrDefault(b => b.Config.Id == "workbench");
    public bool IsBasePowered => !_hasGenerator || (GeneratorBuilding is { IsDestroyed: false });
    public bool IsGeneratorDestroyed => _hasGenerator && GeneratorBuilding is not { IsDestroyed: false };

    public ShelterSystem(BuildingCatalog catalog)
    {
        Catalog = catalog;
    }

    public void Clear(WorldGrid grid)
    {
        _buildings.Clear();
        _nextBuildingId = 1;
        _hasGenerator = false;
        grid.ClearAllBuildings();
    }

    public BuildingState? PlaceFreeBuilding(WorldGrid grid, string buildingId, GridPos pos, float? initialHp = null)
    {
        if (!grid.InBounds(pos.X, pos.Y) || grid.IsTerrainSolid(pos.X, pos.Y) || grid.GetBuildingAt(pos.X, pos.Y) is not null)
            return null;
        var cfg = Catalog.GetById(buildingId);
        var state = new BuildingState(_nextBuildingId++, cfg, pos, initialHp);
        if (cfg.ProvidesPower) _hasGenerator = true;
        _buildings.Add(state);
        grid.SetBuildingAt(pos.X, pos.Y, state);
        return state;
    }

    public bool CanPlaceAt(WorldGrid grid, PlayerState player, InventoryState inventory, string buildingId, GridPos pos, out string reason)
    {
        if (!grid.InBounds(pos.X, pos.Y) || grid.IsTerrainSolid(pos.X, pos.Y)) { reason = "地形不可建造"; return false; }
        if (grid.GetBuildingAt(pos.X, pos.Y) is not null) { reason = "该格已有建筑"; return false; }

        var config = Catalog.GetById(buildingId);
        if (!config.Buildable) { reason = "该设施不可手动建造"; return false; }

        var center = grid.GridToWorldCenter(pos);
        if (config.BlocksMovement && Vec2.Distance(player.Position, center) < player.Radius + grid.CellSize * 0.45f)
        {
            reason = "不能建在角色脚下";
            return false;
        }

        if (!inventory.CanAfford(config.Cost))
        {
            reason = $"材料不足：废金属{config.Cost.Scrap}/零件{config.Cost.Parts}/电子{config.Cost.Electronics}";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    public BuildingState? TryBuild(WorldGrid grid, PlayerState player, InventoryState inventory, string buildingId, GridPos pos, out string message)
    {
        if (!CanPlaceAt(grid, player, inventory, buildingId, pos, out var reason)) { message = reason; return null; }
        var config = Catalog.GetById(buildingId);
        inventory.TrySpend(config.Cost);
        var built = PlaceFreeBuilding(grid, buildingId, pos);
        message = $"已建造 {config.Name}";
        return built;
    }

    public bool TryDemolish(WorldGrid grid, InventoryState inventory, GridPos pos, out string message)
    {
        var b = grid.GetBuildingAt(pos.X, pos.Y);
        if (b is null || !b.Config.Buildable) { message = "无法拆除该建筑"; return false; }
        inventory.Scrap += b.Config.Cost.Scrap / 2;
        inventory.Parts += b.Config.Cost.Parts / 2;
        inventory.Electronics += b.Config.Cost.Electronics / 2;
        _buildings.Remove(b);
        grid.SetBuildingAt(pos.X, pos.Y, null);
        message = $"已拆除 {b.Config.Name}（返还一半材料）";
        return true;
    }

    public bool TryRepairNearest(WorldGrid grid, Vec2 playerPos, InventoryState inventory, out string message)
    {
        BuildingState? target = null;
        var bestDist = 3.2f;
        foreach (var b in _buildings)
        {
            if (b.IsDestroyed || b.Hp >= b.MaxHp - 0.1f) continue;
            var d = Vec2.Distance(playerPos, grid.GridToWorldCenter(b.GridPos));
            if (d < bestDist) { bestDist = d; target = b; }
        }

        if (target is null) { message = "附近没有需要维修的建筑"; return false; }
        if (!inventory.TrySpend(3, 0, 0)) { message = "维修需要 3 废金属"; return false; }
        target.Repair(90f);
        message = $"已维修 {target.Config.Name} ({target.Hp:F0}/{target.MaxHp:F0})";
        return true;
    }

    public float GetLightCritBonus(WorldGrid grid, Vec2 worldPos)
    {
        if (!IsBasePowered) return 0f;
        var bonus = 0f;
        foreach (var b in _buildings)
        {
            if (b.IsDestroyed || b.Config.CritBonusInLight <= 0f) continue;
            var center = grid.GridToWorldCenter(b.GridPos);
            if (Vec2.DistanceSquared(center, worldPos) <= b.Config.LightRadius * b.Config.LightRadius)
                bonus = System.Math.Max(bonus, b.Config.CritBonusInLight);
        }
        return bonus;
    }

    public void TickTurretsAndCleanup(
        float dt, WorldGrid grid, List<ZombieState> zombies,
        Action<ShotFiredEvent>? onShot, Action<ZombieHitEvent>? onHit,
        Action<ZombieKilledEvent>? onKilled, Action<BuildingState>? onBuildingDestroyed)
    {
        var powered = IsBasePowered;
        for (var i = _buildings.Count - 1; i >= 0; i--)
        {
            var b = _buildings[i];
            if (b.IsDestroyed)
            {
                grid.SetBuildingAt(b.GridPos.X, b.GridPos.Y, null);
                _buildings.RemoveAt(i);
                onBuildingDestroyed?.Invoke(b);
                continue;
            }

            b.TickTimers(dt);
            if (!b.Config.IsTurret || b.FireCooldown > 0f) continue;
            if (b.Config.RequiresPower && !powered) continue;

            var origin = grid.GridToWorldCenter(b.GridPos);
            ZombieState? best = null;
            var bestDist = b.Config.FireRange;
            foreach (var z in zombies)
            {
                if (z.IsDead) continue;
                var dist = Vec2.Distance(origin, z.Position);
                if (dist > bestDist) continue;
                if (grid.RaycastBlocked(origin, (z.Position - origin).Normalized(), dist, out _)) continue;
                bestDist = dist;
                best = z;
            }
            if (best is null) continue;

            var aim = (best.Position - origin).Normalized();
            b.FacingAngle = aim.ToAngle();
            b.FireCooldown = 1f / System.Math.Max(0.2f, b.Config.FireRate);
            best.ApplyHit(b.Config.Damage, aim * 0.7f);
            onShot?.Invoke(new ShotFiredEvent("sentry_turret", origin + aim * 0.45f, 1.15f, [best.Position]));
            onHit?.Invoke(new ZombieHitEvent(best.Id, "sentry_turret", best.Position, aim * 0.7f, b.Config.Damage, best.Hp));
            if (best.IsDead) onKilled?.Invoke(new ZombieKilledEvent(best.Id, "sentry_turret", best.Position));
        }
    }
}
