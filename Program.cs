using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    class Program
    {
        static unsafe void Main()
        {
            const int screenWidth = 1280;
            const int screenHeight = 720;

            SetConfigFlags(ConfigFlags.Msaa4xHint);
            InitWindow(screenWidth, screenHeight, "ASCII Craft - Sky & Sun");
            DisableCursor();

            Block.LoadTextures();
            Sky.Load();

            World world = new World();
            world.Generate();

            float spawnHeight = world.GetSpawnHeight(16, 16);
            Player player = new Player(new Vector3(16, spawnHeight, 16));
            CameraController camera = new CameraController();

            while (!WindowShouldClose())
            {
                float dt = GetFrameTime();
                if (dt > 0.1f) dt = 0.1f;

                player.Update(dt, world, camera.Forward);
                camera.Update(dt, player);
                Sky.Update(dt);

                BeginDrawing();

                // 1. Очищаем экран и Z-буфер
                ClearBackground(Color.Black);

                // 2. Рисуем 2D небо
                Sky.DrawBackground();

                BeginMode3D(camera.Camera);

                // 3. Рисуем 3D солнце (оно будет за блоками)
                Sky.DrawSun3D(camera.Camera);

                // 4. Рисуем мир
                world.Draw();

                EndMode3D();

                DrawFPS(10, 10);
                DrawText($"Pos: {player.Position.X:F1}, {player.Position.Y:F1}, {player.Position.Z:F1}", 10, 40, 20, Color.White);
                DrawText("WASD - Move | Mouse - Look | Shift - Crouch | Space - Jump | ESC - Exit", 10, 70, 20, Color.LightGray);

                EndDrawing();
            }

            Sky.Unload();
            Block.UnloadTextures();
            CloseWindow();
        }
    }
}