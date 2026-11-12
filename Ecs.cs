using System.Collections.Generic;
using System.Numerics;

namespace zipped
{
    public struct PositionComponent { public Vector3 Value; }
    public struct VelocityComponent { public Vector3 Value; }
    public struct PhysicsBodyComponent
    {
        public float Height;
        public float Radius;
        public bool IsGrounded;
        public bool IsCrouching;
    }

    public static class Ecs
    {
        public static Dictionary<int, PositionComponent> Positions = new();
        public static Dictionary<int, VelocityComponent> Velocities = new();
        public static Dictionary<int, PhysicsBodyComponent> Bodies = new();

        private static int _nextId = 0;

        public static int CreateEntity() => _nextId++;

        public static void DestroyEntity(int id)
        {
            Positions.Remove(id);
            Velocities.Remove(id);
            Bodies.Remove(id);
        }
    }
}