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
            InitWindow(screenWidth, screenHeight, "ASCII Craft - v0.1.0.0");
            DisableCursor();

            Block.LoadTextures();
            Sky.Load();
            JobSystem.Start();

            World world = new World();
            Player player = null;
            CameraController camera = new CameraController();

            // Инициализация инвентаря и его UI
            Inventory inventory = new Inventory();
            InventoryUI inventoryUI = new InventoryUI(inventory);

            bool isGenerating = true;

            JobSystem.RunAsync(
                work: () => world.GenerateData(),
                onComplete: (blocks) =>
                {
                    world.ApplyGeneratedData(blocks);
                    float spawnY = world.GetSpawnHeight(16, 16);
                    player = new Player(new Vector3(16, spawnY, 16));
                    isGenerating = false;
                }
            );

            while (!WindowShouldClose())
            {
                JobSystem.ProcessMainThread();

                float dt = GetFrameTime();
                if (dt > 0.1f) dt = 0.1f;

                // Открытие/закрытие инвентаря на клавишу E
                if (IsKeyPressed(KeyboardKey.E))
                {
                    inventoryUI.Toggle();
                }

                // Двигаем игрока и камеру только когда инвентарь закрыт
                if (player != null && !inventoryUI.IsOpen)
                {
                    player.Update(dt, world, camera.Forward);
                    camera.Update(dt, player);
                }
                Sky.Update(dt);

                BeginDrawing();

                // Очищаем фон (небо) цветом, зависящим от времени суток
                Sky.DrawBackground(camera.Camera);

                BeginMode3D(camera.Camera);
                Sky.DrawSun3D(camera.Camera);
                world.Draw();
                EndMode3D();

                if (isGenerating)
                    DrawText("Generating world in background...", 10, screenHeight - 40, 20, Color.Yellow);

                DrawFPS(10, 10);
                DrawText($"Pos: {(player != null ? player.Position.X.ToString("F1") : "0")}, ...", 10, 40, 20, Color.White);
                DrawText("[E] Inventory", 10, 70, 18, Color.LightGray);

                // Отрисовка инвентаря поверх 3D-сцены
                inventoryUI.UpdateAndDraw();

                EndDrawing();
            }

            JobSystem.Stop();
            Sky.Unload();
            Block.UnloadTextures();
            CloseWindow();
        }
    }
}
