using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>Shows the slots of one inventory (a part of the TransferPanel prefab).</summary>
    public class InventoryPanel : MonoBehaviour
    {
        public RectTransform content;
        public GridLayoutGroup grid;
        public SlotView slotTemplate;
        [Tooltip("Its preferred height is set from the number of visible rows")]
        public LayoutElement size;

        public Inventory Inventory { get; private set; }
        public TransferWindow Window { get; private set; }

        readonly List<SlotView> slots = new List<SlotView>();       // reused: the storage has more than a hundred

        public void Init(TransferWindow window)
        {
            Window = window;
            slotTemplate.gameObject.SetActive(false);
        }

        public int RowsFor(Inventory inventory)
        {
            return inventory == null ? 0 : Mathf.CeilToInt((float)inventory.Size / grid.constraintCount);
        }

        public void SetVisibleRows(int rows)
        {
            float height = rows * grid.cellSize.y + (rows - 1) * grid.spacing.y + 16f;
            size.minHeight = height;
            size.preferredHeight = height;
        }

        /// <summary>Attach the panel to this inventory (clears it if null).</summary>
        public void Bind(Inventory inventory)
        {
            Unbind();
            Inventory = inventory;
            content.anchoredPosition = Vector2.zero;    // scroll up

            int count = inventory != null ? inventory.Size : 0;
            while (slots.Count < count)
            {
                SlotView slot = Instantiate(slotTemplate, content);
                slot.name = "Slot_" + slots.Count;
                slot.Init(this, slots.Count);
                slots.Add(slot);
            }
            for (int i = 0; i < slots.Count; i++) slots[i].gameObject.SetActive(i < count);

            if (inventory == null) return;

            inventory.Changed += Refresh;
            Refresh();
        }

        public void Unbind()
        {
            if (Inventory != null) Inventory.Changed -= Refresh;
            Inventory = null;
        }

        void Refresh()
        {
            if (Inventory == null) return;

            ItemDatabase db = GameManager.Instance.Items;
            for (int i = 0; i < Inventory.Size && i < slots.Count; i++)
            {
                ItemStack stack = Inventory.Get(i);
                ItemData item = stack.IsEmpty ? null : db.Get(stack.itemId);
                slots[i].Show(stack, item);
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
