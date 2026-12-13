using System;
using System.Collections.Generic;

public enum Interp { Step, Linear, Cubic }

public struct Keyframe<T>
{
    public float Time;
    public T Value;
    public Keyframe(float time, T value) { Time = time; Value = value; }
}

public sealed class Vec3Track
{
    public readonly List<Keyframe<Vec3>> Keys = new();
    public Interp Interp = Interp.Linear;
    public int Count => Keys.Count;

    public void Add(float time, Vec3 value)
    {
        int i = Keys.Count;
        while (i > 0 && Keys[i - 1].Time > time) i--;
        Keys.Insert(i, new Keyframe<Vec3>(time, value));
    }

    public Vec3 Sample(float time)
    {
        if (Keys.Count == 0) return Vec3.Zero;
        if (Keys.Count == 1) return Keys[0].Value;
        if (time <= Keys[0].Time) return Keys[0].Value;
        if (time >= Keys[^1].Time) return Keys[^1].Value;

        int lo = 0, hi = Keys.Count - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) >> 1;
            if (Keys[mid].Time <= time) lo = mid; else hi = mid;
        }

        var k0 = Keys[lo]; var k1 = Keys[hi];
        if (Interp == Interp.Step) return k0.Value;
        float span = k1.Time - k0.Time;
        float t = span > 1e-8f ? (time - k0.Time) / span : 0f;
        if (Interp == Interp.Cubic) t = t * t * (3f - 2f * t);
        return Vec3.Lerp(k0.Value, k1.Value, t);
    }
}

public sealed class QuatTrack
{
    public readonly List<Keyframe<Quat>> Keys = new();
    public Interp Interp = Interp.Linear;
    public int Count => Keys.Count;

    public void Add(float time, Quat value)
    {
        int i = Keys.Count;
        while (i > 0 && Keys[i - 1].Time > time) i--;
        Keys.Insert(i, new Keyframe<Quat>(time, value));
    }

    public Quat Sample(float time)
    {
        if (Keys.Count == 0) return Quat.Identity;
        if (Keys.Count == 1) return Keys[0].Value;
        if (time <= Keys[0].Time) return Keys[0].Value;
        if (time >= Keys[^1].Time) return Keys[^1].Value;

        int lo = 0, hi = Keys.Count - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) >> 1;
            if (Keys[mid].Time <= time) lo = mid; else hi = mid;
        }

        var k0 = Keys[lo]; var k1 = Keys[hi];
        if (Interp == Interp.Step) return k0.Value;
        float span = k1.Time - k0.Time;
        float t = span > 1e-8f ? (time - k0.Time) / span : 0f;
        if (Interp == Interp.Cubic) t = t * t * (3f - 2f * t);
        return Quat.Slerp(k0.Value, k1.Value, t);
    }
}

public sealed class BoneTrack
{
    public int BoneIndex;
    public Vec3Track Position = new();
    public QuatTrack Rotation = new();
    public Vec3Track Scale = new();

    public BoneTrack(int boneIndex) { BoneIndex = boneIndex; }
}

public sealed class AnimationClip
{
    public string Name;
    public float Duration;
    public List<BoneTrack> Tracks = new();

    public AnimationClip(string name, float duration) { Name = name; Duration = duration; }

    public BoneTrack TrackForBone(int boneIndex)
    {
        var t = Tracks.Find(x => x.BoneIndex == boneIndex);
        if (t == null)
        {
            t = new BoneTrack(boneIndex);
            Tracks.Add(t);
        }
        return t;
    }

    public void Apply(Skeleton skeleton, float time)
    {
        foreach (var tr in Tracks)
        {
            var bone = skeleton[tr.BoneIndex];
            var local = bone.Local;
            if (tr.Position.Count > 0) local.Position = tr.Position.Sample(time);
            if (tr.Rotation.Count > 0) local.Rotation = tr.Rotation.Sample(time);
            if (tr.Scale.Count > 0) local.Scale = tr.Scale.Sample(time);
            bone.Local = local;
        }
        skeleton.UpdateWorld();
    }
}