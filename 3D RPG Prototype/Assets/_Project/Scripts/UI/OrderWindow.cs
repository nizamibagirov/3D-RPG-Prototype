using System;
using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Something that one unit of an order needs (a material, a conscript...).</summary>
    public class OrderNeed
    {
        public readonly Sprite icon;
        public readonly string name;
        public readonly int have;
        public readonly int need;

        public OrderNeed(Sprite icon, string name, int have, int need)
        {
            this.icon = icon;
            this.name = name;
            this.have = have;
            this.need = need;
        }

        public OrderNeed(ItemData item, int have, int need) : this(item.icon, item.displayName, have, need) { }
    }

    /// <summary>One choice in the order window (a recipe, "train soldiers"...).</summary>
    public class OrderOption
    {
        public string label;
        public Sprite icon;
        public string needsTitle;       // written above the needs
        public List<OrderNeed> needs;   // for one unit
        public string details;          // optional rich text
        public int maxQuantity;         // 0 = cannot be ordered right now
        public float secondsPerUnit;    // effective time for the character (speciality speed included)
        public Action<int> start;       // called with the chosen quantity
    }

    /// <summary>
    /// Logic of the order window (the look is in the OrderPanel prefab): pick an option, choose a quantity and press Start.
    /// The options are re-read all the time, so the numbers follow the inventory live.
    /// </summary>
    public class OrderWindow : MonoBehaviour
    {
        public static OrderWindow Instance { get; private set; }

        [Tooltip("Assigned by the menu Tools > Village > UI > Put New Windows Into The Game")]
        [SerializeField] OrderPanelView panelPrefab;

        static readonly Color Good = new Color32(0x3F, 0x73, 0x27, 255);
        static readonly Color Bad = new Color32(0xAB, 0x2F, 0x24, 255);

        OrderPanelView view;
        readonly List<OrderOptionView> optionViews = new List<OrderOptionView>();
        readonly List<OrderNeedView> needViews = new List<OrderNeedView>();

        CharacterAgent agent;
        Transform counterpart;
        float maxDistance;
        Func<List<OrderOption>> optionsProvider;

        bool isOpen;
        public bool IsOpen => isOpen;
        bool refreshing;
        int selected;
        int quantity = 1;
        float nextRefresh;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (panelPrefab == null || HudRoot.Instance == null)
            {
                Debug.LogError("OrderWindow: the panel prefab is not assigned. Run Tools > Village > UI > Put New Windows Into The Game.");
                enabled = false;
                return;
            }

            view = Instantiate(panelPrefab, HudRoot.Instance.transform);
            view.optionTemplate.gameObject.SetActive(false);
            view.needTemplate.gameObject.SetActive(false);

            view.startButton.onClick.AddListener(OnStart);
            view.closeButton.onClick.AddListener(Close);
            view.crossButton.onClick.AddListener(Close);
            view.quantitySlider.wholeNumbers = true;
            view.quantitySlider.onValueChanged.AddListener(OnQuantityChanged);

            view.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Open(CharacterAgent agent, Transform counterpart, float maxDistance, string title,
                         Func<List<OrderOption>> optionsProvider)
        {
            if (view == null) return;

            this.agent = agent;
            this.counterpart = counterpart;
            this.maxDistance = maxDistance;
            this.optionsProvider = optionsProvider;

            selected = 0;
            quantity = 1;
            isOpen = true;

            view.title.text = title;
            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();

            Refresh();
        }

        public void Close()
        {
            isOpen = false;
            agent = null;
            optionsProvider = null;

            if (view != null) view.gameObject.SetActive(false);
        }

        /// <summary>Colored requirement line: green when enough, red when missing.</summary>
        public static string Requirement(string itemName, int have, int need)
        {
            string color = have >= need ? "#88ff88" : "#ff6666";
            return $"  <color={color}>{itemName}: {have}/{need}</color>";
        }

        private void Update()
        {
            if (!isOpen) return;

            // close when the character walks away or another character is selected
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

        // ---------- Showing the options ----------
        void Refresh()
        {
            if (!isOpen || optionsProvider == null) return;

            List<OrderOption> options = optionsProvider();
            if (options == null || options.Count == 0) return;

            refreshing = true;

            selected = Mathf.Clamp(selected, 0, options.Count - 1);

            ShowOptions(options);
            ShowChosen(options[selected]);

            refreshing = false;
        }

        void ShowOptions(List<OrderOption> options)
        {
            // one button per option
            while (optionViews.Count < options.Count)
            {
                OrderOptionView created = Instantiate(view.optionTemplate, view.optionsContainer);
                int index = optionViews.Count;              // copy for the lambda
                created.button.onClick.AddListener(() => Select(index));
                optionViews.Add(created);
            }

            for (int i = 0; i < optionViews.Count; i++)
            {
                OrderOptionView row = optionViews[i];
                UIHelper.SetActive(row.gameObject, i < options.Count);
                if (i >= options.Count) continue;

                OrderOption option = options[i];
                row.Show(option.icon, option.label, option.maxQuantity > 0 ? "up to " + option.maxQuantity : "not possible now", i == selected);
            }
        }

        void ShowChosen(OrderOption option)
        {
            UIHelper.SetText(view.optionTitle, option.label);
            UIHelper.SetText(view.timeEach, $"{option.secondsPerUnit:0.#} s each");
            UIHelper.SetOptional(view.needsTitle, option.needsTitle);
            UIHelper.SetOptional(view.details, option.details);

            int count = option.needs != null ? option.needs.Count : 0;
            while (needViews.Count < count) needViews.Add(Instantiate(view.needTemplate, view.needsContainer));
            for (int i = 0; i < needViews.Count; i++)
            {
                UIHelper.SetActive(needViews[i].gameObject, i < count);
                if (i >= count) continue;

                OrderNeed need = option.needs[i];
                needViews[i].icon.sprite = need.icon;
                needViews[i].icon.enabled = need.icon != null;
                UIHelper.SetText(needViews[i].title, need.name);
                UIHelper.SetText(needViews[i].count, need.have + " / " + need.need);
                needViews[i].count.color = need.have >= need.need ? Good : Bad;
            }

            bool canOrder = option.maxQuantity > 0;
            UIHelper.SetActive(view.cannotOrder.gameObject, !canOrder);
            UIHelper.SetActive(view.quantityGroup, canOrder);
            view.startButton.interactable = canOrder;
            if (!canOrder) return;

            quantity = Mathf.Clamp(quantity, 1, option.maxQuantity);
            UIHelper.SetText(view.quantityLabel, quantity + " / " + option.maxQuantity);

            UIHelper.SetActive(view.quantitySlider.gameObject, option.maxQuantity > 1);
            view.quantitySlider.minValue = 1;
            view.quantitySlider.maxValue = option.maxQuantity;
            view.quantitySlider.SetValueWithoutNotify(quantity);

            UIHelper.SetText(view.timeLabel, $"{quantity * option.secondsPerUnit:0.#} s");
        }

        void Select(int index)
        {
            selected = index;
            quantity = 1;
            Refresh();
        }

        void OnQuantityChanged(float value)
        {
            if (refreshing) return;         // the window itself moved the slider

            quantity = Mathf.RoundToInt(value);
            Refresh();
        }

        void OnStart()
        {
            if (!isOpen || optionsProvider == null) return;

            List<OrderOption> options = optionsProvider();
            if (options == null || options.Count == 0) return;

            OrderOption option = options[Mathf.Clamp(selected, 0, options.Count - 1)];
            if (option.maxQuantity <= 0) return;

            Action<int> start = option.start;
            int chosen = Mathf.Clamp(quantity, 1, option.maxQuantity);

            Close();                          // close first: starting the order may change what we show
            start?.Invoke(chosen);
        }
    }
}
