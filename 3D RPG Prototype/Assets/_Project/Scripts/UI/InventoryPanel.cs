using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    public class InventoryPanel : MonoBehaviour
    {
        public Inventory Inventory { get; private set; }
        public TransferWindow Window { get; private set; }

        RectTransform content;
        SlotView[] slots = new SlotView[0];

        public static InventoryPanel Create(Transform parent, TransferWindow window)
        {
            Image rootImage = UIFactory.NewImage("InventoryPanel", parent, new Color(0f, 0f, 0f, 0.35f));
            var panel = rootImage.gameObject.AddComponent<InventoryPanel>();
            panel.Window = window;

            var scroll = rootImage.gameObject.AddComponent<ScrollRect>();

            Image viewport = UIFactory.NewImage("Viewport", rootImage.transform, new Color(1f, 1f, 1f, 0.01f));
            UIFactory.Stretch(viewport.rectTransform, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform contentRect = UIFactory.NewRect("Content", viewport.transform);
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            var grid = contentRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(64f, 64f);
            grid.spacing = new Vector2(6f, 6f);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;

            var fitter = contentRect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport.rectTransform;
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            panel.content = contentRect;
            return panel;
        }

        /// <summary>Attach the panel to this inventory (clears it if null).</summary>
        public void Bind(Inventory inventory)
        {
            Unbind();
            Inventory = inventory;

            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            content.anchoredPosition = Vector2.zero;    // Scroll up
            slots = new SlotView[0];

            if (inventory == null) return;

            slots = new SlotView[inventory.Size];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = SlotView.Create(content, this, i);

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
            for (int i = 0; i < slots.Length; i++)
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
