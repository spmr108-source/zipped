using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    public static class CpuOptimization
    {
        // Возвращаем 3 меша на каждый тип блока:
        // [0] - Top, [1] - Bottom, [2] - Side (Front, Back, Left, Right)
        public static unsafe Mesh[][] BakeWorldMeshes(World world)
        {
            Mesh[][] meshes = new Mesh[9][];
            int[][] counts = new int[9][];

            for (int i = 0; i < 9; i++)
            {
                meshes[i] = new Mesh[3];
                counts[i] = new int[3];
            }

            // 1. Считаем количество граней
            for (int x = 0; x < World.SizeX; x++)
            {
                for (int y = 0; y < World.SizeY; y++)
                {
                    for (int z = 0; z < World.SizeZ; z++)
                    {
                        BlockType type = world.Get(x, y, z);
                        if (type == BlockType.Air) continue;
                        int idx = (int)type;

                        if (world.Get(x, y + 1, z) == BlockType.Air) counts[idx][0] += 6; // Top
                        if (world.Get(x, y - 1, z) == BlockType.Air) counts[idx][1] += 6; // Bottom

                        if (world.Get(x + 1, y, z) == BlockType.Air) counts[idx][2] += 6; // Right
                        if (world.Get(x - 1, y, z) == BlockType.Air) counts[idx][2] += 6; // Left
                        if (world.Get(x, y, z + 1) == BlockType.Air) counts[idx][2] += 6; // Front
                        if (world.Get(x, y, z - 1) == BlockType.Air) counts[idx][2] += 6; // Back
                    }
                }
            }

            // 2. Выделяем память
            for (int i = 1; i < 9; i++)
            {
                for (int f = 0; f < 3; f++)
                {
                    if (counts[i][f] == 0) continue;

                    meshes[i][f] = new Mesh();
                    meshes[i][f].VertexCount = counts[i][f];
                    meshes[i][f].TriangleCount = counts[i][f] / 3;
                    meshes[i][f].VaoId = 0;
                    meshes[i][f].VboId = null;

                    meshes[i][f].Vertices = (float*)MemAlloc((uint)counts[i][f] * 3 * sizeof(float));
                    meshes[i][f].TexCoords = (float*)MemAlloc((uint)counts[i][f] * 2 * sizeof(float));
                    meshes[i][f].Normals = (float*)MemAlloc((uint)counts[i][f] * 3 * sizeof(float));
                }
            }

            // 3. Заполняем
            int[][] offsets = new int[9][];
            for (int i = 0; i < 9; i++) offsets[i] = new int[3];

            for (int x = 0; x < World.SizeX; x++)
            {
                for (int y = 0; y < World.SizeY; y++)
                {
                    for (int z = 0; z < World.SizeZ; z++)
                    {
                        BlockType type = world.Get(x, y, z);
                        if (type == BlockType.Air) continue;
                        int idx = (int)type;

                        if (world.Get(x, y + 1, z) == BlockType.Air) AddFace(ref meshes[idx][0], ref offsets[idx][0], x, y, z, new Vector3(0, 1, 0), false);
                        if (world.Get(x, y - 1, z) == BlockType.Air) AddFace(ref meshes[idx][1], ref offsets[idx][1], x, y, z, new Vector3(0, -1, 0), false);

                        if (world.Get(x + 1, y, z) == BlockType.Air) AddFace(ref meshes[idx][2], ref offsets[idx][2], x, y, z, new Vector3(1, 0, 0), true);
                        if (world.Get(x - 1, y, z) == BlockType.Air) AddFace(ref meshes[idx][2], ref offsets[idx][2], x, y, z, new Vector3(-1, 0, 0), true);
                        if (world.Get(x, y, z + 1) == BlockType.Air) AddFace(ref meshes[idx][2], ref offsets[idx][2], x, y, z, new Vector3(0, 0, 1), true);
                        if (world.Get(x, y, z - 1) == BlockType.Air) AddFace(ref meshes[idx][2], ref offsets[idx][2], x, y, z, new Vector3(0, 0, -1), true);
                    }
                }
            }

            // 4. Загружаем в GPU
            for (int i = 1; i < 9; i++)
            {
                for (int f = 0; f < 3; f++)
                {
                    if (counts[i][f] > 0) UploadMesh(ref meshes[i][f], false);
                }
            }

            return meshes;
        }

        // isSide = true для боковых граней (чтобы крутить текстуру правильно)
        public static unsafe void AddFace(ref Mesh mesh, ref int offset, int x, int y, int z, Vector3 normal, bool isSide)
        {
            Vector3[] verts = new Vector3[4];
            Vector2[] uvs = new Vector2[4];

            if (normal.X == 1) // Правая
            {
                verts[0] = new Vector3(x + 1, y, z); verts[1] = new Vector3(x + 1, y + 1, z);
                verts[2] = new Vector3(x + 1, y + 1, z + 1); verts[3] = new Vector3(x + 1, y, z + 1);
                uvs[0] = new Vector2(0, 1); uvs[1] = new Vector2(0, 0); uvs[2] = new Vector2(1, 0); uvs[3] = new Vector2(1, 1);
            }
            else if (normal.X == -1) // Левая
            {
                verts[0] = new Vector3(x, y, z); verts[1] = new Vector3(x, y, z + 1);
                verts[2] = new Vector3(x, y + 1, z + 1); verts[3] = new Vector3(x, y + 1, z);
                uvs[0] = new Vector2(0, 1); uvs[1] = new Vector2(1, 1); uvs[2] = new Vector2(1, 0); uvs[3] = new Vector2(0, 0);
            }
            else if (normal.Y == 1) // Верхняя
            {
                verts[0] = new Vector3(x, y + 1, z); verts[1] = new Vector3(x, y + 1, z + 1);
                verts[2] = new Vector3(x + 1, y + 1, z + 1); verts[3] = new Vector3(x + 1, y + 1, z);
                uvs[0] = new Vector2(0, 0); uvs[1] = new Vector2(0, 1); uvs[2] = new Vector2(1, 1); uvs[3] = new Vector2(1, 0);
            }
            else if (normal.Y == -1) // Нижняя
            {
                verts[0] = new Vector3(x, y, z); verts[1] = new Vector3(x + 1, y, z);
                verts[2] = new Vector3(x + 1, y, z + 1); verts[3] = new Vector3(x, y, z + 1);
                uvs[0] = new Vector2(0, 0); uvs[1] = new Vector2(1, 0); uvs[2] = new Vector2(1, 1); uvs[3] = new Vector2(0, 1);
            }
            else if (normal.Z == 1) // Передняя
            {
                verts[0] = new Vector3(x, y, z + 1); verts[1] = new Vector3(x + 1, y, z + 1);
                verts[2] = new Vector3(x + 1, y + 1, z + 1); verts[3] = new Vector3(x, y + 1, z + 1);
                uvs[0] = new Vector2(0, 1); uvs[1] = new Vector2(1, 1); uvs[2] = new Vector2(1, 0); uvs[3] = new Vector2(0, 0);
            }
            else if (normal.Z == -1) // Задняя
            {
                verts[0] = new Vector3(x, y, z); verts[1] = new Vector3(x, y + 1, z);
                verts[2] = new Vector3(x + 1, y + 1, z); verts[3] = new Vector3(x + 1, y, z);
                uvs[0] = new Vector2(1, 1); uvs[1] = new Vector2(1, 0); uvs[2] = new Vector2(0, 0); uvs[3] = new Vector2(0, 1);
            }

            int[] triIndices = { 0, 1, 2, 0, 2, 3 };
            for (int i = 0; i < 6; i++)
            {
                int vi = triIndices[i];
                mesh.Vertices[(offset + i) * 3 + 0] = verts[vi].X;
                mesh.Vertices[(offset + i) * 3 + 1] = verts[vi].Y;
                mesh.Vertices[(offset + i) * 3 + 2] = verts[vi].Z;
                mesh.Normals[(offset + i) * 3 + 0] = normal.X;
                mesh.Normals[(offset + i) * 3 + 1] = normal.Y;
                mesh.Normals[(offset + i) * 3 + 2] = normal.Z;
                mesh.TexCoords[(offset + i) * 2 + 0] = uvs[vi].X;
                mesh.TexCoords[(offset + i) * 2 + 1] = uvs[vi].Y;
            }
            offset += 6;
        }
    }
}