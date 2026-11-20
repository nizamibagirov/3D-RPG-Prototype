using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>Bottom-right character buttons (temporary code-built UI, like the inventory window).</summary>
    public class CharacterSelectBar : MonoBehaviour
    {
        [SerializeField] CharacterRoster roster;

        static readonly Color NormalColor = new Color(0.15f, 0.16f, 0.2f, 0.9f);
        static readonly Color SelectedColor = new Color(0.9f, 0.72f, 0.2f, 0.95f);

        readonly List<Image> buttonImages = new List<Image>();

        private void Start()
        {
            if (roster == null) roster = CharacterRoster.Instance;

            UIFactory.EnsureEventSystem();
            Build();

            roster.SelectionChanged += OnSelectionChanged;
            OnSelectionChanged(roster.Selected);        // sync with the current selection
        }

        private void OnDestroy()
        {
            if (roster != null) roster.SelectionChanged -= OnSelectionChanged;
        }

        void Build()
        {
            var canvasGO = new GameObject("SelectBarCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);

            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;                       // below the inventory window (10)

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            int count = roster.Agents.Count;
            for (int i = 0; i < count; i++)
            {
                int index = i;                             // copy for the lambda
                CharacterAgent agent = roster.Agents[i];

                Image image = UIFactory.NewImage("Select_" + (i + 1), canvasGO.transform, NormalColor);
                RectTransform rt = image.rectTransform;
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.sizeDelta = new Vector2(200f, 52f);
                // first character on top, last one at the bottom
                rt.anchoredPosition = new Vector2(-20f, 20f + (count - 1 - i) * 60f);

                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() => roster.SelectByIndex(index));

                Text label = UIFactory.NewText("Label", rt, $"{i + 1}   {agent.DisplayName}", 20,
                                               TextAnchor.MiddleCenter, Color.white);
                UIFactory.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);

                buttonImages.Add(image);
            }
        }

        void OnSelectionChanged(CharacterAgent selected)
        {
            for (int i = 0; i < buttonImages.Count; i++)
                buttonImages[i].color = roster.Agents[i] == selected ? SelectedColor : NormalColor;
        }
    }
}
