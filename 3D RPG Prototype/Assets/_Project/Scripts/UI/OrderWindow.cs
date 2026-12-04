using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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

        /// <summary>True while the mouse is over the window (the click controller must ignore clicks then).</summary>
        public static bool PointerOver { get; private set; }

        const float Width = 460f;
        const float Height = 380f;

        CharacterAgent agent;
        Transform counterpart;
        float maxDistance;
        string title;
        Func<List<OrderOption>> optionsProvider;

        bool isOpen;
        int selected;
        int quantity = 1;
        GUIStyle richStyle;

        Rect WindowRect => new Rect((Screen.width - Width) * 0.5f, 90f, Width, Height);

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
                         Func<List<OrderOption>> optionsProvider)
        {
            this.agent = agent;
            this.counterpart = counterpart;
            this.maxDistance = maxDistance;
            this.title = title;
            this.optionsProvider = optionsProvider;

            selected = 0;
            quantity = 1;
            isOpen = true;
        }

        public void Close()
        {
            isOpen = false;
            agent = null;
            optionsProvider = null;
            PointerOver = false;
        }

        /// <summary>Colored requirement line: green when enough, red when missing.</summary>
        public static string Requirement(string itemName, int have, int need)
        {
            string color = have >= need ? "#88ff88" : "#ff6666";
            return $"  <color={color}>{itemName}: {have}/{need}</color>";
        }

        private void Update()
        {
            PointerOver = false;
            if (!isOpen) return;

            // close when the character walks away or another character is selected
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

        void OnGUI()
        {
            if (!isOpen || optionsProvider == null) return;

            List<OrderOption> options = optionsProvider();
            if (options == null || options.Count == 0) return;

            selected = Mathf.Clamp(selected, 0, options.Count - 1);

            if (richStyle == null)
                richStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

            GUILayout.BeginArea(WindowRect, GUI.skin.box);

            GUILayout.Label($"<b>{title}</b>", richStyle);
            GUILayout.Space(4);

            // option list
            for (int i = 0; i < options.Count; i++)
            {
                bool on = GUILayout.Toggle(selected == i, options[i].label, "Button");
                if (on && selected != i)
                {
                    selected = i;
                    quantity = 1;
                }
            }

            OrderOption option = options[selected];

            GUILayout.Space(6);
            GUILayout.Label(option.details, richStyle);
            GUILayout.FlexibleSpace();

            if (option.maxQuantity <= 0)
            {
                GUILayout.Label("<color=#ff6666>Cannot be ordered now (missing materials or people).</color>", richStyle);
            }
            else
            {
                quantity = Mathf.Clamp(quantity, 1, option.maxQuantity);
                GUILayout.Label($"Quantity: {quantity} / {option.maxQuantity}");

                if (option.maxQuantity > 1)
                    quantity = Mathf.RoundToInt(GUILayout.HorizontalSlider(quantity, 1, option.maxQuantity));

                GUILayout.Label($"Total time: {quantity * option.secondsPerUnit:0.#} s");
            }

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();

            GUI.enabled = option.maxQuantity > 0;
            if (GUILayout.Button("Start"))
            {
                Action<int> start = option.start;
                int chosen = quantity;

                Close();                          // close first: starting the order may change what we show
                start?.Invoke(chosen);
            }
            GUI.enabled = true;

            if (GUILayout.Button("Close")) Close();

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}