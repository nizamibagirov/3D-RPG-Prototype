using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>The elements of the crisis window prefab.</summary>
    public class CrisisWindowView : MonoBehaviour
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI header;
        public RectTransform tabsContainer;
        public TextMeshProUGUI intro;
        public RectTransform slidersContainer;
        public TextMeshProUGUI preview;
        public TextMeshProUGUI timeLabel;
        public TextMeshProUGUI blocked;
        public Button startButton;
        public Button closeButton;

        // the prefab of one tab button (the UIButton prefab)
        public Button tabButtonPrefab;

        // the prefab of one slider row
        public CrisisSliderRowView sliderRowPrefab;
    }
}