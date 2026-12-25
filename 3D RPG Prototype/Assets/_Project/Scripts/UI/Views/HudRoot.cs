using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace _3DRPGPrototype
{
    public enum HudSide { Left, Right }

    /// <summary>
    /// The root of the HUD (stands once in the scene). Holds the two panel columns, the message container
    /// and the tooltip. The fields are assigned by hand in the Inspector.
    /// </summary>
    public class HudRoot : MonoBehaviour
    {
        public static HudRoot Instance { get; private set; }

        public RectTransform leftColumn;
        public RectTransform rightColumn;
        public RectTransform messageContainer;
        public RectTransform tooltipPanel;
        public TextMeshProUGUI tooltipLabel;

        // the canvas of the modal windows (Morning, Night, GameEnd, GameMenu, NightSequence)
        public RectTransform modalContainer;

        // the prefab of the text above a character
        public AgentLabelView agentLabelPrefab;

        public Canvas Canvas { get; private set; }

        readonly Dictionary<Transform, int> orders = new Dictionary<Transform, int>();

        private void Awake()
        {
            Instance = this;
            Canvas = GetComponent<Canvas>();
            UIFactory.EnsureEventSystem();          // one EventSystem that uses the new Input System
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Instantiates a panel prefab into a column. A lower order is higher in the column.</summary>
        public T AddPanel<T>(T prefab, HudSide side, int order) where T : Component
        {
            RectTransform column = side == HudSide.Left ? leftColumn : rightColumn;
            T instance = Instantiate(prefab, column);
            orders[instance.transform] = order;

            // the panels are created in an unknown order, so sort the column
            var children = new List<Transform>();
            foreach (Transform child in column) children.Add(child);
            children.Sort((a, b) => OrderOf(a).CompareTo(OrderOf(b)));
            for (int i = 0; i < children.Count; i++) children[i].SetSiblingIndex(i);

            return instance;
        }

        /// <summary>Hides everything on the screen except the windows (the night animation shows only its own button).</summary>
        public void SetHidden(bool hidden)
        {
            foreach (Transform child in transform)
            {
                if (child == modalContainer) continue;

                CanvasGroup group = child.GetComponent<CanvasGroup>();
                if (group == null)
                {
                    if (!hidden) continue;
                    group = child.gameObject.AddComponent<CanvasGroup>();
                }

                group.alpha = hidden ? 0f : 1f;
                group.interactable = group.blocksRaycasts = !hidden;
            }
        }

        int OrderOf(Transform t) => orders.TryGetValue(t, out int order) ? order : 0;
    }
}
