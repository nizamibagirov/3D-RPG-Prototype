using System;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>One slot content. A struct, so it is copied by value: call Set to write changes back.</summary>
    [Serializable]
    public struct ItemStack
    {
        public string itemId;
        public int count;

        public bool IsEmpty => count <= 0 || string.IsNullOrEmpty(itemId);
    }

    /// <summary>A fixed-size list of slots. Used by the storage and by every character.</summary>
    [Serializable]
    public class Inventory
    {
        [SerializeField] ItemStack[] slots;

        /// <summary>Raised once after every completed change.</summary>
        public event Action Changed;

        public int Size => slots.Length;

        public Inventory (int size)
        {
            slots = new ItemStack[size];
        }

        public ItemStack Get(int index) => slots[index];

        public void Set(int index, ItemStack stack)
        {
            SetSilently(index, stack);
            NotifyChanged();
        }

        // ---------- Queries ----------

        /// <summary>Total amount of an item over all slots.</summary>
        public int CountOf(string itemId)
        {
            int total = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].itemId == itemId) total += slots[i].count;
            }
            return total;
        }

        /// <summary>How many more units of this item fit into the inventory.</summary>
        public int FreeSpaceFor(ItemData item)
        {
            int space = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty) space += item.maxStack;
                else if (slots[i].itemId == item.id) space += item.maxStack - slots[i].count;
            }
            return space;
        }

        // ---------- Changes ----------

        /// <summary>Adds items: fills existing stacks first, then empty slots. Returns the leftover that did not fit.</summary>
        public int Add(ItemData item, int amount)
        {
            if (item == null || amount <= 0) return amount;

            int left = amount;

            // Fill same stacks
            for (int i = 0; i < slots.Length && left > 0; i++)
            {
                if (slots[i].IsEmpty || slots[i].itemId != item.id) continue;

                int moved = Mathf.Min(item.maxStack - slots[i].count, left);
                if (moved <= 0) continue;

                slots[i].count += moved;
                left -= moved;
            }

            //Rests fill in free slots
            for (int i = 0; i < slots.Length && left > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;

                int moved = Mathf.Min(item.maxStack, left);
                slots[i] = new ItemStack { itemId = item.id, count = moved };
                left -= moved;
            }

            if (left != amount) Changed?.Invoke();
            return left;
        }

        /// <summary> Subtract if is enough and returns true, otherwise return false and nothing change</summary>
        public bool Remove(string itemId, int amount)
        {
            if (amount <= 0) return true;
            if (CountOf(itemId) < amount) return false;

            int left = amount;
            for (int i = slots.Length - 1; i >= 0 && left > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].itemId != itemId) continue;

                int taken = Mathf.Min(slots[i].count, left);
                slots[i].count -= taken;
                left -= taken;

                if (slots[i].count <= 0) slots[i] = default;
            }

            NotifyChanged();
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
                to.SetSilently(toIndex, src);
                from.SetSilently(fromIndex, default);
            }
            else if (dst.itemId == src.itemId)
            {
                ItemData item = db.Get(src.itemId);
                if (item == null) return;           // unknown item id (missing asset), refuse to merge

                int moved = Mathf.Min(item.maxStack - dst.count, src.count);
                if (moved <= 0) return;             // target stack already is full

                dst.count += moved;                 // dst and src are copies
                src.count -= moved;
                to.SetSilently(toIndex, dst);               // thats why we write them again
                from.SetSilently(fromIndex, src);           // if count is 0, Set makes slot default
            }
            else
            {
                to.SetSilently(toIndex, src);               // Different items, swap
                from.SetSilently(fromIndex, dst);
            }

            // notify once, after both slots are final
            to.NotifyChanged();
            if (from != to) from.NotifyChanged();
        }

        // ---------- Internals ----------

        void SetSilently(int index, ItemStack stack)
        {
            if (stack.count <= 0) stack = default;
            slots[index] = stack;
        }

        void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}