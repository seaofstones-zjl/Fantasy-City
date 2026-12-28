using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Core.Combat;

public readonly record struct ShotFiredEvent(
    string WeaponId,
    Vec2 MuzzleOrigin,
    float MuzzleHeight,
    IReadOnlyList<Vec2> PelletEndPoints);

public readonly record struct ZombieHitEvent(
    int ZombieId,
    string WeaponId,
    Vec2 HitPosition,
    Vec2 KnockbackImpulse,
    float Damage,
    float RemainingHp,
    bool IsCritical = false);

public readonly record struct ZombieKilledEvent(
    int ZombieId,
    string WeaponId,
    Vec2 Position);

public readonly record struct PlayerDamagedEvent(
    float Damage,
    float RemainingHp,
    int AttackerZombieId);

public readonly record struct BuildingDamagedEvent(
    int BuildingId,
    Vec2 Position,
    float Damage,
    float RemainingHp);
