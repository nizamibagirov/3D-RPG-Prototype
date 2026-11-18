using UnityEngine;

namespace _3DRPGPrototype
{
    [System.Serializable]
    public struct ItemAmount
    {
        public ItemData item;
        public int amount;
    }

    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "Game/BalanceConfig")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("Time (second)")]
        public float dayDuration = 3600f;
        public float nightDuration = 1800f;

        [Header("Start Settings")]
        public int startCivilians = 250;
        public int startSoldiers = 50;

        [Header("Inventory")]
        public int characterInventorySlots = 12;
        public int storageSlots = 120;
        public ItemAmount[] startingStorage;

        [Header("Raid")]
        [Range(0f, 1f)] public float baseRaidChance = 0.2f;
    }
}
