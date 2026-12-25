using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>A picture with a number (an item in the storage, the expected production).</summary>
    public class HudChip : MonoBehaviour
    {
        public Image icon;
        public TextMeshProUGUI label;

        public void SetItem(ItemData item)
        {
            icon.sprite = item.icon;
            icon.enabled = item.icon != null;
        }
    }
}
