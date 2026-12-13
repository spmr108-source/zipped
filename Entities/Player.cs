using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// Сущность игрока: управление движением (WASD), прыжок, присед (LeftShift)
    /// и пошаговое разрешение коллизий по осям X, Z и Y через временную физику Phys.
    /// </summary>
    public class Player
    {
        public const float StandHeight = 1.7f;
        public const float CrouchHeight = 0.8f;
        public const float NormalSpeed = 5.0f;
        public const float CrouchSpeed = 2.0f;

        /// <summary>Позиция ног игрока в мировых координатах.</summary>
        public Vector3 Position;
        public float VelocityY = 0.0f;
        public bool IsCrouching = false;

        /// <summary>Текущая высота хитбокса и уровня глаз игрока в зависимости от приседа.</summary>
        public float EyeHeight => IsCrouching ? CrouchHeight : StandHeight;

        public Player(Vector3 spawn)
        {
            Position = spawn;
        }

        /// <summary>Обновляет состояние, ввод и физическое перемещение игрока за кадр dt.</summary>
        public void Update(float dt, World world, Vector3 cameraForward)
        {
            bool wantToCrouch = IsKeyDown(KeyboardKey.LeftShift);

            // Если игрок отпустил Shift, но над головой находится блок, оставляем его в приседе
            if (IsCrouching && !wantToCrouch)
            {
                if (Phys.CheckCollision(world, Position.X, Position.Y, Position.Z, StandHeight))
                {
                    wantToCrouch = true;
                }
            }

            IsCrouching = wantToCrouch;
            float currentSpeed = IsCrouching ? CrouchSpeed : NormalSpeed;

            // 1. Горизонтальное перемещение (проекция направления взгляда на плоскость XZ)
            Vector2 input = Vector2.Zero;
            if (IsKeyDown(KeyboardKey.W)) input.Y += 1;
            if (IsKeyDown(KeyboardKey.S)) input.Y -= 1;
            if (IsKeyDown(KeyboardKey.A)) input.X -= 1;
            if (IsKeyDown(KeyboardKey.D)) input.X += 1;

            Vector3 moveDir = Vector3.Zero;
            if (input.LengthSquared() > 0)
            {
                input = Vector2.Normalize(input);

                Vector3 forward = new Vector3(cameraForward.X, 0, cameraForward.Z);
                if (forward.LengthSquared() > 0.001f) forward = Vector3.Normalize(forward);
                Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));

                moveDir = ((forward * input.Y) + (right * input.X)) * currentSpeed * dt;
            }

            // Раздельная проверка коллизий по X и Z позволяет скользить вдоль стен
            float newX = Position.X + moveDir.X;
            if (!Phys.CheckCollision(world, newX, Position.Y, Position.Z, EyeHeight))
                Position.X = newX;

            float newZ = Position.Z + moveDir.Z;
            if (!Phys.CheckCollision(world, Position.X, Position.Y, newZ, EyeHeight))
                Position.Z = newZ;

            // 2. Прыжок и гравитация по оси Y
            if (IsKeyPressed(KeyboardKey.Space) && Phys.IsGrounded(world, Position.X, Position.Y, Position.Z))
            {
                VelocityY = Phys.JumpForce;
            }

            VelocityY += Phys.Gravity * dt;
            float newY = Position.Y + VelocityY * dt;

            if (VelocityY <= 0) // Падение и приземление на верхнюю грань блока
            {
                if (Phys.CheckCollision(world, Position.X, newY, Position.Z, EyeHeight))
                {
                    Position.Y = (float)Math.Floor(newY) + 1.0f;
                    VelocityY = 0;
                }
                else
                {
                    Position.Y = newY;
                }
            }
            else // Прыжок вверх и удар головой о потолок
            {
                if (Phys.CheckCollision(world, Position.X, newY, Position.Z, EyeHeight))
                {
                    float ceilingY = (float)Math.Floor(newY + EyeHeight);
                    Position.Y = ceilingY - EyeHeight - 0.1f;
                    VelocityY = 0;
                }
                else
                {
                    Position.Y = newY;
                }
            }

            // Удерживаем игрока внутри границ чанка 32x32
            Position.X = Math.Clamp(Position.X, 0.1f, World.SizeX - 0.1f);
            Position.Z = Math.Clamp(Position.Z, 0.1f, World.SizeZ - 0.1f);
        }
    }
}
