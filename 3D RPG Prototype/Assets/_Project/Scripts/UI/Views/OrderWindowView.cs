using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>The elements of the order window prefab.</summary>
    public class OrderWindowView : MonoBehaviour
    {
        public TextMeshProUGUI title;
        public RectTransform optionsContainer;
        public TextMeshProUGUI details;
        public TextMeshProUGUI cannotOrder;
        public GameObject quantityGroup;
        public TextMeshProUGUI quantityLabel;
        public Slider quantitySlider;
        public TextMeshProUGUI timeLabel;
        public Button startButton;
        public Button closeButton;

        // the prefab of one option button (the UIButton prefab)
        public Button optionButtonPrefab;
    }
}
