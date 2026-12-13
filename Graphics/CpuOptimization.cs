using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// Оптимизатор геометрии мира на CPU: отсекает невидимые внутренние грани блоков
    /// и объединяет видимые грани в единые меши по типу блока и направлению грани (Top, Bottom, Sides).
    /// </summary>
    public static class CpuOptimization
    {
        /// <summary>
        /// Собирает и загружает в GPU пакеты мешей для всего мира: [индекс BlockType (1..8)][грань: 0=Top, 1=Bottom, 2=Side].
        /// Вызывается строго в основном потоке (требует активного OpenGL-контекста для UploadMesh).
        /// </summary>
        public static unsafe Mesh[][] BakeWorldMeshes(World world)
        {
            // 9 типов блоков, 3 группы граней (0 = верх, 1 = низ, 2 = все 4 боковые стороны)
            Mesh[][] meshes = new Mesh[9][];
            for (int i = 0; i < 9; i++) meshes[i] = new Mesh[3];

            List<float>[] verts = new List<float>[9 * 3];
            List<float>[] uvs = new List<float>[9 * 3];
            List<float>[] norms = new List<float>[9 * 3];

            for (int i = 0; i < 9 * 3; i++)
            {
                verts[i] = new List<float>();
                uvs[i] = new List<float>();
                norms[i] = new List<float>();
            }

            // Проходим по всем блокам чанка и добавляем только грани, соседствующие с воздухом (Face Culling)
            for (int x = 0; x < World.SizeX; x++)
            {
                for (int y = 0; y < World.SizeY; y++)
                {
                    for (int z = 0; z < World.SizeZ; z++)
                    {
                        BlockType type = world.Get(x, y, z);
                        if (type == BlockType.Air) continue;

                        int idx = (int)type;

                        // Верхняя грань
                        if (world.Get(x, y + 1, z) == BlockType.Air)
                            AddFace(verts[idx * 3 + 0], uvs[idx * 3 + 0], norms[idx * 3 + 0], x, y, z, new Vector3(0, 1, 0));
                        // Нижняя грань
                        if (world.Get(x, y - 1, z) == BlockType.Air)
                            AddFace(verts[idx * 3 + 1], uvs[idx * 3 + 1], norms[idx * 3 + 1], x, y, z, new Vector3(0, -1, 0));
                        // 4 боковые грани объединяются в один меш (индекс + 2)
                        if (world.Get(x + 1, y, z) == BlockType.Air)
                            AddFace(verts[idx * 3 + 2], uvs[idx * 3 + 2], norms[idx * 3 + 2], x, y, z, new Vector3(1, 0, 0));
                        if (world.Get(x - 1, y, z) == BlockType.Air)
                            AddFace(verts[idx * 3 + 2], uvs[idx * 3 + 2], norms[idx * 3 + 2], x, y, z, new Vector3(-1, 0, 0));
                        if (world.Get(x, y, z + 1) == BlockType.Air)
                            AddFace(verts[idx * 3 + 2], uvs[idx * 3 + 2], norms[idx * 3 + 2], x, y, z, new Vector3(0, 0, 1));
                        if (world.Get(x, y, z - 1) == BlockType.Air)
                            AddFace(verts[idx * 3 + 2], uvs[idx * 3 + 2], norms[idx * 3 + 2], x, y, z, new Vector3(0, 0, -1));
                    }
                }
            }

            // Выделяем неуправляемую память и загружаем собранные меши в видеопамять
            for (int i = 0; i < 9; i++)
            {
                for (int f = 0; f < 3; f++)
                {
                    if (verts[i * 3 + f].Count == 0) continue;

                    Mesh mesh = new Mesh();
                    mesh.VertexCount = verts[i * 3 + f].Count / 3;
                    mesh.TriangleCount = mesh.VertexCount / 3;
                    mesh.Vertices = (float*)MemAlloc((uint)verts[i * 3 + f].Count * sizeof(float));
                    mesh.TexCoords = (float*)MemAlloc((uint)uvs[i * 3 + f].Count * sizeof(float));
                    mesh.Normals = (float*)MemAlloc((uint)norms[i * 3 + f].Count * sizeof(float));

                    for (int j = 0; j < verts[i * 3 + f].Count; j++) mesh.Vertices[j] = verts[i * 3 + f][j];
                    for (int j = 0; j < uvs[i * 3 + f].Count; j++) mesh.TexCoords[j] = uvs[i * 3 + f][j];
                    for (int j = 0; j < norms[i * 3 + f].Count; j++) mesh.Normals[j] = norms[i * 3 + f][j];

                    UploadMesh(ref mesh, false);
                    meshes[i][f] = mesh;
                }
            }

            return meshes;
        }

        /// <summary>
        /// Генерирует 2 треугольника (6 вершин), UV-координаты и нормали для одной квадратной грани блока 1x1x1.
        /// </summary>
        private static void AddFace(List<float> verts, List<float> uvs, List<float> norms, int x, int y, int z, Vector3 normal)
        {
            float u0 = 0.0f;
            float v0 = 0.0f;
            float u1 = 1.0f;
            float v1 = 1.0f;

            Vector3[] v = new Vector3[4];
            Vector2[] uv = new Vector2[4];

            if (normal.X == 1) // Правая (+X)
            {
                v[0] = new Vector3(x + 1, y, z); v[1] = new Vector3(x + 1, y + 1, z);
                v[2] = new Vector3(x + 1, y + 1, z + 1); v[3] = new Vector3(x + 1, y, z + 1);
                uv[0] = new Vector2(u0, v1); uv[1] = new Vector2(u0, v0);
                uv[2] = new Vector2(u1, v0); uv[3] = new Vector2(u1, v1);
            }
            else if (normal.X == -1) // Левая (-X)
            {
                v[0] = new Vector3(x, y, z); v[1] = new Vector3(x, y, z + 1);
                v[2] = new Vector3(x, y + 1, z + 1); v[3] = new Vector3(x, y + 1, z);
                uv[0] = new Vector2(u0, v1); uv[1] = new Vector2(u1, v1);
                uv[2] = new Vector2(u1, v0); uv[3] = new Vector2(u0, v0);
            }
            else if (normal.Y == 1) // Верхняя (+Y)
            {
                v[0] = new Vector3(x, y + 1, z); v[1] = new Vector3(x, y + 1, z + 1);
                v[2] = new Vector3(x + 1, y + 1, z + 1); v[3] = new Vector3(x + 1, y + 1, z);
                uv[0] = new Vector2(u0, v0); uv[1] = new Vector2(u0, v1);
                uv[2] = new Vector2(u1, v1); uv[3] = new Vector2(u1, v0);
            }
            else if (normal.Y == -1) // Нижняя (-Y)
            {
                v[0] = new Vector3(x, y, z); v[1] = new Vector3(x + 1, y, z);
                v[2] = new Vector3(x + 1, y, z + 1); v[3] = new Vector3(x, y, z + 1);
                uv[0] = new Vector2(u0, v0); uv[1] = new Vector2(u1, v0);
                uv[2] = new Vector2(u1, v1); uv[3] = new Vector2(u0, v1);
            }
            else if (normal.Z == 1) // Передняя (+Z)
            {
                v[0] = new Vector3(x, y, z + 1); v[1] = new Vector3(x + 1, y, z + 1);
                v[2] = new Vector3(x + 1, y + 1, z + 1); v[3] = new Vector3(x, y + 1, z + 1);
                uv[0] = new Vector2(u0, v1); uv[1] = new Vector2(u1, v1);
                uv[2] = new Vector2(u1, v0); uv[3] = new Vector2(u0, v0);
            }
            else if (normal.Z == -1) // Задняя (-Z)
            {
                v[0] = new Vector3(x, y, z); v[1] = new Vector3(x, y + 1, z);
                v[2] = new Vector3(x + 1, y + 1, z); v[3] = new Vector3(x + 1, y, z);
                uv[0] = new Vector2(u1, v1); uv[1] = new Vector2(u1, v0);
                uv[2] = new Vector2(u0, v0); uv[3] = new Vector2(u0, v1);
            }

            // Разбиваем квад на 2 треугольника против часовой стрелки
            int[] tri = { 0, 1, 2, 0, 2, 3 };
            for (int i = 0; i < 6; i++)
            {
                int vi = tri[i];
                verts.Add(v[vi].X); verts.Add(v[vi].Y); verts.Add(v[vi].Z);
                uvs.Add(uv[vi].X); uvs.Add(uv[vi].Y);
                norms.Add(normal.X); norms.Add(normal.Y); norms.Add(normal.Z);
            }
        }
    }
}
