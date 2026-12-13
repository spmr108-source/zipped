using System;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// Система неба и смены дня и ночи (полный цикл — 18 минут реального времени).
    /// Управляет цветом неба и отрисовкой 8-битного солнца.
    /// </summary>
    public static class Sky
    {
        public static Texture2D SunTexture;
        public static Vector3 SunPosition = new Vector3(0, 50, 0);

        /// <summary>Текущее время суток в диапазоне [0.0 .. 1.0].</summary>
        public static float TimeOfDay = 0.3f;
        private const float DayLengthSeconds = 1080.0f; // 18 минут

        private static readonly Vector3 WorldCenter = new Vector3(16, 0, 16);

        /// <summary>
        /// Процедурно генерирует 8x8 пиксельную текстуру солнца с рамкой и загружает её в GPU.
        /// </summary>
        public static unsafe void Load()
        {
            Image sunImg = GenImageColor(8, 8, Color.Blank);
            Color c1 = new Color((byte)0xA1, (byte)0xA2, (byte)0x00, (byte)255); // Центр солнца
            Color c2 = new Color((byte)0xA8, (byte)0x8C, (byte)0x00, (byte)255); // Контур 1px

            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    bool isBorder = (x == 0 || x == 7 || y == 0 || y == 7);
                    ImageDrawPixel(ref sunImg, x, y, isBorder ? c2 : c1);
                }

            SunTexture = LoadTextureFromImage(sunImg);
            SetTextureFilter(SunTexture, TextureFilter.Point);
            UnloadImage(sunImg);
        }

        /// <summary>
        /// Обновляет время суток и двигает солнце по круговой орбите в плоскости XY вокруг центра мира.
        /// </summary>
        public static void Update(float dt)
        {
            TimeOfDay += dt / DayLengthSeconds;
            if (TimeOfDay > 1.0f) TimeOfDay -= 1.0f;

            float angle = TimeOfDay * MathF.PI * 2.0f - MathF.PI / 2.0f;

            SunPosition = WorldCenter + new Vector3(
                MathF.Cos(angle) * 150.0f,
                MathF.Sin(angle) * 150.0f,
                0
            );
        }

        /// <summary>
        /// Очищает экран цветом неба, плавно интерполируя между ночным и дневным оттенком по высоте солнца.
        /// </summary>
        public static void DrawBackground(Camera3D camera)
        {
            float sunHeight = Math.Clamp((SunPosition.Y - WorldCenter.Y) / 150.0f, -1f, 1f);
            float t = (sunHeight + 1.0f) / 2.0f; // Нормализуем высоту в 0..1

            Color night = new Color((byte)10, (byte)10, (byte)30, (byte)255);
            Color day = new Color((byte)100, (byte)150, (byte)220, (byte)255);

            byte r = (byte)(night.R + (day.R - night.R) * t);
            byte g = (byte)(night.G + (day.G - night.G) * t);
            byte b = (byte)(night.B + (day.B - night.B) * t);

            ClearBackground(new Color(r, g, b, (byte)255));
        }

        /// <summary>
        /// Отрисовывает солнце в 3D-сцене как аксиальный (цилиндрический) биллборд:
        /// ось Right жестко зафиксирована вдоль Z, поэтому солнце не крутится по горизонтали, но наклоняется по вертикали.
        /// </summary>
        public static void DrawSun3D(Camera3D camera)
        {
            if (SunPosition.Y <= WorldCenter.Y - 50.0f) return;

            Vector3 toCamera = Vector3.Normalize(camera.Position - SunPosition);

            // Горизонтальная ось заморожена строго вдоль Z (орбита солнца лежит в плоскости XY)
            Vector3 right = Vector3.UnitZ;
            Vector3 up = Vector3.Normalize(Vector3.Cross(toCamera, right));

            float halfSize = 10.0f; // Итоговый размер 20x20

            Vector3 p0 = SunPosition - right * halfSize + up * halfSize;
            Vector3 p1 = SunPosition - right * halfSize - up * halfSize;
            Vector3 p2 = SunPosition + right * halfSize - up * halfSize;
            Vector3 p3 = SunPosition + right * halfSize + up * halfSize;

            Rlgl.DisableBackfaceCulling();
            Rlgl.SetTexture(SunTexture.Id);
            Rlgl.Begin(DrawMode.Quads);
            Rlgl.Color4ub(255, 255, 255, 255);

            Rlgl.TexCoord2f(0, 0); Rlgl.Vertex3f(p0.X, p0.Y, p0.Z);
            Rlgl.TexCoord2f(0, 1); Rlgl.Vertex3f(p1.X, p1.Y, p1.Z);
            Rlgl.TexCoord2f(1, 1); Rlgl.Vertex3f(p2.X, p2.Y, p2.Z);
            Rlgl.TexCoord2f(1, 0); Rlgl.Vertex3f(p3.X, p3.Y, p3.Z);

            Rlgl.End();
            Rlgl.SetTexture(0);
            Rlgl.EnableBackfaceCulling();
        }

        /// <summary>Выгружает текстуру солнца из видеопамяти.</summary>
        public static void Unload()
        {
            UnloadTexture(SunTexture);
        }
    }
}
