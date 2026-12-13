using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace zipped
{
    /// <summary>
    /// 2D-интерфейс инвентаря (сетка 3x6) и базового крафта (2x2) поверх 3D-сцены.
    /// Отвечает только за отрисовку и обработку кликов мыши, вся логика хранится в Inventory и CraftingSystem.
    /// </summary>
    public class InventoryUI
    {
        public bool IsOpen { get; private set; }
        private readonly Inventory _inv;

        private const int SlotSize = 54;
        private const int Padding = 6;

        public InventoryUI(Inventory inventory)
        {
            _inv = inventory;
        }

        /// <summary>Открывает или закрывает окно инвентаря и переключает видимость системного курсора.</summary>
        public void Toggle()
        {
            IsOpen = !IsOpen;
            if (IsOpen) EnableCursor();
            else DisableCursor();
        }

        /// <summary>
        /// Обновляет ввод мыши по слотам и отрисовывает окно инвентаря. Вызывается в 2D-режиме после EndMode3D().
        /// </summary>
        public void UpdateAndDraw()
        {
            if (!IsOpen) return;

            int screenW = GetScreenWidth();
            int screenH = GetScreenHeight();

            // Полупрозрачное затемнение игрового мира на фоне
            DrawRectangle(0, 0, screenW, screenH, new Color(0, 0, 0, 150));

            // Динамический расчет размеров панели с равными внешними отступами (margin = 20px)
            int margin = 20;
            int gridW = Inventory.Cols * (SlotSize + Padding) - Padding;
            int craftH = Inventory.CraftGridSize * (SlotSize + Padding) - Padding;
            int invH = Inventory.Rows * (SlotSize + Padding) - Padding;

            int panelW = gridW + margin * 2;
            int panelH = margin + 26 + craftH + 22 + 26 + invH + margin;

            int panelX = (screenW - panelW) / 2;
            int panelY = (screenH - panelH) / 2;

            // Основная подложка и рамка окна
            DrawRectangle(panelX, panelY, panelW, panelH, new Color(40, 40, 44, 255));
            DrawRectangleLinesEx(new Rectangle(panelX, panelY, panelW, panelH), 3, new Color(110, 110, 118, 255));

            Vector2 mouse = GetMousePosition();
            bool leftClick = IsMouseButtonPressed(MouseButton.Left);
            bool rightClick = IsMouseButtonPressed(MouseButton.Right);
            ItemDef hoveredItem = null;

            // 1. Сетка крафта 2x2
            int craftTitleY = panelY + margin;
            DrawText("CRAFTING (2x2)", panelX + margin, craftTitleY, 18, Color.LightGray);

            int craftStartX = panelX + margin;
            int craftStartY = craftTitleY + 26;

            for (int i = 0; i < Inventory.CraftSlotsCount; i++)
            {
                int r = i / Inventory.CraftGridSize;
                int c = i % Inventory.CraftGridSize;
                int sx = craftStartX + c * (SlotSize + Padding);
                int sy = craftStartY + r * (SlotSize + Padding);

                bool hovered = DrawSlot(sx, sy, _inv.CraftGrid[i], mouse);
                if (hovered)
                {
                    hoveredItem = _inv.CraftGrid[i].Def;
                    if (leftClick || rightClick)
                        _inv.HandleSlotClick(_inv.CraftGrid, i, rightClick, isCraftSlot: true);
                }
            }

            // Декоративная стрелка перед слотом результата
            int arrowX = craftStartX + Inventory.CraftGridSize * (SlotSize + Padding) + 16;
            int arrowY = craftStartY + (craftH - 24) / 2;
            DrawText("->", arrowX, arrowY, 24, Color.LightGray);

            // 2. Слот готового результата крафта
            int resX = arrowX + 44;
            int resY = craftStartY + (craftH - SlotSize) / 2;
            bool resHovered = DrawSlot(resX, resY, _inv.CraftResult, mouse, isResult: true);
            if (resHovered)
            {
                hoveredItem = _inv.CraftResult.Def;
                if (leftClick)
                    _inv.HandleCraftResultClick();
            }

            // 3. Основной инвентарь игрока 3x6
            int invTitleY = craftStartY + craftH + 22;
            DrawText("INVENTORY (3x6)", panelX + margin, invTitleY, 18, Color.LightGray);

            int invStartX = panelX + margin;
            int invStartY = invTitleY + 26;

            for (int i = 0; i < Inventory.MainSlotsCount; i++)
            {
                int r = i / Inventory.Cols;
                int c = i % Inventory.Cols;
                int sx = invStartX + c * (SlotSize + Padding);
                int sy = invStartY + r * (SlotSize + Padding);

                bool hovered = DrawSlot(sx, sy, _inv.Slots[i], mouse);
                if (hovered)
                {
                    hoveredItem = _inv.Slots[i].Def;
                    if (leftClick || rightClick)
                        _inv.HandleSlotClick(_inv.Slots, i, rightClick, isCraftSlot: false);
                }
            }

            // 4. Всплывающая подсказка (название и ID предмета) при наведении мыши
            if (hoveredItem != null && _inv.CursorItem.IsEmpty)
            {
                string label = $"{hoveredItem.Name} (#{hoveredItem.Id})";
                int textW = MeasureText(label, 18);
                int tipX = (int)mouse.X + 14;
                int tipY = (int)mouse.Y + 14;
                DrawRectangle(tipX - 4, tipY - 2, textW + 8, 22, new Color(20, 20, 22, 235));
                DrawText(label, tipX, tipY, 18, Color.White);
            }

            // 5. Отрисовка предмета, захваченного курсором
            if (!_inv.CursorItem.IsEmpty)
            {
                DrawItemIcon((int)mouse.X - SlotSize / 2, (int)mouse.Y - SlotSize / 2, _inv.CursorItem);
            }
        }

        /// <summary>Отрисовывает фон, рамку и содержимое одного слота; возвращает true, если курсор над слотом.</summary>
        private bool DrawSlot(int x, int y, ItemStack item, Vector2 mouse, bool isResult = false)
        {
            Rectangle rect = new Rectangle(x, y, SlotSize, SlotSize);
            bool hovered = CheckCollisionPointRec(mouse, rect);

            Color bg = isResult ? new Color(58, 66, 54, 255) : new Color(28, 28, 32, 255);
            if (hovered) bg = new Color(75, 75, 82, 255);

            DrawRectangleRec(rect, bg);
            DrawRectangleLinesEx(rect, 2, hovered ? Color.White : new Color(85, 85, 92, 255));

            if (!item.IsEmpty)
            {
                DrawItemIcon(x, y, item);
            }

            return hovered;
        }

        /// <summary>
        /// Отрисовывает предмет в слоте в виде изометрического 3D-куба (верхняя, левая и правая грани с затенением)
        /// и выводит количество предметов в правом нижнем углу.
        /// </summary>
        private void DrawItemIcon(int x, int y, ItemStack item)
        {
            ItemDef def = item.Def;
            if (def == null) return;

            BlockTextures bt = Block.GetTexture(def.BlockType);
            Texture2D topTex = bt.Top.Id != 0 ? bt.Top : bt.Front;
            Texture2D leftTex = bt.Left.Id != 0 ? bt.Left : bt.Front;
            Texture2D rightTex = bt.Front.Id != 0 ? bt.Front : bt.Top;

            // Вершины правильного изометрического шестиугольника с центром в середине слота
            float cx = x + SlotSize * 0.5f;
            float cy = y + SlotSize * 0.5f;
            float r = SlotSize * 0.34f;
            float dx = r * 0.866f; // cos(30°)
            float dy = r * 0.5f;   // sin(30°)

            Vector2 top = new(cx, cy - r);
            Vector2 center = new(cx, cy);
            Vector2 bottom = new(cx, cy + r);
            Vector2 upLeft = new(cx - dx, cy - dy);
            Vector2 upRight = new(cx + dx, cy - dy);
            Vector2 downLeft = new(cx - dx, cy + dy);
            Vector2 downRight = new(cx + dx, cy + dy);

            // Отрисовка 3 видимых граней куба с разной яркостью для создания объема
            DrawTexturedQuad(topTex, upLeft, center, upRight, top, Color.White);
            DrawTexturedQuad(leftTex, upLeft, downLeft, center, center, new Color(210, 210, 210, 255), isSide: true, upLeft, downLeft, bottom, center);
            DrawTexturedQuad(rightTex, center, bottom, downRight, upRight, new Color(165, 165, 165, 255));

            if (item.Count > 1)
            {
                string countStr = item.Count.ToString();
                int textW = MeasureText(countStr, 16);
                DrawText(countStr, x + SlotSize - textW - 5, y + SlotSize - 19, 16, Color.White);
            }
        }

        /// <summary>Низкоуровневая отрисовка текстурированного четырехугольника в 2D через Rlgl.</summary>
        private void DrawTexturedQuad(Texture2D tex, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color tint,
            bool isSide = false, Vector2 s0 = default, Vector2 s1 = default, Vector2 s2 = default, Vector2 s3 = default)
        {
            if (isSide) { p0 = s0; p1 = s1; p2 = s2; p3 = s3; }
            if (tex.Id == 0) return;

            Rlgl.SetTexture(tex.Id);
            Rlgl.Begin(DrawMode.Quads);
            Rlgl.Color4ub(tint.R, tint.G, tint.B, tint.A);

            Rlgl.TexCoord2f(0, 0); Rlgl.Vertex2f(p0.X, p0.Y);
            Rlgl.TexCoord2f(0, 1); Rlgl.Vertex2f(p1.X, p1.Y);
            Rlgl.TexCoord2f(1, 1); Rlgl.Vertex2f(p2.X, p2.Y);
            Rlgl.TexCoord2f(1, 0); Rlgl.Vertex2f(p3.X, p3.Y);

            Rlgl.End();
            Rlgl.SetTexture(0);
        }
    }
}
