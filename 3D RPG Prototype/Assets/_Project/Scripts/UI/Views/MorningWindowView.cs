using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    public class MorningWindowView : MonoBehaviour
    {
        public GameObject modal;                // the dim background with the panel
        public TextMeshProUGUI title;
        public TextMeshProUGUI body;
        public Button startButton;
        public Button planButton;
        public Button reopenButton;             // the small button on the top while the morning waits
    }
}