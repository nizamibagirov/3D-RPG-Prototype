using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    [System.Serializable]
    public struct ItemAmount
    {
        public ItemData item;
        [Min(1)] public int amount;
    }

    /// <summary>What civilians produce: items per civilian per day (before the prosperity multiplier).</summary>
    [System.Serializable]
    public class ProductionRule
    {
        public ItemData item;
        [Min(0f)] public float perCivilianPerDay = 0.1f;
    }

    /// <summary>One row of the specialty table: how a specialty changes one kind of job.</summary>
    [System.Serializable]
    public class SpecialtyBonus
    {
        public Specialty specialty;
        public JobKind kind;

        [Tooltip("Job speed multiplier (1.5 = 50% faster")]
        [Min(0.1f)] public float speedMultiplier = 1f;

        [Tooltip("Material cost multiplier (0.8 = 20% cheaper). Used by repair and crafting later")]
        [Min(0.1f)] public float costMultiplier = 1f;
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

        [Header("Buildings")]
        [Range(0f, 1f)] public float dailyWearChance = 0.1f;    // chance that one intact building breaks at the start of a day

        [Header("Economy:")]
        [Tooltip("The item the whole population eats every day")]
        public ItemData foodItem;
        [Min(0f)] public float foodPerPersonPerDay = 1f;        // civilians + conscripts + soldiers all eat
        public ProductionRule[] production;

        [Header("Prosperity penalties")]
        public float maxStarvationPenalty = 15f;        // when the food is completely missing
        public float maxHomelessPenalty = 6f;           // when everybody is homeless

        [Header("Specialties")]
        public List<SpecialtyBonus> specialtyBonuses = new List<SpecialtyBonus>
        {
            new SpecialtyBonus { specialty = Specialty.Worker,   kind = JobKind.Gather, speedMultiplier = 1.5f },
            new SpecialtyBonus { specialty = Specialty.Worker,   kind = JobKind.Carry,  speedMultiplier = 1.25f },
            new SpecialtyBonus { specialty = Specialty.Engineer, kind = JobKind.Repair, speedMultiplier = 1.5f, costMultiplier = 0.8f },
            new SpecialtyBonus { specialty = Specialty.Engineer, kind = JobKind.Craft,  speedMultiplier = 1.25f },
            new SpecialtyBonus { specialty = Specialty.Diplomat, kind = JobKind.Talk,   speedMultiplier = 1.5f },
        };

        /// <summary>Speed multiplier for a specialty doing a kind of job (1 when no row matches)</summary>
        public float SpeedMultiplier(Specialty specialty, JobKind kind)
        {
            SpecialtyBonus row = FindBonus(specialty, kind);
            return row != null ? row.speedMultiplier : 1f;
        }

        /// <summary>Material cost multiplier for a specialty doing a kind of job (1 when no row matches).</summary>
        public float CostMultiplier(Specialty specialty, JobKind kind)
        {
            SpecialtyBonus row = FindBonus(specialty, kind);
            return row != null ? row.costMultiplier : 1f;
        }

        SpecialtyBonus FindBonus(Specialty specialty, JobKind kind)
        {
            if (specialtyBonuses == null) return null;
            
            foreach (SpecialtyBonus row in specialtyBonuses)
            {
                if (row.specialty == specialty && row.kind == kind) return row;
            }
            return null;
        }
    }
}
