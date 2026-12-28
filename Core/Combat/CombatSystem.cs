using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.Combat;

public sealed class CombatSystem
{
    public const float MuzzleVisualOffset = 0.65f;
    public const float RayOriginOffset = 0.18f;
    private readonly Random _rng;

    public CombatSystem(Random? rng = null)
    {
        _rng = rng ?? new Random();
    }

    public ShotFiredEvent? TryFire(
        PlayerState player,
        WeaponState weapon,
        Vec2 aimDirection,
        WorldGrid grid,
        ShelterSystem? shelter,
        List<ZombieState> zombies,
        Action<ZombieHitEvent>? onZombieHit,
        Action<ZombieKilledEvent>? onZombieKilled)
    {
        if (player.IsDead || !weapon.ConsumeShot()) return null;

        var forward = aimDirection.LengthSquared > 1e-6f ? aimDirection.Normalized() : Vec2.FromAngle(player.AimAngle);
        var rayOrigin = player.Position + forward * RayOriginOffset;
        var muzzleVisualOrigin = player.Position + forward * MuzzleVisualOffset;
        var config = weapon.Config;
        var spreadDeg = player.IsAimingFocused ? config.AdsSpreadDeg : config.SpreadDeg;
        var spreadRad = spreadDeg * (MathF.PI / 180f);
        var damageScale = weapon.EffectiveDamage / System.Math.Max(0.01f, config.Damage);
        var maxHitsPerPellet = 1 + weapon.EffectivePierceCount;
        var pelletEnds = new List<Vec2>(config.Pellets);

        for (var i = 0; i < config.Pellets; i++)
        {
            var angleOffset = ComputePelletOffset(i, config.Pellets, spreadRad);
            var rayDir = forward.Rotated(angleOffset);
            var endPoint = FireSinglePellet(
                rayOrigin, rayDir, weapon, damageScale, maxHitsPerPellet,
                grid, shelter, zombies, onZombieHit, onZombieKilled);
            pelletEnds.Add(endPoint);
        }

        return new ShotFiredEvent(config.Id, muzzleVisualOrigin, config.MuzzleHeight, pelletEnds);
    }

    private float ComputePelletOffset(int index, int totalPellets, float spreadRad)
    {
        if (totalPellets <= 1) return ((float)_rng.NextDouble() - 0.5f) * spreadRad;
        var t = (index / (float)(totalPellets - 1)) - 0.5f;
        var jitter = ((float)_rng.NextDouble() - 0.5f) * (spreadRad * 0.14f);
        return t * spreadRad + jitter;
    }

    private Vec2 FireSinglePellet(
        Vec2 origin,
        Vec2 dir,
        WeaponState weapon,
        float damageScale,
        int maxHits,
        WorldGrid grid,
        ShelterSystem? shelter,
        List<ZombieState> zombies,
        Action<ZombieHitEvent>? onZombieHit,
        Action<ZombieKilledEvent>? onZombieKilled)
    {
        var config = weapon.Config;
        grid.RaycastBlocked(origin, dir, config.Range, out var wallDist);

        var hits = new List<(ZombieState Zombie, float Dist)>();
        foreach (var zombie in zombies)
        {
            if (zombie.IsDead) continue;
            if (TryIntersectRayCircle(origin, dir, zombie.Position, zombie.Radius + 0.10f, wallDist, out var hitDist))
            {
                hits.Add((zombie, hitDist));
            }
        }

        hits.Sort((a, b) => a.Dist.CompareTo(b.Dist));
        var hitCount = System.Math.Min(maxHits, hits.Count);
        var knockbackMag = weapon.EffectiveKnockback;

        for (var i = 0; i < hitCount; i++)
        {
            var (z, dist) = hits[i];
            var damage = config.ComputeDamageAtDistance(dist) * damageScale;
            var critBonus = shelter?.GetLightCritBonus(grid, z.Position) ?? 0f;
            var isCrit = critBonus > 0f && _rng.NextDouble() < critBonus;
            if (isCrit) damage *= 1.5f;

            var knockImpulse = dir * knockbackMag;
            z.ApplyHit(damage, knockImpulse);
            if (weapon.Upgrades.HasIncendiary) z.ApplyBurn(3.0f, 12.0f);

            z.Position = grid.ResolveCircleMovement(
                z.Position,
                z.Position + dir * MathF.Min(0.55f, knockbackMag * 0.09f),
                z.Radius,
                isPlayer: false);

            onZombieHit?.Invoke(new ZombieHitEvent(z.Id, config.Id, origin + dir * dist, knockImpulse, damage, z.Hp, isCrit));
            if (z.IsDead) onZombieKilled?.Invoke(new ZombieKilledEvent(z.Id, config.Id, z.Position));
        }

        var visualDist = hitCount > 0 && hitCount == maxHits ? hits[hitCount - 1].Dist : wallDist;
        return origin + dir * visualDist;
    }

    public static bool TryIntersectRayCircle(
        Vec2 origin, Vec2 unitDir, Vec2 center, float radius, float maxDistance, out float hitDistance)
    {
        var toCenter = center - origin;
        var proj = Vec2.Dot(toCenter, unitDir);
        if (proj < 0f)
        {
            if (toCenter.LengthSquared <= radius * radius) { hitDistance = 0f; return true; }
            hitDistance = maxDistance;
            return false;
        }

        var perpSq = toCenter.LengthSquared - proj * proj;
        var radiusSq = radius * radius;
        if (perpSq > radiusSq) { hitDistance = maxDistance; return false; }

        var offset = MathF.Sqrt(MathF.Max(0f, radiusSq - perpSq));
        var dist = MathF.Max(0f, proj - offset);
        if (dist <= maxDistance) { hitDistance = dist; return true; }
        hitDistance = maxDistance;
        return false;
    }
}
