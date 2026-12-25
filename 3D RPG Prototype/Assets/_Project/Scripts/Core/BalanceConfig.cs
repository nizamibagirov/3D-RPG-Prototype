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

        [Tooltip("Added to the success chance of this kind of job (0.3 = +30 percentage points). Used by talks")]
        [Range(0f, 1f)] public float chanceBonus = 0f;

        [Tooltip("Better trade prices (0.15 = +15% when selling, -15% when buying). Used by the trade windows")]
        [Range(0f, 0.5f)] public float tradePriceBonus = 0f;

        [Tooltip("Bigger daily trade limits (0.5 = +50%). Used by the trade windows")]
        [Range(0f, 2f)] public float tradeLimitBonus = 0f;
    }

    /// <summary>All balance numbers in one asset, so tuning never needs code changes.</summary>
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "Game/BalanceConfig")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("Day cycle (seconds)")]
        public float dayDuration = 3600f;

        [Header("Start population")]
        public int startCivilians = 250;
        public int startSoldiers = 50;

        [Header("Raids")]
        [Range(0f, 1f)] public float baseRaidChance = 0.2f;      // chance when the village is comfortable
        [Range(0f, 1f)] public float maxRaidChance = 0.8f;       // chance when prosperity is 0
        [Min(1)] public int raidBaseEnemies = 15;                // enemies on day 1
        [Min(0f)] public float raidEnemiesPerDay = 2f;           // growth per day
        [Range(0f, 0.9f)] public float raidEnemyVariance = 0.25f; // random +- 25% of the enemy count
        [Tooltip("The growth gets faster: this much times (day - 1) squared is added")]
        [Min(0f)] public float raidEnemiesGrowth = 0.05f;

        [Header("Raid rhythm")]
        [Tooltip("No raids before this day")]
        [Min(1)] public int firstRaidDay = 2;
        [Tooltip("Every N-th day a big raid comes for sure (0 = never)")]
        [Min(0)] public int bigRaidEveryDays = 5;
        [Min(1f)] public float bigRaidMultiplier = 1.5f;            // a big raid has this many times more raiders
        [Tooltip("The quiet days after a big raid: the best time to discharge soldiers and to build")]
        [Min(0)] public int calmDaysAfterBigRaid = 2;
        [Range(0f, 1f)] public float calmRaidChance = 0.35f;        // the raid chance is multiplied by this on the quiet days

        [Header("Battle")]
        [Range(0.01f, 0.5f)] public float killRate = 0.12f;      // share of the enemy killed per round (per unit)
        [Min(0.1f)] public float soldierPower = 1f;
        [Min(0.1f)] public float enemyPower = 1f;
        [Range(0f, 0.9f)] public float battleRandomness = 0.3f;  // random +-30% per round
        [Tooltip("Share of the fallen soldiers who are only wounded when their gate held (they come back as conscripts)")]
        [Range(0f, 1f)] public float woundedShare = 0.6f;

        [Header("Lost raid")]
        [Range(0f, 1f)] public float lootFraction = 0.4f;       // share of every stored item (scaled by surviving raiders)
        [Range(0f, 1f)] public float raidCivilianLossFraction = 0.05f;
        [Min(0)] public int maxBuildingsDamaged = 3;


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

        [Header("Unrest")]
        [Range(0f, 100f)] public float startUnrest = 10f;
        [Tooltip("Daily unrest growth when the prosperity is 0 (it is smaller when the prosperity is higher")]
        public float maxDailyUnrestGain = 12f;
        [Tooltip("Daily unrest decrease while the prosperity is at or above the comfort level")]
        public float dailyUnrestDecay = 3f;
        [Tooltip("Daily chance that conscripts desert when the unrest is 100 (scaled by the current unrest")]
        [Range(0f, 1f)] public float maxDesertionChance = 0.5f;
        [Range(0f, 100f)] public float calmTaskThreshold = 40f;     // from this unrest the "calm the people" task can appear
        [Range(0f, 100f)] public float revoltThreshold = 90f;
        [Range(0f, 1f)] public float revoltCivilianLossFraction = 0.05f;
        public float revoltProsperityPenalty = 10f;
        [Range(0f, 100f)] public float unrestAfterRevolt = 50f;

        [Header("Crowd and force")]
        [Tooltip("Share of the civilians who stand in the village center when the unrest is 100")]
        [Range(0f, 1f)] public float crowdShareAtMaxUnrest = 0.5f;
        [Min(0.05f)] public float crowdPower = 0.3f;        // an angry civilian fights worse than a soldier
        [Min(0.05f)] public float deserterPower = 0.6f;
        [Tooltip("If the soldiers are this many times stronger, the other side gives up without a fight")]
        [Min(1f)] public float fearRatio = 3f;
        [Range(0f, 1f)] public float suppressedUnrestKept = 0.4f;   // share of the unrest that remains after a successful suppression
        public float forceHarshness = 5f;                           // any use of force against the people adds this much unrest
        public float forceFailUnrest = 15f;                         // the soldiers lost: the people grow bolder
        [Range(0f, 1f)] public float deserterCaptureShare = 0.5f;   // share of the beaten deserters who are captured (the rest die)

        [Header("Gold and army upkeep")]
        [Tooltip("The village currency: wages are paid with it, the mine produces it")]
        public ItemData goldItem;
        [Min(0)] public int soldierWagePerDay = 1;                  // gold per soldier per day
        [Min(1)] public int dischargeWageDays = 3;                  // discharging a soldier costs this many days of wages
        [Range(0f, 1f)] public float unpaidDesertionShare = 0.5f;   // share of the unpaid soldiers who desert
        [Tooltip("Food per soldier per day (the civilians use Food Per Person Per Day)")]
        [Min(0f)] public float soldierFoodPerDay = 1.25f;
        [Tooltip("What a soldier wears: a part of it returns to the storage when he is discharged")]
        public ItemData[] soldierEquipment;
        [Range(0f, 1f)] public float equipmentReturnShare = 0.8f;

        [Header("Defense")]
        [Tooltip("Items that can be deployed at a gate")]
        public List<DefenseItem> defenseItems = new List<DefenseItem>();
        [Tooltip("Defense points at which the enemy power reduction reaches half of its maximum")]
        [Min(1f)] public float defenseHalfPoints = 60f;
        [Range(0f, 0.95f)] public float maxEnemyPowerReduction = 0.6f;
        [Tooltip("How unevenly the raiders split between the gates (0 = always half and half)")]
        [Range(0f, 0.9f)] public float raidGateSplitSpread = 0.25f;
        [Tooltip("Share of the deployed items that is lost every day, even without a raid")]
        [Range(0f, 1f)] public float dailyDefenseWear = 0.15f;

        [Header("Upgrades (the price is multiplied by the number of the level)")]
        [Min(0)] public int maxUpgradeLevel = 5;
        [Range(0f, 1f)] public float weaponPowerPerLevel = 0.2f;    // +20% soldiers' power per level
        public ItemAmount[] weaponUpgradeCost;
        [Min(0f)] public float wallPointsPerLevel = 20f;            // defense points for every gate, they never wear out
        public ItemAmount[] wallUpgradeCost;

        [Header("Final assault")]
        [Tooltip("Supplies the army takes from the storage (cannons, iron, food...")]
        public List<AssaultItem> assaultItems = new List<AssaultItem>();
        [Tooltip("Supply points at which the army's power bonus reaches half of its maximum")]
        [Min(1f)] public float assaultHalfPoints = 80f;
        [Range(0f, 2f)] public float maxAssaultPowerBonus = 0.6f;           // +60% power at most from supplies
        [Range(0f, 1f)] public float assaultCommanderBonus = 0.2f;           // a fit commander leads the army: +20% power
        [Min(1)] public int enemyBaseDefenders = 150;                   // defenders of the enemy village on day 1
        [Min(0f)] public float enemyDefendersPerDay = 2f;               // growth per day
        [Min(0.1f)] public float enemyVillagePower = 1.2f;              // the enemy fights from behind walls

        [Header("The enemy village grows")]
        [Tooltip("The growth gets faster: this much times (day - 1) squared is added to the defenders")]
        [Min(0f)] public float enemyDefendersGrowth = 0.03f;
        [Tooltip("The enemy village gets a new level every N days (0 = never)")]
        [Min(0)] public int enemyLevelEveryDays = 5;
        [Range(0f, 1f)] public float enemyPowerPerLevel = 0.12f;            // +12% power of every enemy per level
        [Tooltip("Share of the raiders killed at our gates that the enemy village can not replace")]
        [Range(0f, 1f)] public float raidKillsWeakenVillage = 0.3f;
        [Tooltip("How much smaller the raids get when the enemy village is almost empty")]
        [Range(0f, 1f)] public float weakVillageRaidCut = 0.4f;

        [Header("Game end")]
        [Tooltip("The village falls when the people are fewer than this")]
        [Min(0)] public int defeatPopulation = 40;
        [Tooltip("The village falls after this many lost raids (0 = never)")]
        [Min(0)] public int defeatRaidsLost = 5;

        [Header("Night and vitals")]
        [Range(0f, 100f)] public float hungerPerDay = 20f;        // every character gets this much hungrier each day
        [Range(0f, 100f)] public float staminaLossPerDay = 10f;     // and this much more tired
        [Range(0f, 100f)] public float commanderMinStamina = 40f;   // needed to command the night
        [Range(0f, 100f)] public float commanderMaxHunger = 70f;
        [Range(0f, 100f)] public float commanderStaminaCost = 35f;
        [Range(0f, 100f)] public float commanderHungerGain = 25f;
        [Min(1f)] public float hungerPerPortion = 20f;              // one unit of storage food removes this much hunger
        [Range(0.1f, 1f)] public float noCommanderPowerMultiplier = 0.5f;   // soldiers' power when the night has no commander
        [Min(2f)] public float nightSequenceSeconds = 14f;          // how long the night animation lasts (real seconds)
        [Range(0.1f, 0.9f)] public float raidMomentInNight = 0.45f;   // when the battle report appears during the night animation

        [Header("Specialties")]
        public List<SpecialtyBonus> specialtyBonuses = new List<SpecialtyBonus>
        {
            new SpecialtyBonus { specialty = Specialty.Worker,   kind = JobKind.Gather, speedMultiplier = 1.5f },
            new SpecialtyBonus { specialty = Specialty.Worker,   kind = JobKind.Carry,  speedMultiplier = 1.25f },
            new SpecialtyBonus { specialty = Specialty.Engineer, kind = JobKind.Repair, speedMultiplier = 1.5f, costMultiplier = 0.8f },
            new SpecialtyBonus { specialty = Specialty.Engineer, kind = JobKind.Craft,  speedMultiplier = 1.25f },
            new SpecialtyBonus { specialty = Specialty.Diplomat, kind = JobKind.Talk,   speedMultiplier = 1.5f, chanceBonus = 0.3f, tradePriceBonus = 0.15f, tradeLimitBonus = 0.5f },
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

        /// <summary>Success chance bonus for a specialty doing a kind of job (0 when no row matches).</summary>
        public float ChanceBonus(Specialty specialty, JobKind kind)
        {
            SpecialtyBonus row = FindBonus(specialty, kind);
            return row != null ? row.chanceBonus : 0f;
        }

        /// <summary>Trade price bonus for a specialty doing a kind of job (0 when no row matches).</summary>
        public float TradePriceBonus(Specialty specialty, JobKind kind)
        {
            SpecialtyBonus row = FindBonus(specialty, kind);
            return row != null ? row.tradePriceBonus : 0f;
        }

        /// <summary>Daily trade limit bonus for a specialty doing a kind of job (0 when no row matches).</summary>
        public float TradeLimitBonus(Specialty specialty, JobKind kind)
        {
            SpecialtyBonus row = FindBonus(specialty, kind);
            return row != null ? row.tradeLimitBonus : 0f;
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
