using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    public class Player
    {
        public int EntityId { get; private set; }

        public bool IsCrouching => Ecs.Bodies[EntityId].IsCrouching;
        public float EyeHeight => IsCrouching ? 1.0f : 1.7f;
        public Vector3 Position => Ecs.Positions[EntityId].Value;

        public Player(Vector3 spawn)
        {
            EntityId = Ecs.CreateEntity();

            Ecs.Positions[EntityId] = new PositionComponent { Value = spawn };
            Ecs.Velocities[EntityId] = new VelocityComponent { Value = Vector3.Zero };
            Ecs.Bodies[EntityId] = new PhysicsBodyComponent
            {
                Height = 1.7f,
                Radius = 0.3f,
                IsGrounded = false,
                IsCrouching = false
            };
        }

        public void Update(float dt, World world, Vector3 cameraForward)
        {
            var pos = Ecs.Positions[EntityId];
            var vel = Ecs.Velocities[EntityId];
            var body = Ecs.Bodies[EntityId];

            // Ввод
            body.IsCrouching = IsKeyDown(KeyboardKey.LeftShift);
            body.Height = body.IsCrouching ? 1.0f : 1.7f;
            float currentSpeed = body.IsCrouching ? 2.0f : 5.0f;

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

            // Коллизии X
            float newX = pos.Value.X + moveDir.X;
            if (!Phys.CheckCollision(world, newX, pos.Value.Y, pos.Value.Z, body.Height, body.Radius))
                pos.Value.X = newX;

            // Коллизии Z
            float newZ = pos.Value.Z + moveDir.Z;
            if (!Phys.CheckCollision(world, pos.Value.X, pos.Value.Y, newZ, body.Height, body.Radius))
                pos.Value.Z = newZ;

            // Прыжок и гравитация
            if (IsKeyPressed(KeyboardKey.Space) && Phys.IsGrounded(world, pos.Value.X, pos.Value.Y, pos.Value.Z, body.Radius))
            {
                vel.Value.Y = 7.5f;
            }

            vel.Value.Y += -20.0f * dt;
            float newY = pos.Value.Y + vel.Value.Y * dt;

            if (vel.Value.Y <= 0)
            {
                if (Phys.CheckCollision(world, pos.Value.X, newY, pos.Value.Z, body.Height, body.Radius))
                {
                    pos.Value.Y = (float)Math.Floor(newY) + 1.0f;
                    vel.Value.Y = 0;
                    body.IsGrounded = true;
                }
                else
                {
                    pos.Value.Y = newY;
                    body.IsGrounded = false;
                }
            }
            else
            {
                if (Phys.CheckCollision(world, pos.Value.X, newY, pos.Value.Z, body.Height, body.Radius))
                {
                    float ceilingY = (float)Math.Floor(newY + body.Height);
                    pos.Value.Y = ceilingY - body.Height - 0.1f;
                    vel.Value.Y = 0;
                }
                else
                {
                    pos.Value.Y = newY;
                }
            }

            // Края мира
            pos.Value.X = Math.Clamp(pos.Value.X, 0.1f, World.SizeX - 0.1f);
            pos.Value.Z = Math.Clamp(pos.Value.Z, 0.1f, World.SizeZ - 0.1f);

            // Записываем обратно в ECS
            Ecs.Positions[EntityId] = pos;
            Ecs.Velocities[EntityId] = vel;
            Ecs.Bodies[EntityId] = body;
        }
    }
}