using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>One task in the task panel.</summary>
    public class HudTaskRow : MonoBehaviour
    {
        public GameObject check;
        public TextMeshProUGUI title;
        public GameObject details;          // hidden when the task is completed
        public TextMeshProUGUI hint;
        public TextMeshProUGUI count;
        public RectTransform fill;
    }
}
