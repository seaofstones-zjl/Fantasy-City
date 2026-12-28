namespace RainyNightDefense.Core.Math;

public readonly record struct Vec2(float X, float Z)
{
    public static readonly Vec2 Zero = new(0f, 0f);
    public static readonly Vec2 UnitX = new(1f, 0f);
    public static readonly Vec2 UnitZ = new(0f, 1f);

    public float LengthSquared => X * X + Z * Z;
    public float Length => MathF.Sqrt(LengthSquared);

    public Vec2 Normalized()
    {
        var len = Length;
        return len > 1e-6f ? new Vec2(X / len, Z / len) : Zero;
    }

    public Vec2 Rotated(float radians)
    {
        var cos = MathF.Cos(radians);
        var sin = MathF.Sin(radians);
        return new Vec2(X * cos - Z * sin, X * sin + Z * cos);
    }

    public float ToAngle() => MathF.Atan2(X, Z);

    public static Vec2 FromAngle(float radians) => new(MathF.Sin(radians), MathF.Cos(radians));

    public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Z * b.Z;

    public static float DistanceSquared(Vec2 a, Vec2 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return dx * dx + dz * dz;
    }

    public static float Distance(Vec2 a, Vec2 b) => MathF.Sqrt(DistanceSquared(a, b));

    public static Vec2 Lerp(Vec2 a, Vec2 b, float t)
    {
        t = System.Math.Clamp(t, 0f, 1f);
        return new Vec2(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t);
    }

    public static float LerpAngle(float from, float to, float t)
    {
        t = System.Math.Clamp(t, 0f, 1f);
        var diff = ((to - from + MathF.PI) % (2f * MathF.PI));
        if (diff < 0f)
        {
            diff += 2f * MathF.PI;
        }
        diff -= MathF.PI;
        return from + diff * t;
    }

    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Z + b.Z);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Z - b.Z);
    public static Vec2 operator -(Vec2 a) => new(-a.X, -a.Z);
    public static Vec2 operator *(Vec2 a, float scalar) => new(a.X * scalar, a.Z * scalar);
    public static Vec2 operator *(float scalar, Vec2 a) => new(a.X * scalar, a.Z * scalar);
    public static Vec2 operator /(Vec2 a, float scalar) => new(a.X / scalar, a.Z / scalar);

    public bool IsFinite() => float.IsFinite(X) && float.IsFinite(Z);
}
