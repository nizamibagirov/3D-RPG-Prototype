using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>The card of a character (bottom right). A click selects the character.</summary>
    public class HudPortrait : MonoBehaviour
    {
        public Button button;
        public Image frame;
        public Image background;
        public Image picture;
        public TextMeshProUGUI initial;     // shown when the character has no picture
        public TextMeshProUGUI number;
        public TextMeshProUGUI title;
        public TextMeshProUGUI status;
        public GameObject jobBar;
        public RectTransform jobFill;
        public RectTransform staminaFill;
        public RectTransform foodFill;
    }
}
