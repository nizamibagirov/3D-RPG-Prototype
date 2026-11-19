using System;
using UnityEngine;
using static UnityEditor.Progress;

namespace _3DRPGPrototype
{
    [Serializable]
    public struct ItemStack
    {
        public string itemId;
        public int count;

        public bool IsEmpty => count <= 0 || string.IsNullOrEmpty(itemId);
    }

    [Serializable]
    public class Inventory
    {
        [SerializeField] ItemStack[] slots;

        /// <summary> It invokes when inventory changed (For Refreshing UI)</summary>
        public event Action Changed;

        public Inventory() : this(0) {}

        public Inventory (int size)
        {
            slots = new ItemStack[size];
        }

        public int Size => slots != null ? slots.Length : 0;

        public ItemStack Get(int index) => slots[index];

        public void Set(int index, ItemStack stack)
        {
            if (stack.count <= 0) stack = default;
            slots[index] = stack;
            Changed?.Invoke();
        }

        /// <summary> Adds item. Returns remainder</summary>
        public int Add(ItemData item, int amount)
        {
            if (item == null || amount <= 0) return amount;

            int remaining = amount;

            // Fill same stacks
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                if (slots[i].IsEmpty || slots[i].itemId != item.id) continue;

                int space = item.maxStack - slots[i].count;
                if (space <= 0) continue;

                int moved = Mathf.Min(space, remaining);
                slots[i].count += moved;
                remaining -= moved;
            }

            //Rests fill in free slots
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;

                int moved = Mathf.Min(item.maxStack, remaining);
                slots[i] = new ItemStack { itemId = item.id, count = moved };
                remaining -= moved;
            }

            if (remaining != amount) Changed?.Invoke();
            return remaining;
        }

        /// <summary> How much free space have for this item</summary>
        public int FreeSpaceFor(ItemData item)
        {
            int space = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty)
                    space += item.maxStack;
                else if (slots[i].itemId == item.id)
                    space += Mathf.Max(0, item.maxStack - slots[i].count);
            }
            return space;
        }

        public int CountOf(string itemId)
        {
            int total = 0;
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty && slots[i].itemId == itemId)
                    total += slots[i].count;
            return total;
        }

        /// <summary> Subtract if is enough and returns true, otherwise return false and nothing change</summary>
        public bool Remove(string itemId, int amount)
        {
            if (amount <= 0) return true;
            if (CountOf(itemId) < amount) return false;

            int remaining = amount;
            for (int i = slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].itemId != itemId) continue;

                int taken = Mathf.Min(slots[i].count, remaining);
                slots[i].count -= taken;
                if (slots[i].count <= 0) slots[i] = default;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Moves an item from one slot to another: if empty, move it; if the same, merge them; if different, swap their positions.</summary>
        public static void Move(Inventory from, int fromIndex, Inventory to, int toIndex, ItemDatabase db)
        {
            if (from == to && fromIndex == toIndex) return;

            ItemStack src = from.Get(fromIndex);
            if (src.IsEmpty) return;

            ItemStack dst = to.Get(toIndex);

            if(dst.IsEmpty)
            {
                to.Set(toIndex, src);
                from.Set(fromIndex, default);
            }
            else if (dst.itemId == src.itemId)
            {
                ItemData item = db.Get(src.itemId);
                if (item == null) return;           // unknown item id (missing asset), refuse to merge

                int moved = Mathf.Min(item.maxStack - dst.count, src.count);
                if (moved <= 0) return;             // target stack already is full

                dst.count += moved;                 // dst and src are copies
                src.count -= moved;
                to.Set(toIndex, dst);               // thats why we write them again
                from.Set(fromIndex, src);           // if count is 0, Set makes slot default
            }
            else
            {
                to.Set(toIndex, src);               // Different items, swap
                from.Set(fromIndex, dst);
            }

        }

        /// <summary> For now it moves all to other inventory. In future it change to drag and drop</summary>
        public void MoveAllTo(Inventory target, ItemDatabase db)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty) continue;

                ItemData item = db.Get(slots[i].itemId);
                if (item == null) continue;

                int left = target.Add(item, slots[i].count);
                slots[i].count = left;
                if (left <= 0) slots[i] = default;
            }
            Changed?.Invoke();
        }
    }
}