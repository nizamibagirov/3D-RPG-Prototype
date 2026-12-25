using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>The elements of the OrderPanel prefab.</summary>
    public class OrderPanelView : MonoBehaviour
    {
        public TextMeshProUGUI title;
        public RectTransform optionsContainer;
        public OrderOptionView optionTemplate;

        [Header("The chosen option")]
        public TextMeshProUGUI optionTitle;
        public TextMeshProUGUI timeEach;
        public TextMeshProUGUI needsTitle;
        public RectTransform needsContainer;
        public OrderNeedView needTemplate;
        public TextMeshProUGUI details;
        public TextMeshProUGUI cannotOrder;
        public GameObject quantityGroup;
        public TextMeshProUGUI quantityLabel;
        public Slider quantitySlider;
        public TextMeshProUGUI timeLabel;

        [Header("Buttons")]
        public Button startButton;
        public Button closeButton;
        public Button crossButton;
    }
}
