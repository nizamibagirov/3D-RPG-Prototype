using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

        [SerializeField] CrisisWindowView windowPrefab;

        static readonly Color SelectedColor = new Color(0.29f, 0.44f, 0.71f, 1f);

        CrisisWindowView view;
        Color baseColor = new Color(0.20f, 0.22f, 0.28f, 1f);
        readonly List<Button> tabButtons = new List<Button>();
        readonly List<CrisisSliderRowView> sliderRows = new List<CrisisSliderRowView>();


        CharacterAgent agent;
        Transform counterpart;
        float maxDistance;
        Func<string> header;
        List<CrisisTab> tabs;
        Action<CharacterAgent, CrisisTab, int[]> onStart;

        bool isOpen;
        public bool IsOpen => isOpen;
        bool refreshing;
        int selected;
        float nextRefresh;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (windowPrefab == null || HudRoot.Instance == null)
            {
                Debug.LogError("CrisisWindow: the window prefab is not assigned or there is no HudRoot in the scene.");
                enabled = false;
                return;
            }

            view = Instantiate(windowPrefab, HudRoot.Instance.transform);

            // the normal color of the tab buttons comes from the prefab
            if (view.tabButtonPrefab != null) baseColor = view.tabButtonPrefab.colors.normalColor;

            view.startButton.onClick.AddListener(OnStart);
            view.closeButton.onClick.AddListener(Close);

            view.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Open(CharacterAgent agent, Transform counterpart, float maxDistance, string title,
                        Func<string> header, List<CrisisTab> tabs, Action<CharacterAgent, CrisisTab, int[]> onStart)
        {
            if (view == null) return;

            this.agent = agent;
            this.counterpart = counterpart;
            this.maxDistance = maxDistance;
            this.header = header;
            this.tabs = tabs;
            this.onStart = onStart;

            selected = 0;
            isOpen = true;

            view.title.text = $"<b>{title}</b>";
            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();

            BuildTabs();
            BuildSliders();
            Refresh();
        }

        public void Close()
        {
            isOpen = false;
            agent = null;
            tabs = null;
            onStart = null;

            if (view != null) view.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isOpen) return;

            bool selectionChanged = CharacterRoster.Instance != null && CharacterRoster.Instance.Selected != agent;
            if (agent == null || selectionChanged || TooFar())
            {
                Close();
                return;
            }

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.1f;
                Refresh();
            }
        }

        bool TooFar()
        {
            if (counterpart == null) return false;

            Vector3 d = counterpart.position - agent.transform.position;
            d.y = 0f;
            return d.magnitude > maxDistance;
        }

        // ---------- Building the tabs and the sliders (when the window opens or the tab changes) ----------
        void BuildTabs()
        {
            Clear(view.tabsContainer);
            tabButtons.Clear();

            if (tabs == null) return;

            for (int i = 0; i < tabs.Count; i++)
            {
                int index = i;
                Button button = Instantiate(view.tabButtonPrefab, view.tabsContainer);
                button.GetComponentInChildren<TMP_Text>(true).text = tabs[i].title;
                button.onClick.AddListener(() => SelectTab(index));
                tabButtons.Add(button);
            }
        }

        void BuildSliders()
        {
            Clear(view.slidersContainer);
            sliderRows.Clear();

            if (tabs == null || tabs.Count == 0) return;

            CrisisTab tab = tabs[Mathf.Clamp(selected, 0, tabs.Count - 1)];

            foreach (CrisisSlider crisisSlider in tab.sliders)
            {
                CrisisSlider data = crisisSlider;       // copy for the lambda

                CrisisSliderRowView row = Instantiate(view.sliderRowPrefab, view.slidersContainer);
                row.slider.wholeNumbers = true;
                row.slider.minValue = 0;
                row.slider.onValueChanged.AddListener(value =>
                {
                    if (refreshing) return;             // the window itself moved the slider

                    data.value = Mathf.RoundToInt(value);
                    Refresh();
                });

                sliderRows.Add(row);
            }
        }

        void SelectTab(int index)
        {
            selected = index;
            BuildSliders();
            Refresh();
        }

        static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);                 // leaves the layout at once (Destroy waits for the frame end)
                Destroy(child);
            }
        }

        // ---------- Showing the numbers (a few times per second) ----------
        void Refresh()
        {
            if (!isOpen || tabs == null || tabs.Count == 0) return;

            refreshing = true;

            selected = Mathf.Clamp(selected, 0, tabs.Count - 1);
            CrisisTab tab = tabs[selected];

            SetOptional(view.header, header != null ? header() : null);

            for (int i = 0; i < tabButtons.Count; i++)
                SetNormalColor(tabButtons[i], i == selected ? SelectedColor : baseColor);

            SetOptional(view.intro, string.IsNullOrEmpty(tab.intro) ? null : $"<i>{tab.intro}</i>");

            // sliders
            for (int i = 0; i < tab.sliders.Count && i < sliderRows.Count; i++)
            {
                CrisisSlider data = tab.sliders[i];
                CrisisSliderRowView row = sliderRows[i];

                int max = Mathf.Max(0, data.max());
                data.value = Mathf.Clamp(data.value, 0, max);

                row.slider.maxValue = max;
                row.slider.SetValueWithoutNotify(data.value);
                row.slider.gameObject.SetActive(max > 0);

                SetText(row.label, $"{data.label}: {data.value} / {max}");
            }

            int[] values = tab.Values();

            SetOptional(view.preview, tab.preview != null ? tab.preview(values) : null);

            float speed = Mathf.Max(0.01f, agent.SpeedFor(tab.kind));
            SetText(view.timeLabel, $"Time: {tab.seconds / speed:0.#} s");

            string blockedText = tab.blockedReason != null ? tab.blockedReason(values) : null;
            SetOptional(view.blocked, blockedText);
            view.startButton.interactable = blockedText == null;

            refreshing = false;
        }

        void OnStart()
        {
            if (!isOpen || tabs == null || tabs.Count == 0) return;

            CrisisTab tab = tabs[Mathf.Clamp(selected, 0, tabs.Count - 1)];
            int[] values = tab.Values();

            if (tab.blockedReason != null && tab.blockedReason(values) != null) return;

            Action<CharacterAgent, CrisisTab, int[]> start = onStart;
            CharacterAgent starter = agent;

            Close();                            // close first: starting the job changes what we show
            start?.Invoke(starter, tab, values);
        }

        // ---------- Small helpers ----------
        static void SetText(TMP_Text label, string text)
        {
            if (label != null && label.text != text) label.text = text;
        }

        // an empty text is hidden, so it takes no place in the layout
        static void SetOptional(TMP_Text label, string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            if (label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
            if (show) SetText(label, text);
        }

        static void SetNormalColor(Button button, Color color)
        {
            ColorBlock colors = button.colors;
            if (colors.normalColor == color) return;

            colors.normalColor = color;
            colors.selectedColor = color;
            button.colors = colors;
        }
    }
}
