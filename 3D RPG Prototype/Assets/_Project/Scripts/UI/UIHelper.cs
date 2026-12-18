using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>Small helpers shared by the windows.</summary>
    public static class UIHelper
    {
        /// <summary>Sets the text only when it changed (a rebuilt text redoes the layout).</summary>
        public static void SetText(TMP_Text label, string text)
        {
            if (label != null && label.text != text) label.text = text;
        }

        /// <summary>An empty text is hidden, so it takes no place in the layout.</summary>
        public static void SetOptional(TMP_Text label, string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            SetActive(label.gameObject, show);
            if (show) SetText(label, text);
        }

        public static void SetActive(GameObject go, bool active)
        {
            if (go.activeSelf != active) go.SetActive(active);
        }

        /// <summary>Changes the normal color of a button (the selected color too: a clicked button shows that one).</summary>
        public static void SetNormalColor(Button button, Color color)
        {
            ColorBlock colors = button.colors;
            if (colors.normalColor == color) return;

            colors.normalColor = color;
            colors.selectedColor = color;
            button.colors = colors;
        }

        public static TMP_Text LabelOf(Button button)
        {
            return button.GetComponentInChildren<TMP_Text>(true);
        }

        /// <summary>Removes all the children at once (the inactive ones leave the layout in the same frame).</summary>
        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
        }
    }
}
