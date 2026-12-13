using System;
using System.Collections.Generic;

public struct AngleLimit
{
    public Vec3 ConeAxis;
    public float ConeAngle;
    public float TwistLimit;

    public AngleLimit(Vec3 axis, float coneAngle, float twistLimit = MathF.PI)
    {
        ConeAxis = axis.Normalized();
        ConeAngle = Math.Clamp(coneAngle, 0f, MathF.PI);
        TwistLimit = Math.Clamp(twistLimit, 0f, MathF.PI);
    }

    public Quat Clamp(Quat q)
    {
        var fwd = q.Rotate(Vec3.Forward);
        float dot = Math.Clamp(Vec3.Dot(fwd, ConeAxis), -1f, 1f);
        float angle = MathF.Acos(dot);

        if (angle > ConeAngle)
        {
            var upRef = MathF.Abs(ConeAxis.Y) < 0.99f ? Vec3.Up : new Vec3(1, 0, 0);
            var perp = Vec3.Cross(ConeAxis, upRef).Normalized();
            var perp2 = Vec3.Cross(ConeAxis, perp);
            float phi = MathF.Atan2(Vec3.Dot(fwd, perp2), Vec3.Dot(fwd, perp));

            var clampedFwd = ConeAxis * MathF.Cos(ConeAngle) + (perp * MathF.Cos(phi) + perp2 * MathF.Sin(phi)) * MathF.Sin(ConeAngle);
            q = (Quat.FromTo(fwd, clampedFwd) * q).Normalized();
        }
        return q;
    }
}

public static class TwoBoneIK
{
    public static bool Solve(Skeleton skel, int rootIdx, int midIdx, int endIdx, Vec3 target, Vec3 pole, AngleLimit? limitMid = null)
    {
        skel.UpdateWorld();

        var rootPos = skel[rootIdx].World.Position;
        float len1 = (skel[midIdx].World.Position - rootPos).Length;
        float len2 = (skel[endIdx].World.Position - skel[midIdx].World.Position).Length;

        var toTarget = target - rootPos;
        float dist = toTarget.Length;

        // --- 1. Обработка ограничений (если цель слишком далеко или близко) ---
        float maxDist = len1 + len2;
        float minDist = MathF.Abs(len1 - len2);

        // Если задан лимит на локоть, мы должны ограничить минимальную дистанцию.
        // Иначе рука сложится в точку, и лимит вывернет её.
        if (limitMid.HasValue)
        {
            // Вычисляем минимальный угол сгиба, который разрешен лимитом
            // (упрощенно: чем меньше угол, тем ближе цель)
            float maxBend = MathF.PI - limitMid.Value.ConeAngle;
            float minAllowedDist = MathF.Sqrt(len1 * len1 + len2 * len2 - 2 * len1 * len2 * MathF.Cos(maxBend));
            if (dist < minAllowedDist) dist = minAllowedDist;
        }

        if (dist > maxDist) dist = maxDist;
        if (dist < minDist) dist = minDist;

        var dir = toTarget.LengthSq > 1e-8f ? toTarget.Normalized() : Vec3.Forward;

        // --- 2. Закон косинусов ---
        float cosA = (len1 * len1 + dist * dist - len2 * len2) / (2f * len1 * dist);
        float angleA = MathF.Acos(Math.Clamp(cosA, -1f, 1f));

        // --- 3. Плоскость сгиба (Pole Vector) ---
        var bendNormal = Vec3.Cross(dir, pole - rootPos);
        if (bendNormal.LengthSq < 1e-6f) bendNormal = Vec3.Cross(dir, MathF.Abs(dir.Y) < 0.99f ? Vec3.Up : new Vec3(1, 0, 0));
        bendNormal = bendNormal.Normalized();

        // --- 4. Позиции ---
        var midDir = Quat.FromAxisAngle(bendNormal, angleA).Rotate(dir);
        var desiredMidPos = rootPos + midDir * len1;
        var desiredEndPos = rootPos + dir * dist; // Конец ставим на "дистанцию" (обрезанную)

        // --- 5. Применяем повороты ---
        ApplyRotation(skel, rootIdx, desiredMidPos - rootPos);
        ApplyRotation(skel, midIdx, desiredEndPos - skel[midIdx].World.Position);

        skel.UpdateWorld();
        return (skel[endIdx].World.Position - target).LengthSq < 0.01f;
    }

    private static void ApplyRotation(Skeleton skel, int boneIdx, Vec3 desiredDir)
    {
        var bone = skel[boneIdx];
        int childIdx = skel.FirstChild[boneIdx];
        if (childIdx < 0) return;

        var currentDir = skel[childIdx].World.Position - bone.World.Position;
        if (currentDir.LengthSq < 1e-8f || desiredDir.LengthSq < 1e-8f) return;

        var rotWorld = Quat.FromTo(currentDir.Normalized(), desiredDir.Normalized());
        var parentRot = bone.ParentIndex < 0 ? Quat.Identity : skel[bone.ParentIndex].World.Rotation;
        var invParent = new Quat(-parentRot.X, -parentRot.Y, -parentRot.Z, parentRot.W);

        var localDelta = (invParent * rotWorld * parentRot).Normalized();
        bone.Local = new Transform(bone.Local.Position, (bone.Local.Rotation * localDelta).Normalized(), bone.Local.Scale);
        skel.UpdateWorld();
    }
}

public static class IK
{
    public static void SolveFABRIK(Skeleton skel, IReadOnlyList<int> chain, Vec3 target, int iterations = 10, float tolerance = 1e-3f)
    {
        if (chain.Count < 2) return;
        skel.UpdateWorld();

        int n = chain.Count;
        var pts = new Vec3[n];
        var lens = new float[n - 1];

        for (int i = 0; i < n; i++) pts[i] = skel[chain[i]].World.Position;
        for (int i = 0; i < n - 1; i++) lens[i] = (pts[i + 1] - pts[i]).Length;

        float total = 0;
        for (int i = 0; i < n - 1; i++) total += lens[i];

        var rootPos = pts[0];
        if ((target - rootPos).Length > total)
        {
            var dir = (target - rootPos).Normalized();
            for (int i = 1; i < n; i++) pts[i] = pts[i - 1] + dir * lens[i - 1];
        }
        else
        {
            for (int it = 0; it < iterations; it++)
            {
                pts[n - 1] = target;
                for (int i = n - 2; i >= 0; i--) pts[i] = pts[i + 1] + (pts[i] - pts[i + 1]).Normalized() * lens[i];
                pts[0] = rootPos;
                for (int i = 1; i < n; i++) pts[i] = pts[i - 1] + (pts[i] - pts[i - 1]).Normalized() * lens[i - 1];
                if ((pts[n - 1] - target).Length < tolerance) break;
            }
        }

        for (int i = 0; i < n - 1; i++)
        {
            int boneIdx = chain[i];
            var bone = skel[boneIdx];
            var oldDir = (skel[chain[i + 1]].World.Position - bone.World.Position).Normalized();
            var newDir = (pts[i + 1] - pts[i]).Normalized();
            if (oldDir.LengthSq < 1e-8f || newDir.LengthSq < 1e-8f) continue;

            var rotWorld = Quat.FromTo(oldDir, newDir);
            var parentRot = bone.ParentIndex < 0 ? Quat.Identity : skel[bone.ParentIndex].World.Rotation;
            var invParent = new Quat(-parentRot.X, -parentRot.Y, -parentRot.Z, parentRot.W);

            bone.Local = new Transform(bone.Local.Position, (bone.Local.Rotation * (invParent * rotWorld * parentRot).Normalized()).Normalized(), bone.Local.Scale);
            skel.UpdateWorld();
        }
    }

    public static void SolveCCD(Skeleton skel, IReadOnlyList<int> chain, Vec3 target, int iterations = 10, float tolerance = 1e-3f)
    {
        if (chain.Count == 0) return;
        skel.UpdateWorld();

        for (int it = 0; it < iterations; it++)
        {
            for (int i = chain.Count - 2; i >= 0; i--)
            {
                var bone = skel[chain[i]];
                var toEnd = skel[chain[^1]].World.Position - bone.World.Position;
                var toTarget = target - bone.World.Position;
                if (toEnd.LengthSq < 1e-8f || toTarget.LengthSq < 1e-8f) continue;

                var rotWorld = Quat.FromTo(toEnd, toTarget);
                var parentRot = bone.ParentIndex < 0 ? Quat.Identity : skel[bone.ParentIndex].World.Rotation;
                var invParent = new Quat(-parentRot.X, -parentRot.Y, -parentRot.Z, parentRot.W);

                bone.Local = new Transform(bone.Local.Position, (bone.Local.Rotation * (invParent * rotWorld * parentRot).Normalized()).Normalized(), bone.Local.Scale);
                skel.UpdateWorld();
            }
            if ((skel[chain[^1]].World.Position - target).Length < tolerance) break;
        }
    }
}