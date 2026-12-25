using UnityEngine;
using UnityEngine.InputSystem;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Logic of the window for exchanging items between two inventories (storage <-> character, character <-> character).
    /// The look is in the TransferPanel prefab.
    /// </summary>
    public class TransferWindow : MonoBehaviour
    {
        public static TransferWindow Instance { get; private set; }

        const int MinRows = 2;
        const int MaxRows = 5;          // more rows are reached by scrolling

        [Tooltip("Assigned by the menu Tools > Village > UI > Put New Windows Into The Game")]
        [SerializeField] TransferPanelView panelPrefab;

        TransferPanelView view;
        CharacterAgent owner;
        bool closeWhenOwnerBusy;
        bool single;                // only the inventory of one character is shown

        Transform counterpart;      // the other party (storage building or other character)
        float maxDistance;          // close the window when the owner gets farther than this

        public bool IsOpen => view != null && view.gameObject.activeSelf;

        ItemDatabase Items => GameManager.Instance.Items;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (panelPrefab == null || HudRoot.Instance == null)
            {
                Debug.LogError("TransferWindow: the panel prefab is not assigned. Run Tools > Village > UI > Put New Windows Into The Game.");
                enabled = false;
                return;
            }

            view = Instantiate(panelPrefab, HudRoot.Instance.transform);
            view.left.Init(this);
            view.right.Init(this);
            view.closeButton.onClick.AddListener(Close);
            view.ghost.gameObject.SetActive(false);
            view.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            // Close the window if the player gives another command to the character
            if (closeWhenOwnerBusy && owner != null && owner.State != AgentState.Idle)
                Close();

            // Close when the owner and the other party drift apart
            if (owner != null && counterpart != null && maxDistance > 0f)
            {
                Vector3 d = counterpart.position - owner.transform.position;
                d.y = 0f;
                if (d.magnitude > maxDistance) Close();
            }
        }

        // ------------ Open-Close ----------------
        /// <summary>It displays two inventories. If `invA` is null, only the right side is visible.</summary>
        public void Open(CharacterAgent agent, string titleA, Inventory invA, string titleB, Inventory invB,
                         bool closeWhenBusy = true, Transform counterpart = null, float maxDistance = 0f)
        {
            if (view == null) return;

            owner = agent;
            closeWhenOwnerBusy = closeWhenBusy;
            this.counterpart = counterpart;
            this.maxDistance = maxDistance;
            single = invA == null;

            view.title.text = single ? titleB : "Exchange";
            view.leftColumn.SetActive(!single);
            view.leftTitle.text = titleA;
            view.rightTitle.text = titleB;
            view.rightTitle.gameObject.SetActive(!single);      // the name is already in the ribbon

            // both sides are equally high
            int rows = view.right.RowsFor(invB);
            if (!single) rows = Mathf.Max(rows, view.left.RowsFor(invA));
            rows = Mathf.Clamp(rows, MinRows, MaxRows);
            view.left.SetVisibleRows(rows);
            view.right.SetVisibleRows(rows);

            view.left.Bind(invA);
            view.right.Bind(invB);

            ShowHint(null, default);
            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();
        }

        /// <summary>E key: open/close the character's inventory only</summary>
        public void ToggleCharacter(CharacterAgent agent)
        {
            if (IsOpen)
            {
                Close();
                return;
            }
            Open(agent, null, null, agent.DisplayName, agent.Inventory, false);
        }

        public void Close()
        {
            owner = null;
            counterpart = null;
            maxDistance = 0f;

            if (view == null) return;

            view.left.Unbind();
            view.right.Unbind();
            view.ghost.gameObject.SetActive(false);
            view.gameObject.SetActive(false);
        }

        /// <summary>The line at the bottom: the item under the mouse or a short help.</summary>
        public void ShowHint(ItemData item, ItemStack stack)
        {
            if (view == null) return;

            string text = !stack.IsEmpty ? $"<b>{(item != null ? item.displayName : stack.itemId)}</b>  x{stack.count}"
                        : single ? "Drag an item to move it to another place"
                        : "Drag an item to move it, Shift + click sends the whole stack";
            UIHelper.SetText(view.hint, text);
        }

        // ----------- Ghost (the dragged item) -----------
        public void BeginGhost(ItemData item, ItemStack stack, Vector2 screenPos)
        {
            SlotView.ShowIcon(view.ghost, item, 0.85f);
            view.ghostCount.text = stack.count > 1 ? stack.count.ToString() : "";
            view.ghost.gameObject.SetActive(true);
            GameAudio.Play(SoundId.Item);
            MoveGhost(screenPos);
        }

        public void MoveGhost(Vector2 screenPos)
        {
            view.ghost.transform.position = screenPos;      // in an overlay canvas world position = screen pixels
        }

        public void EndGhost()
        {
            if (view == null) return;

            if (view.ghost.gameObject.activeSelf) GameAudio.Play(SoundId.Item);
            view.ghost.gameObject.SetActive(false);
        }

        // ------- Shift + Click ----------
        public void QuickMove(InventoryPanel from, int index)
        {
            InventoryPanel to = from == view.left ? view.right : view.left;
            if (from.Inventory == null || to.Inventory == null) return;

            ItemStack stack = from.Inventory.Get(index);
            if (stack.IsEmpty) return;

            ItemData item = Items.Get(stack.itemId);
            if (item == null) return;

            int leftover = to.Inventory.Add(item, stack.count); // unplaced remainder
            stack.count = leftover;
            from.Inventory.Set(index, stack);
            GameAudio.Play(SoundId.Item);
        }
    }
}
