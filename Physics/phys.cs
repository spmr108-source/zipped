using System;
using System.Numerics;

namespace zipped
{
    /// <summary>
    /// Базовая AABB-физика коллизий сущностей с воксельным миром.
    /// </summary>
    /// <remarks>
    /// ВНИМАНИЕ: Это временная реализация физики на CPU.
    /// В будущем этот модуль будет полностью вырезан и заменен на внешнюю .dll библиотеку (нативная / GPU-физика на OpenGL 4.5).
    /// Не завязывайте новую сложную логику напрямую на внутренности этого класса.
    /// </remarks>
    public static class Phys
    {
        // TODO: Заменить на интеграцию с внешней .dll библиотекой физики
        public const float Gravity = -20.0f;
        public const float JumpForce = 7.5f;
        public const float PlayerRadius = 0.3f;

        /// <summary>
        /// Проверяет пересечение AABB-хитбокса (с центром в X/Z, основанием в Y и высотой height)
        /// с любым твердым блоком в воксельном мире.
        /// </summary>
        public static bool CheckCollision(World world, float x, float y, float z, float height)
        {
            float minX = x - PlayerRadius;
            float maxX = x + PlayerRadius;
            float minY = y;
            float maxY = y + height;
            float minZ = z - PlayerRadius;
            float maxZ = z + PlayerRadius;

            // Перебираем только те целочисленные координаты блоков, которые попадают в границы AABB
            for (int bx = (int)Math.Floor(minX); bx <= (int)Math.Floor(maxX); bx++)
            {
                for (int by = (int)Math.Floor(minY); by <= (int)Math.Floor(maxY); by++)
                {
                    for (int bz = (int)Math.Floor(minZ); bz <= (int)Math.Floor(maxZ); bz++)
                    {
                        if (world.Get(bx, by, bz) != BlockType.Air)
                        {
                            // Стандартная проверка пересечения двух AABB (хитбокса сущности и куба блока 1x1x1)
                            if (minX < bx + 1 && maxX > bx &&
                                minY < by + 1 && maxY > by &&
                                minZ < bz + 1 && maxZ > bz)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Проверяет, стоит ли сущность на твердой поверхности (проверка тонкого среза на 0.1 единицы ниже ног).
        /// </summary>
        public static bool IsGrounded(World world, float x, float y, float z)
        {
            return CheckCollision(world, x, y - 0.1f, z, 0.0f);
        }
    }
}
