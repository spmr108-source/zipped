using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// Контроллер камеры от первого лица: обрабатывает поворот мышью (Yaw/Pitch)
    /// и привязывает позицию глаз камеры к текущей высоте игрока (стоя/в приседе).
    /// </summary>
    public class CameraController
    {
        /// <summary>Глобальная ссылка на активную камеру (для рендера неба и эффектов).</summary>
        public static Camera3D CameraRef;
        public Camera3D Camera;

        public float Yaw = -90.0f;
        public float Pitch = 0.0f;
        private const float Sensitivity = 0.1f;
        private const float Deg2Rad = MathF.PI / 180.0f;

        public CameraController()
        {
            Camera = new Camera3D
            {
                Position = new Vector3(16, 1.7f, 16),
                Target = new Vector3(16, 1.7f, 17),
                Up = Vector3.UnitY,
                FovY = 70.0f,
                Projection = CameraProjection.Perspective
            };
        }

        /// <summary>Нормализованный вектор направления взгляда камеры в 3D-пространстве.</summary>
        public Vector3 Forward
        {
            get
            {
                float y = Yaw * Deg2Rad;
                float p = Pitch * Deg2Rad;
                return new Vector3(
                    MathF.Cos(y) * MathF.Cos(p),
                    MathF.Sin(p),
                    MathF.Sin(y) * MathF.Cos(p)
                );
            }
        }

        /// <summary>Обновляет углы обзора по смещению мыши и переносит камеру в точку глаз игрока.</summary>
        public void Update(float dt, Player player)
        {
            Vector2 delta = GetMouseDelta();
            Yaw += delta.X * Sensitivity;
            Pitch -= delta.Y * Sensitivity;
            Pitch = Math.Clamp(Pitch, -89.0f, 89.0f); // Защита от переворота камеры через зенит/надир

            Vector3 eye = player.Position + new Vector3(0, player.EyeHeight, 0);
            Camera.Position = eye;
            Camera.Target = eye + Forward;
            CameraRef = Camera;
        }
    }
}
