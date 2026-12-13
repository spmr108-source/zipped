using System;
using System.Collections.Generic;

namespace zipped
{
    /// <summary>
    /// Описание типа предмета: числовой ID, отображаемое имя и связанный BlockType для рендера.
    /// </summary>
    public class ItemDef
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public BlockType BlockType { get; init; } = BlockType.Air;
    }

    /// <summary>
    /// Глобальный справочник всех предметов и блоков в игре (по ID).
    /// </summary>
    public static class ItemRegistry
    {
        private static readonly Dictionary<int, ItemDef> _items = new();

        static ItemRegistry()
        {
            // Блоки (ID 1..6)
            Register(1, "Дерево (Бревно)", BlockType.Wood);
            Register(2, "Земля", BlockType.Dirt);
            Register(3, "Камень", BlockType.Stone);
            Register(4, "Уголь", BlockType.Coal);
            Register(5, "Железо", BlockType.Iron);
            Register(6, "Алмаз", BlockType.Diamond);

            // Крафтовые предметы (ID 100+)
            Register(100, "Доски", BlockType.Wood);
            Register(101, "Палки", BlockType.Wood);
            Register(102, "Каменная кирка", BlockType.Stone);
        }

        /// <summary>Регистрирует новый предмет в базе по уникальному ID.</summary>
        public static void Register(int id, string name, BlockType visualBlock)
        {
            _items[id] = new ItemDef { Id = id, Name = name, BlockType = visualBlock };
        }

        /// <summary>Возвращает описание предмета по ID или null, если ID не зарегистрирован.</summary>
        public static ItemDef Get(int id) => _items.TryGetValue(id, out var def) ? def : null;
    }

    /// <summary>
    /// Ячейка (стак) предметов: хранит ID предмета и его количество.
    /// </summary>
    public struct ItemStack
    {
        public int ItemId;
        public int Count;

        public bool IsEmpty => ItemId == 0 || Count <= 0;
        public static ItemStack Empty => new ItemStack { ItemId = 0, Count = 0 };
        public ItemDef Def => ItemRegistry.Get(ItemId);
    }

    /// <summary>
    /// Логика инвентаря игрока (сетка 3x6 = 18 слотов), сетки крафта 2x2 и перетаскивания предметов.
    /// Не зависит от графического API (готово к переносу в Silk.NET).
    /// </summary>
    public class Inventory
    {
        public const int Rows = 3;
        public const int Cols = 6;
        public const int MainSlotsCount = Rows * Cols;
        public const int CraftGridSize = 2;
        public const int CraftSlotsCount = CraftGridSize * CraftGridSize;
        public const int MaxStack = 64;

        public ItemStack[] Slots = new ItemStack[MainSlotsCount];
        public ItemStack[] CraftGrid = new ItemStack[CraftSlotsCount];
        public ItemStack CraftResult = ItemStack.Empty;
        public ItemStack CursorItem = ItemStack.Empty;

        public Inventory()
        {
            // Стартовый тестовый набор ресурсов
            Slots[0] = new ItemStack { ItemId = 1, Count = 16 };
            Slots[1] = new ItemStack { ItemId = 3, Count = 32 };
            Slots[2] = new ItemStack { ItemId = 5, Count = 12 };
        }

        /// <summary>Пересчитывает слот результата крафта по текущему состоянию сетки CraftGrid.</summary>
        public void UpdateCrafting()
        {
            CraftResult = CraftingSystem.FindMatch(CraftGrid, CraftGridSize);
        }

        /// <summary>
        /// Обрабатывает клик ЛКМ (взять/положить/объединить стак) или ПКМ (взять половину/положить 1 шт.) по слоту.
        /// </summary>
        public void HandleSlotClick(ItemStack[] targetArray, int index, bool isRightClick, bool isCraftSlot = false)
        {
            ref var slot = ref targetArray[index];

            if (!isRightClick) // ЛКМ
            {
                if (CursorItem.IsEmpty && !slot.IsEmpty)
                {
                    CursorItem = slot;
                    slot = ItemStack.Empty;
                }
                else if (!CursorItem.IsEmpty && slot.IsEmpty)
                {
                    slot = CursorItem;
                    CursorItem = ItemStack.Empty;
                }
                else if (!CursorItem.IsEmpty && !slot.IsEmpty)
                {
                    if (slot.ItemId == CursorItem.ItemId)
                    {
                        int space = MaxStack - slot.Count;
                        int toMove = Math.Min(space, CursorItem.Count);
                        slot.Count += toMove;
                        CursorItem.Count -= toMove;
                        if (CursorItem.Count <= 0) CursorItem = ItemStack.Empty;
                    }
                    else
                    {
                        (slot, CursorItem) = (CursorItem, slot);
                    }
                }
            }
            else // ПКМ
            {
                if (CursorItem.IsEmpty && !slot.IsEmpty)
                {
                    int half = (slot.Count + 1) / 2;
                    CursorItem = new ItemStack { ItemId = slot.ItemId, Count = half };
                    slot.Count -= half;
                    if (slot.Count <= 0) slot = ItemStack.Empty;
                }
                else if (!CursorItem.IsEmpty)
                {
                    if (slot.IsEmpty)
                    {
                        slot = new ItemStack { ItemId = CursorItem.ItemId, Count = 1 };
                        CursorItem.Count--;
                        if (CursorItem.Count <= 0) CursorItem = ItemStack.Empty;
                    }
                    else if (slot.ItemId == CursorItem.ItemId && slot.Count < MaxStack)
                    {
                        slot.Count++;
                        CursorItem.Count--;
                        if (CursorItem.Count <= 0) CursorItem = ItemStack.Empty;
                    }
                }
            }

            if (isCraftSlot) UpdateCrafting();
        }

        /// <summary>
        /// Забирает скрафченный предмет на курсор и списывает по 1 ингредиенту из каждого занятого слота крафта.
        /// </summary>
        public void HandleCraftResultClick()
        {
            if (CraftResult.IsEmpty) return;

            if (CursorItem.IsEmpty)
                CursorItem = CraftResult;
            else if (CursorItem.ItemId == CraftResult.ItemId && CursorItem.Count + CraftResult.Count <= MaxStack)
                CursorItem.Count += CraftResult.Count;
            else
                return;

            for (int i = 0; i < CraftSlotsCount; i++)
            {
                if (!CraftGrid[i].IsEmpty)
                {
                    CraftGrid[i].Count--;
                    if (CraftGrid[i].Count <= 0) CraftGrid[i] = ItemStack.Empty;
                }
            }

            UpdateCrafting();
        }
    }
}
