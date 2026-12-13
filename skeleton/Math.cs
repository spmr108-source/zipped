using System;
using System.Runtime.CompilerServices;

public struct Vec3
{
    public float X, Y, Z;
    public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }

    public static Vec3 Zero => new Vec3(0, 0, 0);
    public static Vec3 One => new Vec3(1, 1, 1);
    public static Vec3 Up => new Vec3(0, 1, 0);
    public static Vec3 Forward => new Vec3(0, 0, 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vec3 operator *(Vec3 a, float s) => new Vec3(a.X * s, a.Y * s, a.Z * s);

    public float Length
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => MathF.Sqrt(X * X + Y * Y + Z * Z);
    }

    public float LengthSq
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => X * X + Y * Y + Z * Z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vec3 Normalized()
    {
        float len = Length;
        return len > 1e-6f ? this * (1f / len) : Zero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vec3 Cross(Vec3 a, Vec3 b) =>
        new Vec3(a.Y * b.Z - a.Z * b.Y,
                 a.Z * b.X - a.X * b.Z,
                 a.X * b.Y - a.Y * b.X);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => a + (b - a) * t;

    public override string ToString() => $"({X:F3}, {Y:F3}, {Z:F3})";
}

public struct Quat
{
    public float X, Y, Z, W;
    public Quat(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }

    public static Quat Identity => new Quat(0, 0, 0, 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quat operator *(Quat a, Quat b) => new Quat(
        a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
        a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
        a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
        a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Quat Normalized()
    {
        float len = MathF.Sqrt(X * X + Y * Y + Z * Z + W * W);
        if (len < 1e-8f) return Identity;
        float inv = 1f / len;
        return new Quat(X * inv, Y * inv, Z * inv, W * inv);
    }

    public static Quat FromAxisAngle(Vec3 axis, float angleRad)
    {
        axis = axis.Normalized();
        float half = angleRad * 0.5f;
        float s = MathF.Sin(half);
        return new Quat(axis.X * s, axis.Y * s, axis.Z * s, MathF.Cos(half));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vec3 Rotate(Vec3 v)
    {
        var qv = new Vec3(X, Y, Z);
        var t = Vec3.Cross(qv, v) + v * W;
        return v + Vec3.Cross(qv, t) * 2f;
    }

    public static Quat Slerp(Quat a, Quat b, float t)
    {
        float dot = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W;
        if (dot < 0) { b = new Quat(-b.X, -b.Y, -b.Z, -b.W); dot = -dot; }

        if (dot > 0.9995f)
        {
            return new Quat(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t,
                a.W + (b.W - a.W) * t).Normalized();
        }

        float theta0 = MathF.Acos(dot);
        float theta = theta0 * t;
        float sinTheta = MathF.Sin(theta);
        float sinTheta0 = MathF.Sin(theta0);

        float s0 = MathF.Cos(theta) - dot * sinTheta / sinTheta0;
        float s1 = sinTheta / sinTheta0;

        return new Quat(
            a.X * s0 + b.X * s1,
            a.Y * s0 + b.Y * s1,
            a.Z * s0 + b.Z * s1,
            a.W * s0 + b.W * s1);
    }

    public static Quat FromTo(Vec3 from, Vec3 to)
    {
        from = from.Normalized();
        to = to.Normalized();
        float d = Vec3.Dot(from, to);
        if (d > 0.9999f) return Identity;
        if (d < -0.9999f)
        {
            var axis = Vec3.Cross(Vec3.Up, from);
            if (axis.LengthSq < 1e-6f) axis = Vec3.Cross(new Vec3(1, 0, 0), from);
            return FromAxisAngle(axis.Normalized(), MathF.PI);
        }
        var c = Vec3.Cross(from, to);
        return new Quat(c.X, c.Y, c.Z, 1f + d).Normalized();
    }
}

public struct Transform
{
    public Vec3 Position;
    public Quat Rotation;
    public Vec3 Scale;

    public Transform(Vec3 pos, Quat rot, Vec3 scale) { Position = pos; Rotation = rot; Scale = scale; }

    public static Transform Identity => new Transform(Vec3.Zero, Quat.Identity, Vec3.One);

    public static Transform operator *(Transform a, Transform b)
    {
        var scaledPos = new Vec3(b.Position.X * a.Scale.X, b.Position.Y * a.Scale.Y, b.Position.Z * a.Scale.Z);
        return new Transform(
            a.Position + a.Rotation.Rotate(scaledPos),
            (a.Rotation * b.Rotation).Normalized(),
            new Vec3(a.Scale.X * b.Scale.X, a.Scale.Y * b.Scale.Y, a.Scale.Z * b.Scale.Z));
    }

    public static Transform MulNoScale(Transform parent, Transform child)
    {
        return new Transform(
            parent.Position + parent.Rotation.Rotate(child.Position),
            (parent.Rotation * child.Rotation).Normalized(),
            child.Scale);
    }
}