using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Entities;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Core.AI;

public static class ZombieSteeringSystem
{
    private const float KnockbackDamping = 10.5f;

    public static void RefreshDirections(
        List<ZombieState> zombies,
        WorldGrid world,
        FlowField flowField,
        FlowField flankFlowField,
        InfluenceMap influenceMap,
        ShelterSystem shelter,
        TacticalHazardSystem hazards,
        Vec2 playerPosition,
        bool useFlowField,
        int dayNumber,
        bool isBloodMoon)
    {
        for (var i = 0; i < zombies.Count; i++)
        {
            var z = zombies[i];
            var decoyTarget = hazards.FindNearestDecoy(z.Position, z.TypeId);
            Vec2 seek;
            if (decoyTarget.HasValue)
            {
                seek = (decoyTarget.Value - z.Position).Normalized();
            }
            else if (string.Equals(z.TypeId, "spitter", StringComparison.OrdinalIgnoreCase) &&
                     SpecialZombieSystem.FindAcidTarget(z.Position, world, new PlayerState(playerPosition), shelter) is { } acidTarget &&
                     Vec2.Distance(z.Position, acidTarget) <= 9.5f)
            {
                seek = Vec2.Zero;
            }
            else if (SpecialZombieSystem.FindPriorityUtilityTarget(z, world, shelter, dayNumber, isBloodMoon) is { } utilTarget)
            {
                seek = (utilTarget - z.Position).Normalized();
            }
            else
            {
                var toPlayer = playerPosition - z.Position;
                if (useFlowField && z.FlankWeight > 0f && influenceMap.HasSignificantHeat && toPlayer.Length > 4.5f)
                {
                    seek = ResolveFlankDirection(z, world, flankFlowField, flowField, influenceMap, toPlayer);
                }
                else
                {
                    seek = (useFlowField && toPlayer.Length > 7.5f)
                        ? flowField.SampleDirection(world, z.Position)
                        : toPlayer.Normalized();
                    if (seek.LengthSquared < 1e-6f)
                    {
                        var direct = toPlayer.Normalized();
                        seek = SlideAroundWallIfBlocked(world, z.Position, direct);
                    }
                }
            }

            var sep = Vec2.Zero;
            for (var j = 0; j < zombies.Count; j++)
            {
                if (i == j) continue;
                var diff = z.Position - zombies[j].Position;
                var dSq = diff.LengthSquared;
                const float minSep = 1.05f;
                if (dSq > 1e-6f && dSq < minSep * minSep)
                {
                    var d = MathF.Sqrt(dSq);
                    sep += (diff / d) * ((minSep - d) / minSep);
                }
            }

            var combined = seek + sep * 1.15f;
            z.CachedMoveDirection = combined.LengthSquared > 1e-6f ? combined.Normalized() : Vec2.Zero;
        }
    }

    private static Vec2 SlideAroundWallIfBlocked(WorldGrid world, Vec2 pos, Vec2 dir)
    {
        if (dir.LengthSquared < 1e-6f) return Vec2.Zero;
        var ahead = world.WorldToGrid(pos + dir * 1.1f);
        if (!world.IsSolidFor(ahead.X, ahead.Y, isPlayer: false)) return dir;

        // Try rotating +-75 deg when outside FlowField window so outer-district zombies slide past corners
        const float cos75 = 0.2588f;
        const float sin75 = 0.9659f;
        var left = new Vec2(dir.X * cos75 - dir.Z * sin75, dir.X * sin75 + dir.Z * cos75);
        var lg = world.WorldToGrid(pos + left * 1.2f);
        if (!world.IsSolidFor(lg.X, lg.Y, isPlayer: false)) return left;

        var right = new Vec2(dir.X * cos75 + dir.Z * sin75, -dir.X * sin75 + dir.Z * cos75);
        var rg = world.WorldToGrid(pos + right * 1.2f);
        if (!world.IsSolidFor(rg.X, rg.Y, isPlayer: false)) return right;

        return dir;
    }

    private static Vec2 ResolveFlankDirection(
        ZombieState z,
        WorldGrid world,
        FlowField flankFlowField,
        FlowField baseFlowField,
        InfluenceMap influenceMap,
        Vec2 toPlayer)
    {
        var aheadBlocked = z.CommittedDirection.LengthSquared > 0.1f &&
                           world.IsSolidFor(world.WorldToGrid(z.Position + z.CommittedDirection * 1.2f).X,
                                            world.WorldToGrid(z.Position + z.CommittedDirection * 1.2f).Y,
                                            isPlayer: false);

        if (z.PathCommitRemaining > 0f && z.CommittedDirection.LengthSquared > 0.1f && !aheadBlocked)
        {
            return z.CommittedDirection;
        }

        var candidate = flankFlowField.SampleDirection(world, z.Position);
        if (candidate.LengthSquared < 1e-6f) candidate = baseFlowField.SampleDirection(world, z.Position);
        if (candidate.LengthSquared < 1e-6f) candidate = toPlayer.Normalized();

        if (z.CommittedDirection.LengthSquared < 0.1f || aheadBlocked)
        {
            z.CommittedDirection = candidate;
            z.PathCommitRemaining = 1.75f;
            return candidate;
        }

        var currentAheadHeat = influenceMap.SampleHeat(world, z.Position + z.CommittedDirection * 2.0f);
        var candAheadHeat = influenceMap.SampleHeat(world, z.Position + candidate * 2.0f);
        if (Vec2.Dot(candidate, z.CommittedDirection) < 0.65f && (currentAheadHeat - candAheadHeat >= 0.45f || candAheadHeat < 0.1f))
        {
            z.CommittedDirection = candidate;
            z.PathCommitRemaining = 1.75f;
        }
        return z.CommittedDirection;
    }

    public static void StepZombies(
        float dt,
        List<ZombieState> zombies,
        WorldGrid world,
        PlayerState player,
        bool isGameOver,
        Action<PlayerDamagedEvent>? onPlayerDamaged,
        Action<BuildingDamagedEvent>? onBuildingDamaged,
        Action<ZombieKilledEvent>? onZombieKilled)
    {
        zombies.RemoveAll(z => z.IsDead);

        foreach (var z in zombies)
        {
            z.TickTimers(dt);

            // Apply barbed wire slowdown & bleed trap
            var curCell = world.WorldToGrid(z.Position);
            var standingBuilding = world.GetBuildingAt(curCell.X, curCell.Y);
            if (standingBuilding is { IsDestroyed: false } && standingBuilding.Config.IsSlowTrap)
            {
                z.SlowMultiplier = standingBuilding.Config.SlowFactor;
                z.ApplyDotDamage(standingBuilding.Config.BleedDps * dt);
                if (z.IsDead)
                {
                    onZombieKilled?.Invoke(new ZombieKilledEvent(z.Id, "barbed_wire", z.Position));
                    continue;
                }
            }

            var delta = z.CachedMoveDirection * (z.MoveSpeed * z.SlowMultiplier) + z.KnockbackVelocity;
            z.Position = world.ResolveCircleMovement(z.Position, z.Position + delta * dt, z.Radius, isPlayer: false);
            z.KnockbackVelocity *= MathF.Exp(-KnockbackDamping * dt);
            if (isGameOver) continue;

            var toPlayer = player.Position - z.Position;
            if (toPlayer.LengthSquared > 1e-5f) z.FacingAngle = toPlayer.ToAngle();

            if (toPlayer.Length <= z.AttackRange && z.TryConsumeAttack())
            {
                if (!player.IsInvulnerable)
                {
                    player.ApplyDamage(z.AttackDamage);
                    onPlayerDamaged?.Invoke(new PlayerDamagedEvent(z.AttackDamage, player.Hp, z.Id));
                }
            }
            else if (z.AttackCooldown <= 0f)
            {
                TryAttackAdjacentBuilding(z, world, onBuildingDamaged);
            }
        }
    }

    public static void ResolvePlayerSeparation(List<ZombieState> zombies, WorldGrid world, PlayerState player, bool isGameOver)
    {
        if (isGameOver || player.IsRolling) return;
        foreach (var z in zombies)
        {
            var diff = z.Position - player.Position;
            var minDist = player.Radius + z.Radius;
            var distSq = diff.LengthSquared;
            if (distSq >= minDist * minDist) continue;
            var dir = distSq > 1e-6f ? diff / MathF.Sqrt(distSq) : Vec2.UnitZ;
            var overlap = minDist - MathF.Sqrt(MathF.Max(0f, distSq));
            z.Position = world.ResolveCircleMovement(z.Position, z.Position + dir * (overlap * 0.72f), z.Radius, isPlayer: false);
            player.Position = world.ResolveCircleMovement(player.Position, player.Position - dir * (overlap * 0.28f), player.Radius, isPlayer: true);
        }
    }

    private static void TryAttackAdjacentBuilding(ZombieState z, WorldGrid world, Action<BuildingDamagedEvent>? onBuildingDamaged)
    {
        var g = world.WorldToGrid(z.Position);
        BuildingState? target = null;
        foreach (var off in new[] { new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1), new GridPos(0, 0) })
        {
            var b = world.GetBuildingAt(g.X + off.X, g.Y + off.Y);
            if (b is not null && !b.IsDestroyed && b.Config.BlocksZombie)
            {
                target = b;
                break;
            }
        }
        if (target is null || !z.TryConsumeAttack()) return;
        var dmg = z.AttackDamage * z.StructureDamageMultiplier;
        target.ApplyDamage(dmg);
        onBuildingDamaged?.Invoke(new BuildingDamagedEvent(target.Id, world.GridToWorldCenter(target.GridPos), dmg, target.Hp));
    }
}
