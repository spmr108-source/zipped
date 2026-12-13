using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Numerics;

public static class SkeletonUtils
{
    // 1. Создать скелет из списка "плоских" данных
    public static Skeleton CreateSkeletonFromNodes(List<(string name, int parent, Vec3 pos, Quat rot)> nodes)
    {
        var defs = new List<(string, int, Vec3, Quat, float)>();
        foreach (var n in nodes)
        {
            defs.Add((n.name, n.parent, n.pos, n.rot, 0f));
        }
        return new Skeleton(defs);
    }

    // 2. Создать скелет из GLTF-узлов (без загрузки меша)
    public static Skeleton CreateFromGltfJoints(List<(string name, int parent, Vec3 pos, Quat rot)> joints)
    {
        return CreateSkeletonFromNodes(joints);
    }

    // 3. Выпекание (Bake) анимации: превращает IK-результат или смешивание в клип
    public static AnimationClip BakeIKToClip(Skeleton skel, AnimationClip targetClip, Func<float, Vec3> getTargetPosition, float duration, float sampleRate = 30f)
    {
        int frames = (int)MathF.Ceiling(duration * sampleRate) + 1;
        var bakedClip = new AnimationClip($"Baked_{targetClip.Name}", duration);

        // Копируем структуру треков из исходного клипа
        foreach (var track in targetClip.Tracks)
        {
            var newTrack = bakedClip.TrackForBone(track.BoneIndex);
            newTrack.Rotation.Interp = Interp.Linear;
            newTrack.Position.Interp = Interp.Linear;
        }

        for (int i = 0; i < frames; i++)
        {
            float time = i / sampleRate;

            // Применяем оригинальную анимацию
            targetClip.Apply(skel, time);

            // Если передан метод для IK, применяем его
            if (getTargetPosition != null)
            {
                // Здесь должен быть вызов вашего IK-солвера. 
                // Пример: TwoBoneIK.Solve(skel, rootIdx, midIdx, endIdx, getTargetPosition(time), ...);
            }

            // Записываем текущие локальные трансформы костей в новый клип
            skel.UpdateWorld();
            foreach (var track in bakedClip.Tracks)
            {
                var bone = skel[track.BoneIndex];
                track.Position.Add(time, bone.Local.Position);
                track.Rotation.Add(time, bone.Local.Rotation);
                track.Scale.Add(time, bone.Local.Scale);
            }
        }

        return bakedClip;
    }

    // 4. Сохранение скелета в JSON (для переноса между программами)
    public static void SaveSkeletonToJson(Skeleton skel, string path)
    {
        var data = new List<SkeletonNodeData>();
        for (int i = 0; i < skel.Bones.Length; i++)
        {
            var b = skel.Bones[i];
            data.Add(new SkeletonNodeData
            {
                Name = b.Name,
                ParentIndex = b.ParentIndex,
                PosX = b.LocalBind.Position.X,
                PosY = b.LocalBind.Position.Y,
                PosZ = b.LocalBind.Position.Z,
                RotX = b.LocalBind.Rotation.X,
                RotY = b.LocalBind.Rotation.Y,
                RotZ = b.LocalBind.Rotation.Z,
                RotW = b.LocalBind.Rotation.W
            });
        }

        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }

    // 5. Загрузка скелета из JSON
    public static Skeleton LoadSkeletonFromJson(string path)
    {
        var json = File.ReadAllText(path);
        var data = JsonSerializer.Deserialize<List<SkeletonNodeData>>(json);

        var defs = new List<(string, int, Vec3, Quat, float)>();
        foreach (var item in data)
        {
            var pos = new Vec3(item.PosX, item.PosY, item.PosZ);
            var rot = new Quat(item.RotX, item.RotY, item.RotZ, item.RotW);
            defs.Add((item.Name, item.ParentIndex, pos, rot, 0f));
        }
        return new Skeleton(defs);
    }
}

// Вспомогательный класс для JSON
public class SkeletonNodeData
{
    public string Name { get; set; } = "";
    public int ParentIndex { get; set; }
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float PosZ { get; set; }
    public float RotX { get; set; }
    public float RotY { get; set; }
    public float RotZ { get; set; }
    public float RotW { get; set; }
}