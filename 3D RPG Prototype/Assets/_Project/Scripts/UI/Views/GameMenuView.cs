using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    public class GameMenuView : MonoBehaviour
    {
        public TextMeshProUGUI reason;
        public RectTransform slotsContainer;
        public SaveSlotRowView slotRowPrefab;
        public GameObject confirmGroup;
        public Button yesButton;
        public Button noButton;
        public TextMeshProUGUI folderLabel;
        public Button resumeButton;
        public Button quitButton;
    }
}