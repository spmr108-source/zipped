using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    public static class Sky
    {
        public static Texture2D SunTexture;
        public static Vector3 SunPosition = new Vector3(0, 50, 0);

        public static float TimeOfDay = 0.3f;
        private const float DayLengthSeconds = 1080.0f;

        public static unsafe void Load()
        {
            Image sunImg = GenImageColor(8, 8, Color.Blank);
            Color c1 = new Color(0xA1, 0xA2, 0x00, 255);
            Color c2 = new Color(0xA8, 0x8C, 0x00, 255);

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    bool isBorder = (x == 0 || x == 7 || y == 0 || y == 7);
                    ImageDrawPixel(ref sunImg, x, y, isBorder ? c2 : c1);
                }
            }
            SunTexture = LoadTextureFromImage(sunImg);
            UnloadImage(sunImg);
        }

        public static void Update(float dt)
        {
            TimeOfDay += dt / DayLengthSeconds;
            if (TimeOfDay > 1.0f) TimeOfDay -= 1.0f;

            float angle = TimeOfDay * MathF.PI * 2.0f - MathF.PI / 2.0f;
            SunPosition = new Vector3(0, MathF.Sin(angle) * 100.0f, MathF.Cos(angle) * 100.0f);
        }

        // Рисуем 2D-фон (Вызывается ДО BeginMode3D)
        public static void DrawBackground()
        {
            float sunHeight = Math.Clamp((SunPosition.Y + 100.0f) / 200.0f, 0.0f, 1.0f);

            byte nightR = 10, nightG = 10, nightB = 30;
            byte dayR = 100, dayG = 150, dayB = 220;

            byte r = (byte)(nightR + (dayR - nightR) * sunHeight);
            byte g = (byte)(nightG + (dayG - nightG) * sunHeight);
            byte b = (byte)(nightB + (dayB - nightB) * sunHeight);

            Color topColor = new Color(r, g, b, (byte)255);
            Color botColor = new Color((byte)(r * 1.2f), (byte)(g * 1.2f), (byte)(b * 1.2f), (byte)255);

            DrawRectangleGradientV(0, 0, GetScreenWidth(), GetScreenHeight(), topColor, botColor);
        }

        // Рисуем 3D-солнце (Вызывается ВНУТРИ BeginMode3D ДО отрисовки мира)
        public static void DrawSun3D(Camera3D camera)
        {
            if (SunPosition.Y <= -20.0f) return; // Солнце под горизонтом

            Vector3 sunDrawPos = camera.Position + Vector3.Normalize(SunPosition) * 200.0f;
            DrawBillboard(camera, SunTexture, sunDrawPos, 15.0f, Color.White);
        }

        public static void Unload()
        {
            UnloadTexture(SunTexture);
        }
    }
}