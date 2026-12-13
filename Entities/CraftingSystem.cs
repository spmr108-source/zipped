using System;
using System.Collections.Generic;
using System.Linq;

namespace zipped
{
    /// <summary>
    /// Рецепт крафта в стиле Minecraft: задается строковой матрицей (до 3x3) и легендой символов.
    /// Автоматически обрезает пустые края шаблона, чтобы рецепт срабатывал в любом месте сетки (2x2 или 3x3).
    /// </summary>
    public class CraftingRecipe
    {
        public int ResultItemId { get; }
        public int ResultCount { get; }
        public int Width { get; }
        public int Height { get; }
        public int[,] Grid { get; }

        /// <summary>
        /// Создает рецепт по строковому шаблону.
        /// Пример: rows = new[] { "eee", "fif", "fif" }, legend = "e - 3; i - 101; f - 0".
        /// </summary>
        public CraftingRecipe(int resultItemId, int resultCount, string[] rows, string legend)
        {
            ResultItemId = resultItemId;
            ResultCount = resultCount;

            // Разбираем легенду формата "символ - ID_предмета"
            var map = new Dictionary<char, int> { [' '] = 0 };
            foreach (var part in legend.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('-', StringSplitOptions.TrimEntries);
                if (kv.Length == 2 && kv[0].Length == 1 && int.TryParse(kv[1], out int id))
                    map[kv[0][0]] = id;
            }

            int rawH = rows.Length;
            int rawW = rows.Max(r => r.Length);
            int[,] raw = new int[rawH, rawW];

            // Находим минимальный ограничивающий прямоугольник непустых ячеек (bounding box рецепта)
            int minR = rawH, maxR = -1, minC = rawW, maxC = -1;
            for (int r = 0; r < rawH; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    int id = map.TryGetValue(rows[r][c], out int val) ? val : 0;
                    raw[r, c] = id;
                    if (id != 0)
                    {
                        if (r < minR) minR = r;
                        if (r > maxR) maxR = r;
                        if (c < minC) minC = c;
                        if (c > maxC) maxC = c;
                    }
                }
            }

            if (maxR == -1)
            {
                Width = Height = 0;
                Grid = new int[0, 0];
                return;
            }

            // Сохраняем только компактный шаблон без лишних пустых строк и столбцов
            Height = maxR - minR + 1;
            Width = maxC - minC + 1;
            Grid = new int[Height, Width];

            for (int r = 0; r < Height; r++)
                for (int c = 0; c < Width; c++)
                    Grid[r, c] = raw[minR + r, minC + c];
        }

        /// <summary>
        /// Проверяет, совпадает ли рецепт с текущей сеткой крафта (с учетом сдвига по всем доступным позициям).
        /// </summary>
        public bool Matches(ItemStack[] slots, int gridSize)
        {
            if (Width == 0 || Height == 0 || Width > gridSize || Height > gridSize)
                return false;

            for (int offsetR = 0; offsetR <= gridSize - Height; offsetR++)
                for (int offsetC = 0; offsetC <= gridSize - Width; offsetC++)
                    if (CheckAtOffset(slots, gridSize, offsetR, offsetC))
                        return true;

            return false;
        }

        /// <summary>Проверяет точное совпадение шаблона при заданном смещении (offsetR, offsetC).</summary>
        private bool CheckAtOffset(ItemStack[] slots, int gridSize, int offsetR, int offsetC)
        {
            for (int r = 0; r < gridSize; r++)
            {
                for (int c = 0; c < gridSize; c++)
                {
                    int actualId = slots[r * gridSize + c].ItemId;
                    int expectedId = (r >= offsetR && r < offsetR + Height && c >= offsetC && c < offsetC + Width)
                        ? Grid[r - offsetR, c - offsetC]
                        : 0;

                    if (actualId != expectedId)
                        return false;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// Статическая база рецептов крафта.
    /// </summary>
    public static class CraftingSystem
    {
        private static readonly List<CraftingRecipe> _recipes = new();

        static CraftingSystem()
        {
            // i - дерево (1) в любом месте -> 4 доски (100)
            AddRecipe(100, 4, new[]
            {
                "iff",
                "fff",
                "fff"
            }, "i - 1; f - 0");

            // w - доски (100) друг над другом -> 4 палки (101)
            AddRecipe(101, 4, new[]
            {
                "wff",
                "wff",
                "fff"
            }, "w - 100; f - 0");

            // e - камень (3), i - палки (101), f - пустота -> Каменная кирка (102)
            AddRecipe(102, 1, new[]
            {
                "eee",
                "fif",
                "fif"
            }, "e - 3; i - 101; f - 0");
        }

        /// <summary>Регистрирует новый рецепт в системе крафта.</summary>
        public static void AddRecipe(int resultItemId, int resultCount, string[] rows, string legend)
        {
            _recipes.Add(new CraftingRecipe(resultItemId, resultCount, rows, legend));
        }

        /// <summary>Ищет первый подходящий рецепт под текущую сетку крафта и возвращает результат.</summary>
        public static ItemStack FindMatch(ItemStack[] craftGrid, int gridSize)
        {
            foreach (var recipe in _recipes)
            {
                if (recipe.Matches(craftGrid, gridSize))
                    return new ItemStack { ItemId = recipe.ResultItemId, Count = recipe.ResultCount };
            }
            return ItemStack.Empty;
        }
    }
}
