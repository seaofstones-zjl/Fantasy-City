using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.Combat;

public sealed class FireZoneState
{
    public int Id { get; }
    public Vec2 Center { get; }
    public float Radius { get; } = 2.8f;
    public float TimeRemaining { get; set; }
    public float Dps { get; } = 28f;

    public FireZoneState(int id, Vec2 center, float duration = 7.0f)
    {
        Id = id;
        Center = center;
        TimeRemaining = duration;
    }
}

public sealed class DecoyBeaconState
{
    public int Id { get; }
    public Vec2 Center { get; }
    public float AttractRadius { get; } = 12.0f;
    public float TimeRemaining { get; set; }

    public DecoyBeaconState(int id, Vec2 center, float duration = 6.5f)
    {
        Id = id;
        Center = center;
        TimeRemaining = duration;
    }
}

public sealed class AcidZoneState
{
    public int Id { get; }
    public Vec2 Center { get; }
    public float Radius { get; } = 2.2f;
    public float TimeRemaining { get; set; }
    public float PlayerDps { get; } = 14f;
    public float BuildingDps { get; } = 22f;

    public AcidZoneState(int id, Vec2 center, float duration = 6.0f)
    {
        Id = id;
        Center = center;
        TimeRemaining = duration;
    }
}

public sealed class TacticalHazardSystem
{
    private readonly List<FireZoneState> _fireZones = [];
    private readonly List<DecoyBeaconState> _decoys = [];
    private readonly List<AcidZoneState> _acidZones = [];
    private int _nextId = 1;
    private float _dotTickTimer;
    private float _acidTickTimer;

    public IReadOnlyList<FireZoneState> FireZones => _fireZones;
    public IReadOnlyList<DecoyBeaconState> Decoys => _decoys;
    public IReadOnlyList<AcidZoneState> AcidZones => _acidZones;

    public void SpawnMolotov(Vec2 position) => _fireZones.Add(new FireZoneState(_nextId++, position));
    public void SpawnDecoy(Vec2 position) => _decoys.Add(new DecoyBeaconState(_nextId++, position));
    public void SpawnAcidPool(Vec2 position) => _acidZones.Add(new AcidZoneState(_nextId++, position));

    public void Clear()
    {
        _fireZones.Clear();
        _decoys.Clear();
        _acidZones.Clear();
        _dotTickTimer = 0f;
        _acidTickTimer = 0f;
    }

    public Vec2? FindNearestDecoy(Vec2 position, string zombieTypeId)
    {
        if (zombieTypeId is not ("walker" or "runner")) return null;
        Vec2? best = null;
        var bestDistSq = float.MaxValue;
        foreach (var d in _decoys)
        {
            var distSq = Vec2.DistanceSquared(position, d.Center);
            if (distSq <= d.AttractRadius * d.AttractRadius && distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = d.Center;
            }
        }
        return best;
    }

    public void Tick(
        float dt,
        List<ZombieState> zombies,
        Action<ZombieHitEvent>? onHit,
        Action<ZombieKilledEvent>? onKilled)
    {
        for (var i = _fireZones.Count - 1; i >= 0; i--)
        {
            _fireZones[i].TimeRemaining -= dt;
            if (_fireZones[i].TimeRemaining <= 0f) _fireZones.RemoveAt(i);
        }

        for (var i = _decoys.Count - 1; i >= 0; i--)
        {
            _decoys[i].TimeRemaining -= dt;
            if (_decoys[i].TimeRemaining <= 0f) _decoys.RemoveAt(i);
        }

        _dotTickTimer += dt;
        if (_dotTickTimer < 0.25f) return;
        var step = _dotTickTimer;
        _dotTickTimer = 0f;

        foreach (var z in zombies)
        {
            if (z.IsDead) continue;

            var fireDps = 0f;
            foreach (var f in _fireZones)
            {
                if (Vec2.DistanceSquared(z.Position, f.Center) <= f.Radius * f.Radius)
                {
                    fireDps = System.Math.Max(fireDps, f.Dps);
                    z.ApplyBurn(1.2f, f.Dps * 0.5f);
                }
            }

            var totalDps = fireDps > 0f ? fireDps : (z.IsBurning ? z.BurnDps : 0f);
            if (totalDps <= 0f) continue;

            var dmg = totalDps * step;
            z.ApplyDotDamage(dmg);
            onHit?.Invoke(new ZombieHitEvent(z.Id, "fire", z.Position, Vec2.Zero, dmg, z.Hp, IsCritical: false));
            if (z.IsDead) onKilled?.Invoke(new ZombieKilledEvent(z.Id, "fire", z.Position));
        }
    }

    public void TickAcidZones(
        float dt,
        WorldGrid world,
        PlayerState player,
        ShelterSystem shelter,
        bool isGameOver,
        Action<PlayerDamagedEvent>? onPlayerDamaged,
        Action<BuildingDamagedEvent>? onBuildingDamaged)
    {
        for (var i = _acidZones.Count - 1; i >= 0; i--)
        {
            _acidZones[i].TimeRemaining -= dt;
            if (_acidZones[i].TimeRemaining <= 0f) _acidZones.RemoveAt(i);
        }

        _acidTickTimer += dt;
        if (_acidTickTimer < 0.25f) return;
        var step = _acidTickTimer;
        _acidTickTimer = 0f;
        if (isGameOver || _acidZones.Count == 0) return;

        var playerAcidDps = 0f;
        foreach (var a in _acidZones)
        {
            if (Vec2.DistanceSquared(player.Position, a.Center) <= a.Radius * a.Radius)
                playerAcidDps = System.Math.Max(playerAcidDps, a.PlayerDps);
        }
        if (playerAcidDps > 0f && !player.IsInvulnerable && !player.IsDead)
        {
            var dmg = playerAcidDps * step;
            player.ApplyDamage(dmg, triggerFlash: false);
            onPlayerDamaged?.Invoke(new PlayerDamagedEvent(dmg, player.Hp, -1));
        }

        foreach (var b in shelter.Buildings)
        {
            if (b.IsDestroyed) continue;
            var pos = world.GridToWorldCenter(b.GridPos);
            var bDps = 0f;
            foreach (var a in _acidZones)
            {
                var r = a.Radius + 0.75f;
                if (Vec2.DistanceSquared(pos, a.Center) <= r * r)
                    bDps = System.Math.Max(bDps, a.BuildingDps);
            }
            if (bDps <= 0f) continue;
            var dmg = bDps * step;
            b.ApplyDamage(dmg, triggerFlash: false);
            onBuildingDamaged?.Invoke(new BuildingDamagedEvent(b.Id, pos, dmg, b.Hp));
        }
    }
}
