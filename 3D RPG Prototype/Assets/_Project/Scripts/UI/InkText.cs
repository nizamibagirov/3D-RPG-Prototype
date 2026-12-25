using TMPro;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The game writes some words in light colors (made for a dark window). On a parchment window they would be
    /// hard to read, so this component shows them in dark ink colors. The text of the game is not changed.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public class InkText : MonoBehaviour, ITextPreprocessor
    {
        // light color in the game texts, ink color on the parchment
        static readonly string[,] Inks =
        {
            { "#99ff99", "#3F7327" }, { "#88ff88", "#3F7327" }, { "#7cfc7c", "#3F7327" },
            { "#ff6666", "#AB2F24" }, { "#ff8866", "#AB2F24" },
            { "#ffaa55", "#95520F" }, { "#ffcc55", "#95520F" }, { "#ffcc66", "#95520F" },
            { "#9a9eaa", "#7D6446" }, { "#aaaaaa", "#7D6446" }, { "#888888", "#7D6446" },
            { "#ffffff", "#3A2614" }
        };

        private void Awake()
        {
            GetComponent<TMP_Text>().textPreprocessor = this;
        }

        public string PreprocessText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('#') < 0) return text;

            for (int i = 0; i < Inks.GetLength(0); i++)
            {
                int at;
                while ((at = text.IndexOf(Inks[i, 0], System.StringComparison.OrdinalIgnoreCase)) >= 0)
                    text = text.Substring(0, at) + Inks[i, 1] + text.Substring(at + 7);
            }

            return text;
        }
    }
}
