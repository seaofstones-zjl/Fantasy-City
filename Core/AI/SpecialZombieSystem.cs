using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.AI;

public static class SpecialZombieSystem
{
    public const float ScreamerTriggerRange = 18.0f;
    public const float ScreamerCooldownSeconds = 11.0f;
    public const float SpitterRange = 14.0f;
    public const float SpitterCooldownSeconds = 5.2f;

    public static void Tick(
        List<ZombieState> zombies,
        WorldGrid world,
        PlayerState player,
        ShelterSystem shelter,
        TacticalHazardSystem hazards,
        bool isGameOver,
        Func<Vec2, string, bool> trySummonZombie,
        Action<Vec2>? onScream,
        Action<Vec2, Vec2>? onAcidSpit,
        Action<string>? onToast)
    {
        if (isGameOver) return;

        for (var i = 0; i < zombies.Count; i++)
        {
            var z = zombies[i];
            if (z.IsDead || z.SpecialCooldown > 0f) continue;

            if (string.Equals(z.TypeId, "screamer", StringComparison.OrdinalIgnoreCase))
            {
                var distToBase = Vec2.Distance(z.Position, world.BaseCenterWorld);
                var distToPlayer = Vec2.Distance(z.Position, player.Position);
                if (distToBase <= ScreamerTriggerRange || distToPlayer <= ScreamerTriggerRange)
                {
                    z.SpecialCooldown = ScreamerCooldownSeconds;
                    var summoned = 0;
                    for (var k = 0; k < 2; k++)
                    {
                        var angle = k * MathF.PI + z.Id * 0.7f;
                        var pos = z.Position + new Vec2(MathF.Cos(angle) * 2.1f, MathF.Sin(angle) * 2.1f);
                        if (trySummonZombie(pos, "runner")) summoned++;
                    }
                    onScream?.Invoke(z.Position);
                    if (summoned > 0) onToast?.Invoke($"🔊 尖啸者发出嘶吼！召唤 {summoned} 只跑尸增援！");
                }
            }
            else if (string.Equals(z.TypeId, "spitter", StringComparison.OrdinalIgnoreCase))
            {
                var targetPos = FindAcidTarget(z.Position, world, player, shelter);
                if (!targetPos.HasValue) continue;
                z.SpecialCooldown = SpitterCooldownSeconds;
                hazards.SpawnAcidPool(targetPos.Value);
                onAcidSpit?.Invoke(z.Position, targetPos.Value);
            }
        }
    }

    public static Vec2? FindPriorityUtilityTarget(ZombieState z, WorldGrid world, ShelterSystem shelter, int dayNumber, bool isBloodMoon)
    {
        if (dayNumber < 12 && !isBloodMoon) return null;
        if (z.TypeId != "breacher" && !z.IsEliteTurned) return null;

        Vec2? best = null;
        var bestDistSq = 11.0f * 11.0f;
        foreach (var b in shelter.Buildings)
        {
            if (b.IsDestroyed) continue;
            if (b.Config.Id is not ("searchlight" or "generator_core")) continue;
            var pos = world.GridToWorldCenter(b.GridPos);
            var dSq = Vec2.DistanceSquared(z.Position, pos);
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = pos;
            }
        }
        return best;
    }

    public static Vec2? FindAcidTarget(Vec2 origin, WorldGrid world, PlayerState player, ShelterSystem shelter)
    {
        var maxSq = SpitterRange * SpitterRange;
        var distPlayerSq = Vec2.DistanceSquared(origin, player.Position);
        if (!player.IsDead && distPlayerSq <= maxSq)
        {
            var dir = (player.Position - origin).Normalized();
            if (!world.RaycastBlocked(origin, dir, MathF.Sqrt(distPlayerSq), out _))
                return player.Position;
        }

        Vec2? bestBuilding = null;
        var bestSq = maxSq;
        foreach (var b in shelter.Buildings)
        {
            if (b.IsDestroyed) continue;
            var pos = world.GridToWorldCenter(b.GridPos);
            var dSq = Vec2.DistanceSquared(origin, pos);
            if (dSq >= bestSq) continue;
            var dir = (pos - origin).Normalized();
            if (world.RaycastBlocked(origin, dir, MathF.Sqrt(dSq), out _)) continue;
            bestSq = dSq;
            bestBuilding = pos;
        }
        return bestBuilding;
    }
}
