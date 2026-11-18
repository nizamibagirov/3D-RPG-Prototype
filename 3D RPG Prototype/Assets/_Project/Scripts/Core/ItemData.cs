using UnityEngine;

namespace _3DRPGPrototype
{
    [CreateAssetMenu(fileName = "Item_", menuName = "Game/Item")]
    public class ItemData : ScriptableObject
    {
        [Tooltip("Written in save. Dont change once you set it(example. wood")]
        public string id;
        public string displayName;
        [Min(1)] public int maxStack = 99;
        public Sprite icon;         // for inventory window

        [Header("In world render")]
        public Color worldColor = Color.white;
        public GameObject worldPrefab;      // sphere if it empty

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(displayName)) displayName = name;
        }
    }
}