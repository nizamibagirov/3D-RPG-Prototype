using UnityEngine;
using UnityEngine.InputSystem;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The game menu (Esc): resume, save to a slot, load from a slot, quit. The game is paused while it is open.
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        public static GameMenu Instance { get; private set; }

        /// <summary>True while the menu is open (the clicks in the world are ignored).</summary>
        public static bool PointerOver => Instance != null && Instance.isOpen;

        [SerializeField] GameMenuView windowPrefab;

        GameMenuView view;
        SaveSlotRowView[] rows;
        SaveHeader[] headers;


        bool isOpen;
        float previousScale = 1f;
        string confirmLoadSlot;
        float nextRefresh;

        static string[] Slots => new[]
{
            SaveSystem.AutoSlot,
            SaveSystem.ManualSlot(1),
            SaveSystem.ManualSlot(2),
            SaveSystem.ManualSlot(3)
        };

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (windowPrefab == null || HudRoot.Instance == null || HudRoot.Instance.modalContainer == null)
            {
                Debug.LogError("GameMenu: the window prefab is not assigned or the HudRoot has no Modal Container.");
                enabled = false;
                return;
            }

            view = Instantiate(windowPrefab, HudRoot.Instance.modalContainer);

            // one row per slot: the autosave can only be loaded
            string[] slots = Slots;
            rows = new SaveSlotRowView[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                SaveSlotRowView row = Instantiate(view.slotRowPrefab, view.slotsContainer);
                row.title.text = i == 0 ? "Autosave" : $"Slot {i}";
                row.saveButton.onClick.AddListener(() => OnSave(index));
                row.loadButton.onClick.AddListener(() => confirmLoadSlot = Slots[index]);
                rows[i] = row;
            }

            view.yesButton.onClick.AddListener(OnConfirmLoad);
            view.noButton.onClick.AddListener(() => confirmLoadSlot = null);
            view.resumeButton.onClick.AddListener(Close);
            view.quitButton.onClick.AddListener(Quit);
            view.folderLabel.text = $"Saves folder: {SaveSystem.FolderPath}";

            view.gameObject.SetActive(false);
        }


        private void OnDestroy()
        {
            if (isOpen) Time.timeScale = previousScale > 0f ? previousScale : 1f;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (isOpen) Close();
                else TryOpen();
            }

            if (isOpen && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.1f;
                Refresh();
            }
        }

        void TryOpen()
        {
            if (view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.State == null || gm.State.result != GameResult.None) return;

            // the night must be finished first
            if (NightWindow.PointerOver || NightSequence.Blocking) return;

            previousScale = Time.timeScale;
            Time.timeScale = 0f;
            RefreshHeaders();
            confirmLoadSlot = null;
            isOpen = true;

            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();
            Refresh();
        }

        void Close()
        {
            isOpen = false;
            confirmLoadSlot = null;
            Time.timeScale = previousScale > 0f ? previousScale : 1f;

            if (view != null) view.gameObject.SetActive(false);
        }

        void RefreshHeaders()
        {
            string[] slots = Slots;
            headers = new SaveHeader[slots.Length];
            for (int i = 0; i < slots.Length; i++) headers[i] = SaveSystem.ReadHeader(slots[i]);
        }

        void OnSave(int index)
        {
            SaveManager saves = SaveManager.Instance;
            if (saves == null) return;

            saves.Save(Slots[index]);
            RefreshHeaders();
        }

        void OnConfirmLoad()
        {
            SaveManager saves = SaveManager.Instance;
            string slot = confirmLoadSlot;
            if (saves == null || slot == null) return;

            // Load() sets the time scale back and reloads the scene
            isOpen = false;
            confirmLoadSlot = null;
            view.gameObject.SetActive(false);
            saves.Load(slot);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Refresh()
        {
            SaveManager saves = SaveManager.Instance;

            string reason = null;
            bool canSave = saves != null && saves.CanSave(out reason);
            UIHelper.SetOptional(view.reason, canSave ? null : reason);

            for (int i = 0; i < rows.Length; i++)
            {
                SaveHeader h = headers != null && i < headers.Length ? headers[i] : null;

                UIHelper.SetText(rows[i].info, h == null
                    ? "<color=#888888>empty</color>"
                    : $"Day {h.day}, {h.phase}   <color=#aaaaaa>{h.savedAt}</color>");

                rows[i].saveButton.interactable = canSave && i != 0;     // the autosave is written by the game only
                rows[i].loadButton.interactable = saves != null && h != null;
            }

            UIHelper.SetActive(view.confirmGroup, confirmLoadSlot != null);
        }
    }
}
