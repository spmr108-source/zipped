using Raylib_cs;
using System;
using System.Numerics;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// Воксельный мир размером 32x32x32: хранит массив блоков, генерирует ландшафт
    /// и управляет сгруппированными мешами и материалами для отрисовки.
    /// </summary>
    public class World
    {
        public const int SizeX = 32;
        public const int SizeY = 32;
        public const int SizeZ = 32;

        /// <summary>Одномерный массив всех блоков мира (X + SizeX * (Y + SizeY * Z)).</summary>
        public BlockType[] Blocks = new BlockType[SizeX * SizeY * SizeZ];

        /// <summary>
        /// Сгруппированные меши мира: [индекс BlockType (1..8)][группа граней: 0=Top, 1=Bottom, 2=Sides].
        /// </summary>
        public Mesh[][] Meshes = new Mesh[9][];
        public Material[][] Materials = new Material[9][];
        public bool[][] MeshesUploaded = new bool[9][];

        private readonly object _meshLock = new object();

        public World()
        {
            for (int i = 0; i < 9; i++)
            {
                Meshes[i] = new Mesh[3];
                MeshesUploaded[i] = new bool[3];
                Materials[i] = new Material[3];
            }
        }

        /// <summary>Переводит 3D-координаты (x, y, z) в индекс одномерного массива Blocks.</summary>
        public int Index(int x, int y, int z) => x + SizeX * (y + SizeY * z);

        /// <summary>Безопасно возвращает тип блока по координатам (за пределами мира возвращает Air).</summary>
        public BlockType Get(int x, int y, int z)
        {
            if (x < 0 || y < 0 || z < 0 || x >= SizeX || y >= SizeY || z >= SizeZ) return BlockType.Air;
            return Blocks[Index(x, y, z)];
        }

        /// <summary>Безопасно устанавливает тип блока по координатам.</summary>
        public void Set(int x, int y, int z, BlockType type)
        {
            if (x < 0 || y < 0 || z < 0 || x >= SizeX || y >= SizeY || z >= SizeZ) return;
            Blocks[Index(x, y, z)] = type;
        }

        /// <summary>
        /// Генерирует данные ландшафта (шум Перлина, слои земли/камня, руды и деревья).
        /// Внимание: из-за работы с Image Raylib вызывается только в основном потоке либо с синхронизацией.
        /// </summary>
        public unsafe BlockType[] GenerateData()
        {
            BlockType[] newBlocks = new BlockType[SizeX * SizeY * SizeZ];
            Random localRnd = new Random();

            // Генерация карты высот по шуму Перлина
            Image noise = GenImagePerlinNoise(SizeX, SizeZ, 0, 0, 0.1f);
            for (int x = 0; x < SizeX; x++)
            {
                for (int z = 0; z < SizeZ; z++)
                {
                    Color pixel = GetImageColor(noise, x, z);
                    int height = (int)((pixel.R / 255.0f) * 15) + 5;

                    for (int y = 0; y < height; y++)
                    {
                        int idx = x + SizeX * (y + SizeY * z);
                        if (y == height - 1) newBlocks[idx] = BlockType.Grass;
                        else if (y > height - 4) newBlocks[idx] = BlockType.Dirt;
                        else newBlocks[idx] = BlockType.Stone;
                    }
                }
            }
            UnloadImage(noise);

            // Генерация залежей руд и деревьев поверх рельефа
            SpawnOreVeinsLocal(newBlocks, BlockType.Iron, 7, 16, localRnd);
            SpawnOreVeinsLocal(newBlocks, BlockType.Coal, 12, 18, localRnd);
            SpawnOreVeinsLocal(newBlocks, BlockType.Diamond, 1, 3, localRnd);
            SpawnTreesLocal(newBlocks, 1, 3, localRnd);

            return newBlocks;
        }

        /// <summary>Создает сферические жилы указанной руды в толще камня и земли.</summary>
        private void SpawnOreVeinsLocal(BlockType[] blocks, BlockType type, int min, int max, Random r)
        {
            int count = r.Next(min, max + 1);
            for (int i = 0; i < count; i++)
            {
                int cx = r.Next(2, SizeX - 2);
                int cy = r.Next(2, 15);
                int cz = r.Next(2, SizeZ - 2);
                int radius = r.Next(2, 4);
                int rSq = radius * radius;

                for (int x = cx - radius; x <= cx + radius; x++)
                    for (int y = cy - radius; y <= cy + radius; y++)
                        for (int z = cz - radius; z <= cz + radius; z++)
                        {
                            if (x < 0 || y < 0 || z < 0 || x >= SizeX || y >= SizeY || z >= SizeZ) continue;
                            int dx = x - cx, dy = y - cy, dz = z - cz;
                            if (dx * dx + dy * dy + dz * dz <= rSq && r.Next(100) < 60)
                            {
                                int idx = x + SizeX * (y + SizeY * z);
                                if (blocks[idx] == BlockType.Stone || blocks[idx] == BlockType.Dirt)
                                    blocks[idx] = type;
                            }
                        }
            }
        }

        /// <summary>Размещает деревья (ствол из Wood и крону из Leaves) на блоках травы.</summary>
        private void SpawnTreesLocal(BlockType[] blocks, int min, int max, Random r)
        {
            int count = r.Next(min, max + 1);
            int spawned = 0;
            int attempts = 0;

            while (spawned < count && attempts < 200)
            {
                attempts++;
                int x = r.Next(4, SizeX - 4);
                int z = r.Next(4, SizeZ - 4);

                int surfaceY = -1;
                for (int y = SizeY - 1; y >= 0; y--)
                {
                    int idx = x + SizeX * (y + SizeY * z);
                    if (blocks[idx] == BlockType.Grass) { surfaceY = y; break; }
                }

                if (surfaceY == -1) continue;

                // Проверяем, хватает ли свободного места по высоте для ствола и кроны
                bool canPlace = true;
                int trunkHeight = r.Next(4, 6);
                for (int h = 1; h <= trunkHeight + 2; h++)
                {
                    int cy = surfaceY + h;
                    if (cy >= SizeY) { canPlace = false; break; }
                    int idx = x + SizeX * (cy + SizeY * z);
                    if (blocks[idx] != BlockType.Air) { canPlace = false; break; }
                }

                if (!canPlace) continue;

                // Ствол
                for (int h = 1; h <= trunkHeight; h++)
                {
                    int idx = x + SizeX * ((surfaceY + h) + SizeY * z);
                    blocks[idx] = BlockType.Wood;
                }

                // Сферическая крона из листвы
                int leafStart = surfaceY + trunkHeight - 1;
                for (int lx = x - 2; lx <= x + 2; lx++)
                    for (int ly = leafStart; ly <= leafStart + 2; ly++)
                        for (int lz = z - 2; lz <= z + 2; lz++)
                        {
                            if (lx < 0 || ly < 0 || lz < 0 || lx >= SizeX || ly >= SizeY || lz >= SizeZ) continue;
                            int dx = lx - x, dy = ly - (leafStart + 1), dz = lz - z;
                            if (dx * dx + dy * dy + dz * dz <= 6)
                            {
                                int idx = lx + SizeX * (ly + SizeY * lz);
                                if (blocks[idx] == BlockType.Air || blocks[idx] == BlockType.Wood)
                                    blocks[idx] = BlockType.Leaves;
                            }
                        }
                spawned++;
            }
        }

        /// <summary>
        /// Применяет новый массив блоков, выгружает старые меши и запекает новую геометрию через CpuOptimization.
        /// Вызывается строго в главном потоке (OpenGL context).
        /// </summary>
        public unsafe void ApplyGeneratedData(BlockType[] newBlocks)
        {
            lock (_meshLock)
            {
                for (int i = 0; i < 9; i++)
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

                Blocks = newBlocks;
                Meshes = CpuOptimization.BakeWorldMeshes(this);

                // Назначаем материалы и текстуры (Top, Bottom, Front) для каждого типа блока
                for (int i = 1; i < 9; i++)
                {
                    BlockTextures bt = Block.GetTexture((BlockType)i);

                    for (int f = 0; f < 3; f++)
                    {
                        if (Meshes[i][f].VertexCount > 0)
                        {
                            Materials[i][f] = LoadMaterialDefault();
                            Texture2D tex = f == 0 ? bt.Top : (f == 1 ? bt.Bottom : bt.Front);
                            Materials[i][f].Maps[(int)MaterialMapIndex.Diffuse].Texture = tex;
                            MeshesUploaded[i][f] = true;
                        }
                    }
                }
            }
        }

        /// <summary>Возвращает Y-координату верхней поверхности в точке (x, z) для спавна игрока.</summary>
        public float GetSpawnHeight(float x, float z)
        {
            int ix = (int)Math.Clamp(x, 0, SizeX - 1);
            int iz = (int)Math.Clamp(z, 0, SizeZ - 1);
            for (int y = SizeY - 1; y >= 0; y--)
                if (Get(ix, y, iz) != BlockType.Air) return y + 1.0f;
            return 0;
        }

        /// <summary>Отрисовывает все загруженные меши мира в 3D-сцене.</summary>
        public void Draw()
        {
            for (int i = 1; i < 9; i++)
            {
                if (MeshesUploaded[i][0]) DrawMesh(Meshes[i][0], Materials[i][0], Matrix4x4.Identity);
                if (MeshesUploaded[i][1]) DrawMesh(Meshes[i][1], Materials[i][1], Matrix4x4.Identity);
                if (MeshesUploaded[i][2]) DrawMesh(Meshes[i][2], Materials[i][2], Matrix4x4.Identity);
            }
        }
    }
}