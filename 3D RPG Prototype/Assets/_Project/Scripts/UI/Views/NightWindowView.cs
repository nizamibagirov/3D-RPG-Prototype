using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    public class NightWindowView : MonoBehaviour
    {
        public TextMeshProUGUI intro;
        public TextMeshProUGUI status;
        public RectTransform commandersContainer;
        public Button commanderButtonPrefab;    // the UIButton prefab
        public TextMeshProUGUI summary;
        public Button confirmButton;
        public Button noCommanderButton;
    }
}