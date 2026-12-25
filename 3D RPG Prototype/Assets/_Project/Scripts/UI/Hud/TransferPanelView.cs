using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>The elements of the TransferPanel prefab.</summary>
    public class TransferPanelView : MonoBehaviour
    {
        public TextMeshProUGUI title;
        public GameObject leftColumn;
        public TextMeshProUGUI leftTitle;
        public TextMeshProUGUI rightTitle;
        public InventoryPanel left;
        public InventoryPanel right;
        public TextMeshProUGUI hint;
        public Button closeButton;

        // the picture that follows the mouse while an item is dragged
        public Image ghost;
        public TextMeshProUGUI ghostCount;
    }
}
