using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    public class SlotView : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
    {
        public InventoryPanel Panel { get; private set; }
        public int Index { get; private set; }

        Image icon;
        Text label;
        ItemStack current;
        ItemData currentItem;
        bool dragging;

        public bool HasItem => !current.IsEmpty;

        public static SlotView Create(Transform parent, InventoryPanel panel, int index)
        {
            var bg = UIFactory.NewImage("Slot_" + index, parent, new Color(1f, 1f, 1f, 0.12f));
            var slot = bg.gameObject.AddComponent<SlotView>();
            slot.Panel = panel;
            slot.Index = index;

            slot.icon = UIFactory.NewImage("Icon", bg.transform, Color.white, false);
            UIFactory.Stretch(slot.icon.rectTransform, new Vector2(10f, 16f), new Vector2(-10f, -6f));

            slot.label = UIFactory.NewText("Label", bg.transform, "", 11, TextAnchor.LowerCenter, Color.white);
            UIFactory.Stretch(slot.label.rectTransform, new Vector2(2f, 0f), new Vector2(-2f, 0f));
            slot.label.gameObject.AddComponent<Shadow>();

            slot.Show(default, null);
            return slot;
        }

        public void Show(ItemStack stack, ItemData item)
        {
            current = stack;
            currentItem = item;

            if(stack.IsEmpty)
            {
                icon.enabled = false;
                label.text = "";
                return;
            }

            icon.enabled = true;
            if (item != null && item.icon != null)
            {
                icon.sprite = item.icon;
                icon.color = Color.white;
            }
            else
            {
                icon.sprite = null;             // there isnt sprite
                item.worldColor = item != null ? item.worldColor : Color.magenta;
            }

            string itemName = item != null ? item.displayName : stack.itemId;
            label.text = stack.count > 1 ? $"{itemName} x{stack.count}" : itemName;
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

            Inventory.Move(source.Panel.Inventory, source.Index, Panel.Inventory, Index, GameManager.Instance.Items);
        }

        // Shift + left click: send stact to other inventory
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !HasItem) return;
            if (Keyboard.current == null || !Keyboard.current.shiftKey.isPressed) return;

            Panel.Window.QuickMove(Panel, Index);
        }
    }
}
