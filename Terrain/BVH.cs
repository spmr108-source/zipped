using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace zipped
{
    /// <summary>
    /// Упрощенная структура ограничивающих объемов (Bounding Volume Hierarchy) для воксельного мира.
    /// Используется как задел под быстрый рейкаст и отсечение пустых областей.
    /// </summary>
    public class BVH
    {
        public class Node
        {
            public BoundingBox Bounds;
            public List<int> BlockIndices = new List<int>();
        }

        public Node Root;

        /// <summary>
        /// Строит корневой узел BVH по одномерному массиву блоков мира и собирает индексы всех твердых блоков.
        /// </summary>
        public static BVH Build(BlockType[] blocks, int sizeX, int sizeY, int sizeZ)
        {
            BVH bvh = new BVH();
            bvh.Root = new Node();
            bvh.Root.Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(sizeX, sizeY, sizeZ));

            for (int i = 0; i < blocks.Length; i++)
                if (blocks[i] != BlockType.Air) bvh.Root.BlockIndices.Add(i);

            return bvh;
        }
    }
}
