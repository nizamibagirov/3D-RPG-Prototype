using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>One item type (wood, iron, sword...). Created as an asset.</summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "Game/Item")]
    public class ItemData : ScriptableObject
    {
        [Tooltip("Written in save. Dont change once you set it(example. wood")]
        public string id;
        public string displayName;
        [Min(1)] public int maxStack = 99;
        public Sprite icon;         // for inventory window

        [Header("World look")]
        public Color worldColor = Color.white;
        public GameObject worldPrefab;      // sphere if it empty

        [Header("Economy")]
        [Tooltip("How much the village wants to keep in stock. Used to find the scarcest resource")]
        [Min(1)] public int desiredStock = 100;
        [Tooltip("When true, a shortage of this item lowers the village prosperity")]
        public bool countsForProsperity = true;

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(displayName)) displayName = name;
        }
    }
}