using System;
using System.Numerics;

namespace zipped
{
    public static class Phys
    {
        public static bool CheckCollision(World world, float x, float y, float z, float height, float radius)
        {
            float minX = x - radius;
            float maxX = x + radius;
            float minY = y;
            float maxY = y + height;
            float minZ = z - radius;
            float maxZ = z + radius;

            for (int bx = (int)Math.Floor(minX); bx <= (int)Math.Floor(maxX); bx++)
            {
                for (int by = (int)Math.Floor(minY); by <= (int)Math.Floor(maxY); by++)
                {
                    for (int bz = (int)Math.Floor(minZ); bz <= (int)Math.Floor(maxZ); bz++)
                    {
                        if (world.Get(bx, by, bz) != BlockType.Air)
                        {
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

        public static bool IsGrounded(World world, float x, float y, float z, float radius)
        {
            return CheckCollision(world, x, y - 0.1f, z, 0.0f, radius);
        }
    }
}