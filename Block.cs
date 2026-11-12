using System;
using System.Collections.Generic;
using System.IO;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    public enum BlockType : byte
    {
        Air = 0, Stone, Dirt, Grass, Wood, Leaves, Iron, Coal, Diamond
    }

    public class BlockTextures
    {
        public Texture2D Top;
        public Texture2D Bottom;
        public Texture2D Front;
        public Texture2D Back;
        public Texture2D Right;
        public Texture2D Left;
    }

    public static class Block
    {
        public static Dictionary<BlockType, BlockTextures> Textures = new Dictionary<BlockType, BlockTextures>();

        public static void LoadTextures()
        {
            string baseFolder = Path.Combine(AppContext.BaseDirectory, "textures", "blocks");

            if (!Directory.Exists(baseFolder))
            {
                Console.WriteLine($"ОШИБКА: Папка '{baseFolder}' не найдена!");
                return;
            }

            foreach (BlockType type in Enum.GetValues(typeof(BlockType)))
            {
                if (type == BlockType.Air) continue;

                string baseName = type.ToString().ToLower();
                string blockDir = FindDirectoryIgnoreCase(baseFolder, baseName);

                if (blockDir == null)
                {
                    Console.WriteLine($"[ОШИБКА] Не найдена папка '{baseName}'. Ставлю заглушку.");
                    Textures[type] = CreateDebugTexture();
                    continue;
                }

                BlockTextures bt = new BlockTextures();

                // Ищем .bmp файлы
                bt.Top = TryLoadTexture(blockDir, "top.bmp");
                bt.Bottom = TryLoadTexture(blockDir, "bottom.bmp");
                bt.Front = TryLoadTexture(blockDir, "front.bmp");
                bt.Back = TryLoadTexture(blockDir, "back.bmp");
                bt.Right = TryLoadTexture(blockDir, "right.bmp");
                bt.Left = TryLoadTexture(blockDir, "left.bmp");

                // Если чего-то нет, подставляем то, что есть
                Texture2D fallback = bt.Top.Id != 0 ? bt.Top : (bt.Front.Id != 0 ? bt.Front : bt.Bottom);
                if (bt.Top.Id == 0) bt.Top = fallback;
                if (bt.Bottom.Id == 0) bt.Bottom = fallback;
                if (bt.Front.Id == 0) bt.Front = fallback;
                if (bt.Back.Id == 0) bt.Back = fallback;
                if (bt.Right.Id == 0) bt.Right = fallback;
                if (bt.Left.Id == 0) bt.Left = fallback;

                if (bt.Top.Id == 0)
                {
                    Console.WriteLine($"[ОШИБКА] В папке '{blockDir}' нет картинок. Ставлю заглушку.");
                    Textures[type] = CreateDebugTexture();
                }
                else
                {
                    Textures[type] = bt;
                    Console.WriteLine($"[OK] Загружен блок: {baseName}");
                }
            }
        }

        private static string FindDirectoryIgnoreCase(string parentDir, string targetName)
        {
            foreach (string dir in Directory.GetDirectories(parentDir))
                if (Path.GetFileName(dir).Equals(targetName, StringComparison.OrdinalIgnoreCase)) return dir;
            return null;
        }

        private static Texture2D TryLoadTexture(string folder, string fileName)
        {
            string path = Path.Combine(folder, fileName);
            if (File.Exists(path)) return LoadTexture(path);

            // На случай, если файл назван с большой буквы
            foreach (string file in Directory.GetFiles(folder))
                if (Path.GetFileName(file).Equals(fileName, StringComparison.OrdinalIgnoreCase)) return LoadTexture(file);

            return new Texture2D();
        }

        private static BlockTextures CreateDebugTexture()
        {
            Image img = GenImageColor(16, 16, Color.Magenta);
            Texture2D tex = LoadTextureFromImage(img);
            UnloadImage(img);
            return new BlockTextures { Top = tex, Bottom = tex, Front = tex, Back = tex, Right = tex, Left = tex };
        }

        public static BlockTextures GetTexture(BlockType type)
        {
            if (Textures.TryGetValue(type, out BlockTextures bt)) return bt;
            return CreateDebugTexture();
        }

        public static void UnloadTextures()
        {
            HashSet<uint> uniqueIds = new HashSet<uint>();
            foreach (var bt in Textures.Values)
            {
                if (bt.Top.Id != 0) uniqueIds.Add(bt.Top.Id);
                if (bt.Bottom.Id != 0) uniqueIds.Add(bt.Bottom.Id);
                if (bt.Front.Id != 0) uniqueIds.Add(bt.Front.Id);
                if (bt.Back.Id != 0) uniqueIds.Add(bt.Back.Id);
                if (bt.Right.Id != 0) uniqueIds.Add(bt.Right.Id);
                if (bt.Left.Id != 0) uniqueIds.Add(bt.Left.Id);
            }
            foreach (uint id in uniqueIds) UnloadTexture(new Texture2D { Id = id });
            Textures.Clear();
        }
    }
}