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

        const float Width = 640f;

        bool isOpen;
        float previousScale = 1f;
        string confirmLoadSlot;
        SaveHeader[] headers;
        GUIStyle richStyle;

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

        private void OnDestroy()
        {
            if (isOpen) Time.timeScale = previousScale > 0f ? previousScale : 1f;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            if (isOpen) Close();
            else TryOpen();
        }

        void TryOpen()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.State == null || gm.State.result != GameResult.None) return;

            // the night must be finished first
            if (NightWindow.PointerOver || NightSequence.Blocking) return;

            previousScale = Time.timeScale;
            Time.timeScale = 0f;
            RefreshHeaders();
            confirmLoadSlot = null;
            isOpen = true;
        }

        void Close()
        {
            isOpen = false;
            confirmLoadSlot = null;
            Time.timeScale = previousScale > 0f ? previousScale : 1f;
        }

        void RefreshHeaders()
        {
            string[] slots = Slots;
            headers = new SaveHeader[slots.Length];
            for (int i = 0; i < slots.Length; i++) headers[i] = SaveSystem.ReadHeader(slots[i]);
        }

        string Describe(int index)
        {
            SaveHeader h = headers != null && index < headers.Length ? headers[index] : null;
            return h == null ? "<color=#888888>empty</color>" : $"Day {h.day}, {h.phase}   <color=#aaaaaa>{h.savedAt}</color>";
        }

        void OnGUI()
        {
            if (!isOpen) return;

            GUI.depth = -15;

            if (richStyle == null)
                richStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

            SaveManager saves = SaveManager.Instance;
            string[] slots = Slots;

            // dim the screen
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            const float height = 460f;
            var rect = new Rect((Screen.width - Width) * 0.5f, (Screen.height - height) * 0.5f, Width, height);

            GUILayout.BeginArea(rect, GUI.skin.box);

            GUILayout.Label("<b>Game menu</b>", richStyle);
            GUILayout.Space(6);

            string reason = null;
            bool canSave = saves != null && saves.CanSave(out reason);
            if (!canSave && reason != null)
                GUILayout.Label($"<color=#ffcc66>{reason}</color>", richStyle);

            GUILayout.Space(4);

            for (int i = 0; i < slots.Length; i++)
            {
                bool isAuto = i == 0;
                string title = isAuto ? "Autosave" : $"Slot {i}";

                GUILayout.BeginHorizontal();
                GUILayout.Label($"<b>{title}</b>", richStyle, GUILayout.Width(80));
                GUILayout.Label(Describe(i), richStyle, GUILayout.Width(330));

                GUI.enabled = canSave && !isAuto;
                if (GUILayout.Button("Save", GUILayout.Width(70)) && saves != null)
                {
                    saves.Save(slots[i]);
                    RefreshHeaders();
                }

                GUI.enabled = saves != null && headers != null && headers[i] != null;
                if (GUILayout.Button("Load", GUILayout.Width(70))) confirmLoadSlot = slots[i];

                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }

            // the confirmation of a load (the current progress is lost)
            if (confirmLoadSlot != null)
            {
                GUILayout.Space(10);
                GUILayout.Label("<color=#ffcc66>Load this save? The current progress will be lost.</color>", richStyle);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Yes, load"))
                {
                    string slot = confirmLoadSlot;
                    isOpen = false;
                    confirmLoadSlot = null;
                    saves.Load(slot);
                }
                if (GUILayout.Button("No")) confirmLoadSlot = null;
                GUILayout.EndHorizontal();
            }

            GUILayout.FlexibleSpace();

            GUILayout.Label($"<color=#888888>Saves folder: {SaveSystem.FolderPath}</color>", richStyle);
            GUILayout.Space(4);

            if (GUILayout.Button("Resume (Esc)", GUILayout.Height(30))) Close();

            if (GUILayout.Button("Quit game", GUILayout.Height(30)))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }

            GUILayout.EndArea();
        }
    }
}
