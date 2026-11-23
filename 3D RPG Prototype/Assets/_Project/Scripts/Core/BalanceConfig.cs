using UnityEngine;

namespace _3DRPGPrototype
{
    [System.Serializable]
    public struct ItemAmount
    {
        public ItemData item;
        [Min(1)]public int amount;
    }

    /// <summary>All balance numbers in one asset, so tuning never needs code changes.</summary>
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "Game/BalanceConfig")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("Day cycle (seconds)")]
        public float dayDuration = 3600f;
        public float nightDuration = 1800f;

        [Header("Start population")]
        public int startCivilians = 250;
        public int startSoldiers = 50;

        [Header("Raids")]
        [Range(0f, 1f)] public float baseRaidChance = 0.2f;      // chance when the village is comfortable
        [Range(0f, 1f)] public float maxRaidChance = 0.8f;       // chance when prosperity is 0

        [Header("Prosperity")]
        [Range(0f, 100f)] public float startProsperity = 80f;
        [Tooltip("At or above this value the raid chance stays at its base value")]
        [Range(1f, 100f)] public float prosperityComfort = 80f;
        public float maxShortagePenalty = 8f;     // when every tracked item is completely out of stock
        public float taskDoneBonus = 2f;          // all daily tasks completed
        public float taskFailPenalty = 5f;        // at least one daily task failed
        public float raidLossPenalty = 10f;       // enemy raid succeeded (night system, later)
        public float raidHeldBonus = 3f;          // raid repelled (night system, later)
        [Range(0.1f, 1f)] public float minProductionMultiplier = 0.5f;   // production at prosperity 0

        [Header("Inventory")]
        public int characterInventorySlots = 12;
        public int storageSlots = 120;
        public ItemAmount[] startingStorage;

        [Header("Daily tasks")]
        [Range(0.1f, 1f)] public float dailyWorkloadFraction = 0.65f;
        [Min(1)] public float workPointsPerCharacter = 10f;
    }
}
