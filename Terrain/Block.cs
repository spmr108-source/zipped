using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// Типы воксельных блоков в мире.
    /// </summary>
    public enum BlockType : byte
    {
        Air = 0, Stone, Dirt, Grass, Wood, Leaves, Iron, Coal, Diamond
    }

    /// <summary>
    /// Набор 2D-текстур для всех шести граней одного типа блока.
    /// </summary>
    public class BlockTextures
    {
        public Texture2D Top;
        public Texture2D Bottom;
        public Texture2D Front;
        public Texture2D Back;
        public Texture2D Right;
        public Texture2D Left;
    }

    /// <summary>
    /// Реестр и загрузчик 8-битных текстур блоков с кастомными настройками мипмапов OpenGL.
    /// </summary>
    public static class Block
    {
        public static Dictionary<BlockType, BlockTextures> Textures = new Dictionary<BlockType, BlockTextures>();

        // Константы OpenGL для ручного ограничения уровней мипмапов (8x8 -> 4x4)
        private const uint GL_TEXTURE_2D = 0x0DE1;
        private const uint GL_TEXTURE_MAX_LEVEL = 0x813D;
        private const uint GL_TEXTURE_MIN_FILTER = 0x2801;
        private const uint GL_TEXTURE_MAG_FILTER = 0x2800;
        private const int GL_NEAREST = 0x2600;
        private const int GL_NEAREST_MIPMAP_LINEAR = 0x2702;

        [DllImport("opengl32.dll")]
        private static extern void glBindTexture(uint target, uint texture);

        [DllImport("opengl32.dll")]
        private static extern void glTexParameteri(uint target, uint pname, int param);

        /// <summary>
        /// Загружает текстуры из папки textures/blocks/<имя_блока>/ для всех типов из BlockType.
        /// Если какая-то грань отсутствует, подставляет Top или Front как запасную.
        /// </summary>
        public static void LoadTextures()
        {
            string baseFolder = Path.Combine(AppContext.BaseDirectory, "textures", "blocks");
            if (!Directory.Exists(baseFolder)) return;

            foreach (BlockType type in Enum.GetValues(typeof(BlockType)))
            {
                if (type == BlockType.Air) continue;
                string baseName = type.ToString().ToLower();
                string blockDir = FindDirectoryIgnoreCase(baseFolder, baseName);
                if (blockDir == null) continue;

                BlockTextures bt = new BlockTextures();
                bt.Top = TryLoadTexture(blockDir, "top.bmp");
                bt.Bottom = TryLoadTexture(blockDir, "bottom.bmp");
                bt.Front = TryLoadTexture(blockDir, "front.bmp");
                bt.Back = TryLoadTexture(blockDir, "back.bmp");
                bt.Right = TryLoadTexture(blockDir, "right.bmp");
                bt.Left = TryLoadTexture(blockDir, "left.bmp");

                // Заполнение недостающих граней базовой текстурой
                Texture2D fallback = bt.Top.Id != 0 ? bt.Top : (bt.Front.Id != 0 ? bt.Front : new Texture2D());
                if (bt.Top.Id == 0) bt.Top = fallback;
                if (bt.Bottom.Id == 0) bt.Bottom = fallback;
                if (bt.Front.Id == 0) bt.Front = fallback;
                if (bt.Back.Id == 0) bt.Back = fallback;
                if (bt.Right.Id == 0) bt.Right = fallback;
                if (bt.Left.Id == 0) bt.Left = fallback;

                Textures[type] = bt;
            }
        }

        /// <summary>
        /// Возвращает текстуры блока. Если текстура не найдена, генерирует заглушку цвета Magenta 8x8.
        /// </summary>
        public static BlockTextures GetTexture(BlockType type)
        {
            if (Textures.TryGetValue(type, out BlockTextures bt)) return bt;

            Image img = GenImageColor(8, 8, Color.Magenta);
            Texture2D tex = LoadTextureFromImage(img);
            SetTextureFilter(tex, TextureFilter.Point);
            UnloadImage(img);
            return new BlockTextures { Top = tex, Bottom = tex, Front = tex, Back = tex, Right = tex, Left = tex };
        }

        private static string FindDirectoryIgnoreCase(string parentDir, string targetName)
        {
            foreach (string dir in Directory.GetDirectories(parentDir))
                if (Path.GetFileName(dir).Equals(targetName, StringComparison.OrdinalIgnoreCase)) return dir;
            return null;
        }

        /// <summary>
        /// Загружает .bmp файл (без учета регистра имени) и настраивает мипмапы:
        /// уровень 0 (8x8) и уровень 1 (4x4) без размытия в 2x2 и 1x1.
        /// </summary>
        private static Texture2D TryLoadTexture(string folder, string fileName)
        {
            string fullPath = null;
            string path = Path.Combine(folder, fileName);

            if (File.Exists(path))
            {
                fullPath = path;
            }
            else
            {
                foreach (string file in Directory.GetFiles(folder))
                {
                    if (Path.GetFileName(file).Equals(fileName, StringComparison.OrdinalIgnoreCase))
                    {
                        fullPath = file;
                        break;
                    }
                }
            }

            if (fullPath == null) return new Texture2D();

            Texture2D tex = LoadTexture(fullPath);
            if (tex.Id != 0)
            {
                GenTextureMipmaps(ref tex);

                glBindTexture(GL_TEXTURE_2D, tex.Id);
                glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAX_LEVEL, 1); // Ограничиваем цепочку до 4x4
                glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST); // Жесткий 8-битный пиксель вблизи
                glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST_MIPMAP_LINEAR); // Плавный переход 8x8 -> 4x4
                glBindTexture(GL_TEXTURE_2D, 0);
            }
            return tex;
        }

        /// <summary>
        /// Выгружает все текстуры блоков из видеопамяти при закрытии игры.
        /// </summary>
        public static void UnloadTextures()
        {
            foreach (var bt in Textures.Values)
            {
                if (bt.Top.Id != 0) UnloadTexture(bt.Top);
                if (bt.Bottom.Id != 0 && bt.Bottom.Id != bt.Top.Id) UnloadTexture(bt.Bottom);
                if (bt.Front.Id != 0 && bt.Front.Id != bt.Top.Id) UnloadTexture(bt.Front);
                if (bt.Back.Id != 0 && bt.Back.Id != bt.Top.Id) UnloadTexture(bt.Back);
                if (bt.Right.Id != 0 && bt.Right.Id != bt.Top.Id) UnloadTexture(bt.Right);
                if (bt.Left.Id != 0 && bt.Left.Id != bt.Top.Id) UnloadTexture(bt.Left);
            }
            Textures.Clear();
        }
    }
}
