using System;
using System.Collections.Generic;

public sealed class Bone
{
    public string Name;
    public int Index;
    public int ParentIndex = -1;
    public Transform LocalBind = Transform.Identity;
    public Transform Local = Transform.Identity;
    public Transform World = Transform.Identity;
    public float Length;

    public Bone(string name, int index) { Name = name; Index = index; }
}

public sealed class Skeleton
{
    public Bone[] Bones;
    public int[] FirstChild { get; private set; } = Array.Empty<int>();
    public bool UseFastTransformPath = true;

    private readonly Dictionary<string, int> _nameToIndex = new();
    public bool AllDirty = true;

    public Skeleton(IEnumerable<(string name, int parent, Vec3 pos, Quat rot, float length)> defs)
    {
        var list = new List<Bone>();
        int i = 0;
        foreach (var d in defs)
        {
            var b = new Bone(d.name, i)
            {
                ParentIndex = d.parent,
                LocalBind = new Transform(d.pos, d.rot, Vec3.One), // <-- ИСПРАВЛЕНО ЗДЕСЬ
                Local = new Transform(d.pos, d.rot, Vec3.One),     // <-- ИСПРАВЛЕНО ЗДЕСЬ
                Length = d.length,
            };
            list.Add(b);
            _nameToIndex[d.name] = i;
            i++;
        }
        Bones = list.ToArray();
        BuildChildCache();
    }

    private void BuildChildCache()
    {
        FirstChild = new int[Bones.Length];
        Array.Fill(FirstChild, -1);
        for (int i = 0; i < Bones.Length; i++)
        {
            int p = Bones[i].ParentIndex;
            if (p >= 0 && FirstChild[p] < 0) FirstChild[p] = i;
        }
    }

    public int IndexOf(string name) => _nameToIndex[name];

    public void ResetToBind()
    {
        foreach (var b in Bones) b.Local = b.LocalBind;
        AllDirty = true;
    }

    public void UpdateWorld()
    {
        if (UseFastTransformPath)
        {
            for (int i = 0; i < Bones.Length; i++)
            {
                var b = Bones[i];
                b.World = b.ParentIndex < 0
                    ? b.Local
                    : Transform.MulNoScale(Bones[b.ParentIndex].World, b.Local);
            }
        }
        else
        {
            for (int i = 0; i < Bones.Length; i++)
            {
                var b = Bones[i];
                b.World = b.ParentIndex < 0
                    ? b.Local
                    : Bones[b.ParentIndex].World * b.Local;
            }
        }
        AllDirty = false;
    }

    public Bone this[int i] => Bones[i];
    public Bone this[string name] => Bones[_nameToIndex[name]];
}