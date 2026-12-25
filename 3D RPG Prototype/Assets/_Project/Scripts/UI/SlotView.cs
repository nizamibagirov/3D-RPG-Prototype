using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>One slot of an inventory: drag and drop, Shift + click.</summary>
    public class SlotView : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        public Image background;
        public Image icon;
        public GameObject countBadge;
        public TextMeshProUGUI count;
        public Color hoverColor = new Color(1f, 0.93f, 0.7f);

        public InventoryPanel Panel { get; private set; }
        public int Index { get; private set; }

        ItemStack current;
        ItemData currentItem;
        bool dragging;
        bool hovered;

        public bool HasItem => !current.IsEmpty;

        public void Init(InventoryPanel panel, int index)
        {
            Panel = panel;
            Index = index;
            Show(default, null);
        }

        public void Show(ItemStack stack, ItemData item)
        {
            current = stack;
            currentItem = item;

            icon.enabled = !stack.IsEmpty;
            UIHelper.SetActive(countBadge, stack.count > 1);

            if (!stack.IsEmpty)
            {
                ShowIcon(icon, item, 1f);
                UIHelper.SetText(count, stack.count.ToString());
            }

            if (hovered) Panel.Window.ShowHint(currentItem, current);
        }

        /// <summary>The picture of the item, or a colored square when it has none.</summary>
        public static void ShowIcon(Image image, ItemData item, float alpha)
        {
            bool hasPicture = item != null && item.icon != null;
            Color color = hasPicture ? Color.white : item != null ? item.worldColor : Color.magenta;
            color.a = alpha;

            image.sprite = hasPicture ? item.icon : null;
            image.color = color;
        }

        // -------------- Hover --------------

        public void OnPointerEnter(PointerEventData e)
        {
            hovered = true;
            background.color = hoverColor;
            Panel.Window.ShowHint(currentItem, current);
        }

        public void OnPointerExit(PointerEventData e)
        {
            LeaveHover();
            Panel.Window.ShowHint(null, default);
        }

        void OnDisable()
        {
            LeaveHover();
        }

        void LeaveHover()
        {
            hovered = false;
            background.color = Color.white;
        }

        // -------------- Drag --------------

        public void OnBeginDrag(PointerEventData e)
        {
            dragging = HasItem && e.button == PointerEventData.InputButton.Left;
            if (dragging) Panel.Window.BeginGhost(currentItem, current, e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragging) Panel.Window.MoveGhost(e.position);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (dragging) Panel.Window.EndGhost();
            dragging = false;
        }

        // Called in the released slot (before OnEndDrag)
        public void OnDrop(PointerEventData e)
        {
            SlotView source = e.pointerDrag != null ? e.pointerDrag.GetComponent<SlotView>() : null;
            if (source == null || !source.dragging) return;
            if (source.Panel.Inventory == null || Panel.Inventory == null) return;      // the window was closed meanwhile

            Inventory.Move(source.Panel.Inventory, source.Index, Panel.Inventory, Index, GameManager.Instance.Items);
        }

        // Shift + left click: send the stack to the other inventory
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !HasItem) return;
            if (Keyboard.current == null || !Keyboard.current.shiftKey.isPressed) return;

            Panel.Window.QuickMove(Panel, Index);
        }
    }
}
