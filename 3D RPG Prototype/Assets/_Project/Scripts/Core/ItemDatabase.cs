using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Game/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField] ItemData[] items;

        Dictionary<string, ItemData> map;

        public IReadOnlyList<ItemData> All => items;

        public ItemData Get(string id)
        {
            if (string.IsNullOrEmpty(id) || items == null) return null;

            if(map == null)
            {
                map = new Dictionary<string, ItemData>();
                foreach (var item in items)
                    if (item != null) map[item.id] = item;
            }

            return map.TryGetValue(id, out ItemData found) ? found : null;
        }

        private void OnEnable() { map = null; }
        void OnValidate() { map = null; }
    }
}