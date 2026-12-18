using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>One choice in the order window (a recipe, "train soldiers"...).</summary>
    public class OrderOption
    {
        public string label;
        public string details;          // rich text shown under the list
        public int maxQuantity;         // 0 = cannot be ordered right now
        public float secondsPerUnit;    // effective time for the character (speciality speed included)
        public Action<int> start;       // called with the chosen quantity
    }

    /// <summary>
    /// Temporary IMGUI window: pick an option, choose a quantity with a slider and press Start.
    /// The options are re-read every frame, so the numbers follow the inventory live.
    /// </summary>
    public class OrderWindow : MonoBehaviour
    {
        public static OrderWindow Instance { get; private set; }

        [SerializeField] OrderWindowView windowPrefab;

        static readonly Color SelectedColor = new Color(0.29f, 0.44f, 0.71f, 1f);

        OrderWindowView view;
        Color baseColor = new Color(0.20f, 0.22f, 0.28f, 1f);
        readonly List<Button> optionButtons = new List<Button>();


        CharacterAgent agent;
        Transform counterpart;
        float maxDistance;
        Func<List<OrderOption>> optionsProvider;

        bool isOpen;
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
            if (windowPrefab == null || HudRoot.Instance == null)
            {
                Debug.LogError("OrderWindow: the window prefab is not assigned or there is no HudRoot in the scene.");
                enabled = false;
                return;
            }

            view = Instantiate(windowPrefab, HudRoot.Instance.transform);

            // the normal color of the option buttons comes from the prefab
            if (view.optionButtonPrefab != null) baseColor = view.optionButtonPrefab.colors.normalColor;

            view.startButton.onClick.AddListener(OnStart);
            view.closeButton.onClick.AddListener(Close);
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

            view.title.text = $"<b>{title}</b>";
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

            // one button per option
            while (optionButtons.Count < options.Count)
            {
                Button button = Instantiate(view.optionButtonPrefab, view.optionsContainer);
                int index = optionButtons.Count;
                button.onClick.AddListener(() => Select(index));
                optionButtons.Add(button);
            }

            while (optionButtons.Count > options.Count)
            {
                GameObject last = optionButtons[optionButtons.Count - 1].gameObject;
                last.SetActive(false);                      // leaves the layout at once
                Destroy(last);
                optionButtons.RemoveAt(optionButtons.Count - 1);
            }

            for (int i = 0; i < options.Count; i++)
            {
                SetText(optionButtons[i].GetComponentInChildren<TMP_Text>(true), options[i].label);
                SetNormalColor(optionButtons[i], i == selected ? SelectedColor : baseColor);
            }

            // the chosen option
            OrderOption option = options[selected];
            SetText(view.details, option.details);

            bool canOrder = option.maxQuantity > 0;
            view.cannotOrder.gameObject.SetActive(!canOrder);
            view.quantityGroup.SetActive(canOrder);
            view.startButton.interactable = canOrder;

            if (canOrder)
            {
                quantity = Mathf.Clamp(quantity, 1, option.maxQuantity);

                SetText(view.quantityLabel, $"Quantity: {quantity} / {option.maxQuantity}");

                view.quantitySlider.gameObject.SetActive(option.maxQuantity > 1);
                view.quantitySlider.minValue = 1;
                view.quantitySlider.maxValue = option.maxQuantity;
                view.quantitySlider.SetValueWithoutNotify(quantity);

                SetText(view.timeLabel, $"Total time: {quantity * option.secondsPerUnit:0.#} s");
            }

            refreshing = false;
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

        // ---------- Small helpers ----------
        static void SetText(TMP_Text label, string text)
        {
            if (label != null && label.text != text) label.text = text;
        }

        // the "selected" color is set too, otherwise a clicked button would show the selected color of the prefab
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