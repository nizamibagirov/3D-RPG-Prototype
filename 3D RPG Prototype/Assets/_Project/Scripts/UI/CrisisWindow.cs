using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _3DRPGPrototype
{
    /// <summary>One slider in a crisis window (an item to give, soldiers to send...).</summary>
    public class CrisisSlider
    {
        public string label;
        public Func<int> max;       // read every frame, so the limit follows the inventory live
        public int value;           // changed by the window
    }

    /// <summary>One section of the window ("Talk", "Use force").</summary>
    public class CrisisTab
    {
        public string title;
        public string intro;
        public JobKind kind = JobKind.None;            // decides which specialty speed applies
        public float seconds = 6f;                     // time for a character with speed 1
        public List<CrisisSlider> sliders = new List<CrisisSlider>();
        public Func<int[], string> preview;            // rich text built from the slider values (every frame)
        public Func<int[], string> blockedReason;      // not null: cannot start with these values
        public Action<CharacterAgent, int[]> execute;   // runs when the job finishes

        public int[] Values()
        {
            var values = new int[sliders.Count];
            for (int i = 0; i < values.Length; i++) values[i] = sliders[i].value;
            return values;
        }
    }

    /// <summary>
    /// Temporary IMGUI window with tabs, sliders and a live preview of the result.
    /// Like OrderWindow it closes when the character walks away or another one is selected.
    /// </summary>
    public class CrisisWindow : MonoBehaviour
    {
        public static CrisisWindow Instance { get; private set; }

        /// <summary>True while the mouse is over the window (the click controller must ignore clicks then).</summary>
        public static bool PointerOver { get; private set; }

        const float Width = 480f;
        const float Height = 500f;

        CharacterAgent agent;
        Transform counterpart;
        float maxDistance;
        string title;
        Func<string> header;
        List<CrisisTab> tabs;
        Action<CharacterAgent, CrisisTab, int[]> onStart;

        bool isOpen;
        int selected;
        GUIStyle richStyle;

        Rect WindowRect => new Rect((Screen.width - Width) * 0.5f, 70f, Width, Height);

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            PointerOver = false;
        }

        public void Open(CharacterAgent agent, Transform counterpart, float maxDistance, string title,
                        Func<string> header, List<CrisisTab> tabs, Action<CharacterAgent, CrisisTab, int[]> onStart)
        {
            this.agent = agent;
            this.counterpart = counterpart;
            this.maxDistance = maxDistance;
            this.title = title;
            this.header = header;
            this.tabs = tabs;
            this.onStart = onStart;

            selected = 0;
            isOpen = true;
        }

        public void Close()
        {
            isOpen = false;
            agent = null;
            tabs = null;
            onStart = null;
            PointerOver = false;
        }

        private void Update()
        {
            PointerOver = false;
            if (!isOpen) return;

            bool selectionChanged = CharacterRoster.Instance != null && CharacterRoster.Instance.Selected != agent;
            if (agent == null || selectionChanged || TooFar())
            {
                Close();
                return;
            }

            if (Mouse.current != null)
            {
                Vector2 m = Mouse.current.position.ReadValue();
                Rect r = WindowRect;

                // IMGUI y starts at the top, the mouse position y starts at the bottom
                PointerOver = m.x >= r.xMin && m.x <= r.xMax &&
                              m.y >= Screen.height - r.yMax && m.y <= Screen.height - r.yMin;
            }
        }

        bool TooFar()
        {
            if (counterpart == null) return false;

            Vector3 d = counterpart.position - agent.transform.position;
            d.y = 0f;
            return d.magnitude > maxDistance;
        }

        private void OnGUI()
        {
            if (!isOpen || tabs == null || tabs.Count == 0) return;

            selected = Mathf.Clamp(selected, 0, tabs.Count - 1);

            if (richStyle == null)
                richStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

            GUILayout.BeginArea(WindowRect, GUI.skin.box);

            GUILayout.Label($"<b>{title}</b>", richStyle);
            if (header != null) GUILayout.Label(header(), richStyle);
            GUILayout.Space(4);

            // tabs
            GUILayout.BeginHorizontal();
            for (int i = 0; i < tabs.Count; i++)
            {
                bool on = GUILayout.Toggle(selected == i, tabs[i].title, "Button");
                if (on && selected != i) selected = i;
            }
            GUILayout.EndHorizontal();

            CrisisTab tab = tabs[selected];

            GUILayout.Space(6);
            if (!string.IsNullOrEmpty(tab.intro)) GUILayout.Label($"<i>{tab.intro}</i>", richStyle);
            GUILayout.Space(4);

            // sliders
            foreach (CrisisSlider slider in tab.sliders)
            {
                int max = Mathf.Max(0, slider.max());
                slider.value = Mathf.Clamp(slider.value, 0, max);

                GUILayout.Label($"{slider.label}: {slider.value} / {max}");
                if (max > 0)
                    slider.value = Mathf.RoundToInt(GUILayout.HorizontalSlider(slider.value, 0, max));
            }

            int[] values = tab.Values();

            // live preview
            GUILayout.Space(6);
            if (tab.preview != null) GUILayout.Label(tab.preview(values), richStyle);

            float speed = Mathf.Max(0.01f, agent.SpeedFor(tab.kind));
            GUILayout.Label($"Time: {tab.seconds / speed:0.#} s");

            GUILayout.FlexibleSpace();

            string blocked = tab.blockedReason != null ? tab.blockedReason(values) : null;
            if (blocked != null) GUILayout.Label($"<color=#ff6666>{blocked}</color>", richStyle);

            GUILayout.BeginHorizontal();

            GUI.enabled = blocked == null;
            if (GUILayout.Button("Start"))
            {
                Action<CharacterAgent, CrisisTab, int[]> start = onStart;
                CharacterAgent starter = agent;

                Close();                            // close first: starting the job changes what we show
                start?.Invoke(starter, tab, values);
            }
            GUI.enabled = true;

            if (GUILayout.Button("Close")) Close();

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
