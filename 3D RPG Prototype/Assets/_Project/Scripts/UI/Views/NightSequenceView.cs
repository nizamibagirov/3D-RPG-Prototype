using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    public class NightSequenceView : MonoBehaviour
    {
        public TextMeshProUGUI hourLabel;
        public Button skipButton;

        public GameObject reportPanel;
        public TextMeshProUGUI reportSummary;
        public TextMeshProUGUI reportResult;
        public TextMeshProUGUI reportLines;
        public ScrollRect reportScroll;
        public Button continueButton;
    }
}