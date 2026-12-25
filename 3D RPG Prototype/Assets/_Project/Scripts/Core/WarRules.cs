using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The rules of the war in one place: how the enemy village grows, how big and how strong the raids are,
    /// when the big raid comes and what the village upgrades (weapons, walls) give.
    /// Only math: it reads the config and the state and changes nothing.
    /// </summary>
    public static class WarRules
    {
        // ---------- The enemy village ----------

        /// <summary>The level of the enemy village: 1 on day 1, one more every few days.</summary>
        public static int EnemyLevel(BalanceConfig cfg, GameState state)
        {
            if (cfg.enemyLevelEveryDays <= 0) return 1;
            return 1 + Mathf.Max(0, state.day - 1) / cfg.enemyLevelEveryDays;
        }

        /// <summary>Every level makes the enemy soldiers stronger (1.1 = 10% stronger).</summary>
        public static float EnemyPowerMultiplier(BalanceConfig cfg, GameState state)
        {
            return 1f + cfg.enemyPowerPerLevel * (EnemyLevel(cfg, state) - 1);
        }

        /// <summary>Defenders the enemy village would have today if we had never killed anybody.</summary>
        static float FullDefenders(BalanceConfig cfg, GameState state)
        {
            float days = Mathf.Max(0, state.day - 1);
            return cfg.enemyBaseDefenders + cfg.enemyDefendersPerDay * days + cfg.enemyDefendersGrowth * days * days;
        }

        /// <summary>Defenders of the enemy village now.</summary>
        public static int EnemyDefenders(BalanceConfig cfg, GameState state)
        {
            return Mathf.Max(0, Mathf.RoundToInt(FullDefenders(cfg, state)) - state.enemyVillageLosses);
        }

        /// <summary>Power of one enemy who defends his own village.</summary>
        public static float EnemyVillagePower(BalanceConfig cfg, GameState state)
        {
            return cfg.enemyVillagePower * EnemyPowerMultiplier(cfg, state);
        }

        // ---------- Raids ----------

        /// <summary>Power of one raider at the gates (before the gate defense makes him weaker).</summary>
        public static float RaiderPower(BalanceConfig cfg, GameState state)
        {
            return cfg.enemyPower * EnemyPowerMultiplier(cfg, state);
        }

        public static bool BigRaidTonight(BalanceConfig cfg, GameState state)
        {
            return cfg.bigRaidEveryDays > 0 && state.day % cfg.bigRaidEveryDays == 0;
        }

        /// <summary>Days until the next big raid (0 = tonight, -1 = there are no big raids).</summary>
        public static int DaysToBigRaid(BalanceConfig cfg, GameState state)
        {
            if (cfg.bigRaidEveryDays <= 0) return -1;
            int passed = state.day % cfg.bigRaidEveryDays;
            return passed == 0 ? 0 : cfg.bigRaidEveryDays - passed;
        }

        /// <summary>The enemy rests for a few days after a big raid.</summary>
        static bool CalmDay(BalanceConfig cfg, GameState state)
        {
            if (cfg.bigRaidEveryDays <= 0 || state.day <= cfg.bigRaidEveryDays) return false;
            int passed = state.day % cfg.bigRaidEveryDays;
            return passed > 0 && passed <= cfg.calmDaysAfterBigRaid;
        }

        /// <summary>The raid chance of tonight: it depends on the prosperity and on the rhythm of the big raids.</summary>
        public static float RaidChance(BalanceConfig cfg, GameState state)
        {
            if (state.day < cfg.firstRaidDay) return 0f;
            if (BigRaidTonight(cfg, state)) return 1f;

            float t = Mathf.Clamp01((cfg.prosperityComfort - state.prosperity) / cfg.prosperityComfort);
            float chance = Mathf.Lerp(cfg.baseRaidChance, cfg.maxRaidChance, t);

            return CalmDay(cfg, state) ? chance * cfg.calmRaidChance : chance;
        }

        /// <summary>How many raiders are expected tonight (the real number is a little random).</summary>
        public static float ExpectedRaiders(BalanceConfig cfg, GameState state)
        {
            float days = Mathf.Max(0, state.day - 1);
            float count = cfg.raidBaseEnemies + cfg.raidEnemiesPerDay * days + cfg.raidEnemiesGrowth * days * days;

            if (BigRaidTonight(cfg, state)) count *= cfg.bigRaidMultiplier;

            // a village that lost many people sends smaller raids
            float full = FullDefenders(cfg, state);
            if (full > 0f)
            {
                float alive = Mathf.Clamp01(EnemyDefenders(cfg, state) / full);
                count *= 1f - cfg.weakVillageRaidCut * (1f - alive);
            }

            return Mathf.Max(1f, count);
        }

        // ---------- Our upgrades ----------

        /// <summary>Power of one of our soldiers (the weapon upgrades are included).</summary>
        public static float SoldierPower(BalanceConfig cfg, GameState state)
        {
            return cfg.soldierPower * (1f + cfg.weaponPowerPerLevel * state.weaponLevel);
        }

        /// <summary>Defense points that the walls give to every gate. They never wear out.</summary>
        public static float WallPoints(BalanceConfig cfg, GameState state)
        {
            return cfg.wallPointsPerLevel * state.wallLevel;
        }

        /// <summary>The price of the next level: the base price times the number of the level.</summary>
        public static List<ItemAmount> UpgradeCost(ItemAmount[] baseCost, int currentLevel)
        {
            var result = new List<ItemAmount>();
            if (baseCost == null) return result;

            foreach (ItemAmount entry in baseCost)
                if (entry.item != null) result.Add(new ItemAmount { item = entry.item, amount = entry.amount * (currentLevel + 1) });

            return result;
        }

        public static bool CanPay(GameState state, List<ItemAmount> cost)
        {
            foreach (ItemAmount entry in cost)
                if (state.storage.CountOf(entry.item.id) < entry.amount) return false;
            return true;
        }

        /// <summary>Takes the whole price from the storage. All or nothing.</summary>
        public static bool TryPay(GameState state, List<ItemAmount> cost)
        {
            if (!CanPay(state, cost)) return false;
            foreach (ItemAmount entry in cost) state.storage.Remove(entry.item.id, entry.amount);
            return true;
        }

        /// <summary>"Gold 80/160, Iron 30/30": green when there is enough in the storage, red when there is not.</summary>
        public static string CostText(GameState state, List<ItemAmount> cost)
        {
            var parts = new List<string>();
            foreach (ItemAmount entry in cost)
            {
                int have = state.storage.CountOf(entry.item.id);
                string color = have >= entry.amount ? "#88ff88" : "#ff6666";
                parts.Add($"<color={color}>{entry.item.displayName} {have}/{entry.amount}</color>");
            }
            return string.Join(", ", parts);
        }
    }
}
