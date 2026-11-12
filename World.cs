using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    public class World
    {
        public const int SizeX = 32;
        public const int SizeY = 32;
        public const int SizeZ = 32;

        public readonly BlockType[] Blocks = new BlockType[SizeX * SizeY * SizeZ];
        public Mesh[][] Meshes = new Mesh[9][];
        public bool[][] MeshesUploaded = new bool[9][];
        public Material[][] Materials = new Material[9][];

        private Random rnd = new Random();
        private readonly object _meshLock = new object();

        public int Index(int x, int y, int z) => x + SizeX * (y + SizeY * z);

        public BlockType Get(int x, int y, int z)
        {
            if (x < 0 || y < 0 || z < 0 || x >= SizeX || y >= SizeY || z >= SizeZ) return BlockType.Air;
            return Blocks[Index(x, y, z)];
        }

        public void Set(int x, int y, int z, BlockType type)
        {
            if (x < 0 || y < 0 || z < 0 || x >= SizeX || y >= SizeY || z >= SizeZ) return;
            Blocks[Index(x, y, z)] = type;
        }

        public void Generate()
        {
            Array.Clear(Blocks, 0, Blocks.Length);

            Image noise = GenImagePerlinNoise(SizeX, SizeZ, 0, 0, 0.1f);
            for (int x = 0; x < SizeX; x++)
            {
                for (int z = 0; z < SizeZ; z++)
                {
                    Color pixel = GetImageColor(noise, x, z);
                    int height = (int)((pixel.R / 255.0f) * 15) + 5;

                    for (int y = 0; y < height; y++)
                    {
                        if (y == height - 1) Set(x, y, z, BlockType.Grass);
                        else if (y > height - 4) Set(x, y, z, BlockType.Dirt);
                        else Set(x, y, z, BlockType.Stone);
                    }
                }
            }
            UnloadImage(noise);

            SpawnOreVeins(BlockType.Iron, 7, 16, 2, 3);
            SpawnOreVeins(BlockType.Coal, 12, 18, 2, 4);
            SpawnOreVeins(BlockType.Diamond, 1, 3, 1, 2);
            SpawnTrees(1, 3);

            BakeMeshes();
        }

        public void BakeMeshes()
        {
            lock (_meshLock)
            {
                for (int i = 1; i < 9; i++)
                {
                    if (MeshesUploaded[i] != null)
                    {
                        for (int f = 0; f < 3; f++)
                        {
                            if (MeshesUploaded[i][f])
                            {
                                UnloadMesh(Meshes[i][f]);
                                UnloadMaterial(Materials[i][f]);
                                MeshesUploaded[i][f] = false;
                            }
                        }
                    }
                }

                Meshes = CpuOptimization.BakeWorldMeshes(this);
                MeshesUploaded = new bool[9][];
                Materials = new Material[9][];
                for (int i = 0; i < 9; i++)
                {
                    MeshesUploaded[i] = new bool[3];
                    Materials[i] = new Material[3];
                }
            }
        }

        private void SpawnOreVeins(BlockType type, int minVeins, int maxVeins, int minRadius, int maxRadius)
        {
            int veinCount = rnd.Next(minVeins, maxVeins + 1);
            for (int i = 0; i < veinCount; i++)
            {
                int cx = rnd.Next(2, SizeX - 2);
                int cy = rnd.Next(2, 15);
                int cz = rnd.Next(2, SizeZ - 2);
                int radius = rnd.Next(minRadius, maxRadius + 1);
                int radiusSq = radius * radius;

                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    for (int y = cy - radius; y <= cy + radius; y++)
                    {
                        for (int z = cz - radius; z <= cz + radius; z++)
                        {
                            if (x >= 0 && y >= 0 && z >= 0 && x < SizeX && y < SizeY && z < SizeZ)
                            {
                                int dx = x - cx, dy = y - cy, dz = z - cz;
                                if ((dx * dx + dy * dy + dz * dz) <= radiusSq && rnd.Next(100) < 60)
                                {
                                    BlockType current = Get(x, y, z);
                                    if (current == BlockType.Stone || current == BlockType.Dirt)
                                        Set(x, y, z, type);
                                }
                            }
                        }
                    }
                }
            }
        }

        private void SpawnTrees(int minTrees, int maxTrees)
        {
            int treeCount = rnd.Next(minTrees, maxTrees + 1);
            int spawned = 0;
            int attempts = 0;

            while (spawned < treeCount && attempts < 100)
            {
                attempts++;
                int x = rnd.Next(4, SizeX - 4);
                int z = rnd.Next(4, SizeZ - 4);

                int surfaceY = -1;
                for (int y = SizeY - 1; y >= 0; y--)
                {
                    if (Get(x, y, z) == BlockType.Grass)
                    {
                        surfaceY = y;
                        break;
                    }
                }

                if (surfaceY != -1 && Get(x, surfaceY + 1, z) == BlockType.Air)
                {
                    CreateTree(x, surfaceY + 1, z);
                    spawned++;
                }
            }
        }

        private void CreateTree(int x, int y, int z)
        {
            int trunkHeight = rnd.Next(3, 6);
            for (int i = 0; i < trunkHeight; i++)
                Set(x, y + i, z, BlockType.Wood);

            int leafStartY = y + trunkHeight - 2;
            for (int lx = x - 2; lx <= x + 2; lx++)
            {
                for (int ly = leafStartY; ly <= leafStartY + 2; ly++)
                {
                    for (int lz = z - 2; lz <= z + 2; lz++)
                    {
                        if (lx >= 0 && ly >= 0 && lz >= 0 && lx < SizeX && ly < SizeY && lz < SizeZ)
                        {
                            int dx = lx - x, dy = ly - (leafStartY + 1), dz = lz - z;
                            if ((dx * dx + dy * dy + dz * dz) <= 6 && Get(lx, ly, lz) == BlockType.Air)
                                Set(lx, ly, lz, BlockType.Leaves);
                        }
                    }
                }
            }
        }

        public float GetSpawnHeight(float x, float z)
        {
            int ix = (int)Math.Clamp(x, 0, SizeX - 1);
            int iz = (int)Math.Clamp(z, 0, SizeZ - 1);

            for (int y = SizeY - 1; y >= 0; y--)
                if (Get(ix, y, iz) != BlockType.Air) return y + 1.0f;

            return 0;
        }

        public void Draw()
        {
            lock (_meshLock)
            {
                for (int i = 1; i < 9; i++)
                {
                    BlockTextures bt = Block.GetTexture((BlockType)i);

                    // 0 - Top
                    if (Meshes[i][0].VertexCount > 0)
                    {
                        if (!MeshesUploaded[i][0])
                        {
                            Materials[i][0] = LoadMaterialDefault();
                            unsafe { Materials[i][0].Maps[(int)MaterialMapIndex.Diffuse].Texture = bt.Top; }
                            MeshesUploaded[i][0] = true;
                        }
                        DrawMesh(Meshes[i][0], Materials[i][0], Matrix4x4.Identity);
                    }

                    // 1 - Bottom
                    if (Meshes[i][1].VertexCount > 0)
                    {
                        if (!MeshesUploaded[i][1])
                        {
                            Materials[i][1] = LoadMaterialDefault();
                            unsafe { Materials[i][1].Maps[(int)MaterialMapIndex.Diffuse].Texture = bt.Bottom; }
                            MeshesUploaded[i][1] = true;
                        }
                        DrawMesh(Meshes[i][1], Materials[i][1], Matrix4x4.Identity);
                    }

                    // 2 - Sides
                    if (Meshes[i][2].VertexCount > 0)
                    {
                        if (!MeshesUploaded[i][2])
                        {
                            Materials[i][2] = LoadMaterialDefault();
                            unsafe { Materials[i][2].Maps[(int)MaterialMapIndex.Diffuse].Texture = bt.Front; }
                            MeshesUploaded[i][2] = true;
                        }
                        DrawMesh(Meshes[i][2], Materials[i][2], Matrix4x4.Identity);
                    }
                }
            }
        }
    }
}