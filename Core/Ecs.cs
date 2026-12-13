using System.Collections.Generic;
using System.Numerics;

namespace zipped
{
    /// <summary>Компонент мировых координат сущности.</summary>
    public struct PositionComponent { public Vector3 Value; }

    /// <summary>Компонент вектора скорости сущности.</summary>
    public struct VelocityComponent { public Vector3 Value; }

    /// <summary>Компонент физических габаритов и состояния коллизий сущности.</summary>
    public struct PhysicsBodyComponent
    {
        public float Height;
        public float Radius;
        public bool IsGrounded;
        public bool IsCrouching;
    }

    /// <summary>
    /// Упрощенная система сущностей и компонентов (Entity-Component-System) на основе словарей.
    /// Предназначена для унификации хранения данных игрока, мобов и физических объектов.
    /// </summary>
    public static class Ecs
    {
        public static Dictionary<int, PositionComponent> Positions = new();
        public static Dictionary<int, VelocityComponent> Velocities = new();
        public static Dictionary<int, PhysicsBodyComponent> Bodies = new();

        private static int _nextId = 0;

        /// <summary>Создает новую сущность и возвращает её уникальный числовой ID.</summary>
        public static int CreateEntity() => _nextId++;

        /// <summary>Удаляет все зарегистрированные компоненты сущности по её ID.</summary>
        public static void DestroyEntity(int id)
        {
            Positions.Remove(id);
            Velocities.Remove(id);
            Bodies.Remove(id);
        }
    }
}
