using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>Window for exchanging items between two inventories (storage ↔ character, character ↔ character).</summary>
    public class TransferWindow : MonoBehaviour
    {
        public static TransferWindow Instance { get; private set; }

        GameObject windowRoot;
        Text titleLeft;
        Text titleRight;
        RectTransform windowRect;
        InventoryPanel leftPanel;
        InventoryPanel rightPanel;

        GameObject ghost;
        Image ghostImage;
        Text ghostText;

        CharacterAgent owner;
        bool closeWhenOwnerBusy;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        ItemDatabase Items => GameManager.Instance.Items;

        Transform counterpart;     // the other party (storage building or other character)
        float maxDistance;         // close the window when the owner gets farther than this

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            UIFactory.EnsureEventSystem();
            BuildUI();
            windowRoot.SetActive(false);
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
        ///<summary>It displays two inventories. If `invA` is null, only the right side is visible.</summary>
        public void Open(CharacterAgent agent, string titleA, Inventory invA, string titleB, Inventory invB, 
                         bool closeWhenBusy = true, Transform counterpart = null, float maxDistance = 0f)
        {
            owner = agent;
            closeWhenOwnerBusy = closeWhenBusy;
            this.counterpart = counterpart;
            this.maxDistance = maxDistance;

            ApplyLayout(invA == null);
            leftPanel.gameObject.SetActive(invA != null);
            titleLeft.gameObject.SetActive(invA != null);
            titleLeft.text = titleA;
            titleRight.text = titleB;

            leftPanel.Bind(invA);
            rightPanel.Bind(invB);

            windowRoot.SetActive(true);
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
            leftPanel.Unbind();
            rightPanel.Unbind();
            ghost.SetActive(false);
            windowRoot.SetActive(false);
            owner = null;
            counterpart = null;
            maxDistance = 0f;
        }

        void ApplyLayout(bool single)
        {
            // Size of the window
            windowRect.sizeDelta = single ? new Vector2(520f, 290f) : new Vector2(1000f, 600f);
            var rightRect = (RectTransform)rightPanel.transform;

            if (single)
            {
                // The right panel takes up the full width
                UIFactory.Anchor(titleRight.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                                 new Vector2(16f, -52f), new Vector2(-64f, -12f));
                UIFactory.Anchor(rightRect, new Vector2(0f, 0f), new Vector2(1f, 1f),
                                 new Vector2(16f, 16f), new Vector2(-16f, -60f));
            }
            else
            {
                // Two columns
                UIFactory.Anchor(titleRight.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                                 new Vector2(8f, -52f), new Vector2(-64f, -12f));
                UIFactory.Anchor(rightRect, new Vector2(0.5f, 0f), new Vector2(1f, 1f),
                                 new Vector2(8f, 16f), new Vector2(-16f, -60f));
            }
        }

        // ----------- GHOST -----------
        public void BeginGhost(ItemData item, ItemStack stack, Vector2 screenPos)
        {
            if (item != null && item.icon != null)
            {
                ghostImage.sprite = item.icon;
                ghostImage.color = new Color(1f, 1f, 1f, 0.85f);
            }
            else
            {
                Color c = item != null ? item.worldColor : Color.magenta;
                c.a = 0.85f;
                ghostImage.sprite = null;
                ghostImage.color = c;
            }

            ghostText.text = stack.count > 1 ? "x" + stack.count : "";
            ghost.SetActive(true);
            MoveGhost(screenPos);
        }

        public void MoveGhost(Vector2 screenPos)
        {
            ghost.transform.position = screenPos;   // In the overlay canvas world position = screenpixels
        }

        public void EndGhost()
        {
            ghost.SetActive(false);
        }

        // ------- Shift + Click ----------
        public void QuickMove(InventoryPanel from, int index)
        {
            InventoryPanel to = from == leftPanel ? rightPanel : leftPanel;
            if (from.Inventory == null || to.Inventory == null) return;

            ItemStack stack = from.Inventory.Get(index);
            if (stack.IsEmpty) return;

            ItemData item = Items.Get(stack.itemId);
            if (item == null) return;

            int leftover = to.Inventory.Add(item, stack.count); // unplaced remainder
            stack.count = leftover;
            from.Inventory.Set(index, stack);
        }

        // ---------- Setup ------

        void BuildUI()
        {
            var canvasGO = new GameObject("TransferCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);

            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Window
            Image window = UIFactory.NewImage("Window", canvasGO.transform, new Color(0.08f, 0.09f, 0.11f, 0.96f));
            windowRoot = window.gameObject;
            RectTransform wrt = window.rectTransform;
            windowRect = wrt;
            wrt.anchorMin = new Vector2(0.5f, 0.5f);
            wrt.anchorMax = new Vector2(0.5f, 0.5f);
            wrt.sizeDelta = new Vector2(1000f, 600f);
            wrt.anchoredPosition = Vector2.zero;

            // Titles
            titleLeft = UIFactory.NewText("TitleLeft", wrt, "", 22, TextAnchor.MiddleLeft, Color.white);
            UIFactory.Anchor(titleLeft.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f),
                             new Vector2(16f, -52f), new Vector2(-8f, -12f));

            titleRight = UIFactory.NewText("TitleRight", wrt, "", 22, TextAnchor.MiddleLeft, Color.white);
            UIFactory.Anchor(titleRight.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                             new Vector2(8f, -52f), new Vector2(-64f, -12f));

            // Inventory panels
            leftPanel = InventoryPanel.Create(wrt, this);
            UIFactory.Anchor((RectTransform)leftPanel.transform, new Vector2(0f, 0f), new Vector2(0.5f, 1f),
                             new Vector2(16f, 16f), new Vector2(-8f, -60f));

            rightPanel = InventoryPanel.Create(wrt, this);
            UIFactory.Anchor((RectTransform)rightPanel.transform, new Vector2(0.5f, 0f), new Vector2(1f, 1f),
                             new Vector2(8f, 16f), new Vector2(-16f, -60f));

            // Close button
            Image closeImage = UIFactory.NewImage("Close", wrt, new Color(0.7f, 0.2f, 0.2f, 1f));
            RectTransform crt = closeImage.rectTransform;
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.sizeDelta = new Vector2(40f, 40f);
            crt.anchoredPosition = new Vector2(-12f, -10f);

            var button = closeImage.gameObject.AddComponent<Button>();
            button.targetGraphic = closeImage;
            button.onClick.AddListener(Close);

            Text x = UIFactory.NewText("X", crt, "X", 20, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Stretch(x.rectTransform, Vector2.zero, Vector2.zero);

            // The ghost of the dragged object
            ghostImage = UIFactory.NewImage("Ghost", canvasGO.transform, Color.white, false);
            ghost = ghostImage.gameObject;
            ghostImage.rectTransform.sizeDelta = new Vector2(56f, 56f);
            ghostText = UIFactory.NewText("GhostText", ghost.transform, "", 14, TextAnchor.LowerRight, Color.white);
            UIFactory.Stretch(ghostText.rectTransform, Vector2.zero, Vector2.zero);
            ghost.SetActive(false);
        }

    }
}
