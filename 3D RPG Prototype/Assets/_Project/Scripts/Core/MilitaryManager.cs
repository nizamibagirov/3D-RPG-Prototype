using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The army upkeep: pays the soldiers every day and handles discharging.</summary>
    [RequireComponent(typeof(GameManager))]
    public class MilitaryManager : MonoBehaviour
    {
        GameManager game;
        bool goldWarned;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        bool Ready => game != null && game.State != null && game.Config != null;

        /// <summary>Gold in the village storage.</summary>
        public int Gold => Ready && Cfg.goldItem != null ? State.storage.CountOf(Cfg.goldItem.id) : 0;

        /// <summary>What the army costs per day.</summary>
        public int DailyWage => Ready ? State.population.soldiers * Cfg.soldierWagePerDay : 0;

        /// <summary>The price of discharging one soldier.</summary>
        public int DischargeCostEach => Ready ? Cfg.dischargeWageDays * Cfg.soldierWagePerDay : 0;

        void Start()
        {
            game = GetComponent<GameManager>();

            if (game.State == null)
            {
                Debug.LogError("MilitaryManager: GameState is missing.");
                enabled = false;
                return;
            }

            GameEvents.OnDayChanged += OnDayChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnDayChanged -= OnDayChanged;
        }

        /// <summary>The end of the day that just finished: the soldiers get their wages.</summary>
        void OnDayChanged(int day)
        {
            PayWages();
        }

        void PayWages()
        {
            int soldiers = State.population.soldiers;
            int wage = Cfg.soldierWagePerDay;
            if (soldiers <= 0 || wage <= 0) return;

            if (Cfg.goldItem == null)
            {
                if (!goldWarned)
                {
                    Debug.LogWarning("MilitaryManager: Gold Item is not set in the config, nobody is paid.");
                    goldWarned = true;
                }
                return;
            }

            int gold = State.storage.CountOf(Cfg.goldItem.id);
            int payable = Mathf.Min(soldiers, gold / wage);          // soldiers whose wage we can pay in full
            int unpaid = soldiers - payable;

            if (payable > 0) State.storage.Remove(Cfg.goldItem.id, payable * wage);

            if (unpaid <= 0)
            {
                Debug.Log($"[Military] Paid {payable * wage} gold in wages");
                GameMessages.Show($"Soldiers' wages paid: {payable * wage} gold");
                return;
            }

            // unpaid soldiers desert (Ceil: even one unpaid soldier may leave)
            int deserting = Mathf.Min(unpaid, Mathf.CeilToInt(unpaid * Cfg.unpaidDesertionShare));
            State.population.soldiers -= deserting;
            State.deserters += deserting;

            Debug.Log($"[Military] Wages: paid {payable}, unpaid {unpaid}, deserted {deserting}");
            GameMessages.Show($"Not enough gold for wages! {unpaid} soldiers unpaid, {deserting} deserted", MessageKind.Warning);
        }

        /// <summary>How many sets of equipment return to the storage when this many soldiers are discharged.</summary>
        public int EquipmentReturned(int count)
        {
            if (!Ready || Cfg.soldierEquipment == null || Cfg.soldierEquipment.Length == 0) return 0;
            return Mathf.FloorToInt(count * Cfg.equipmentReturnShare);
        }

        // ---------- Weapon upgrades ----------

        public bool WeaponsMaxed => State.weaponLevel >= Cfg.maxUpgradeLevel;

        public System.Collections.Generic.List<ItemAmount> WeaponCost =>
            WarRules.UpgradeCost(Cfg.weaponUpgradeCost, State.weaponLevel);

        public void UpgradeWeapons()
        {
            var cost = WeaponCost;
            if (WeaponsMaxed || cost.Count == 0) return;

            if (!WarRules.TryPay(State, cost))
            {
                GameMessages.Show("The storage does not have the materials for the weapons.", MessageKind.Warning);
                return;
            }

            State.weaponLevel++;
            GameMessages.Show($"Weapons level {State.weaponLevel}: the soldiers' power is now " +
                              $"x{WarRules.SoldierPower(Cfg, State):0.00}", MessageKind.Success);
        }

        /// <summary>Discharges soldiers into the villagers. Costs gold. Returns false when it was not possible.</summary>
        public bool TryDischarge(int count)
        {
            count = Mathf.Min(count, State.FreeSoldiers);
            if (count <= 0) return false;

            int cost = count * DischargeCostEach;

            if (cost > 0 && (Cfg.goldItem == null || !State.storage.Remove(Cfg.goldItem.id, cost)))
            {
                GameMessages.Show($"Not enough gold to discharge {count} soldiers (need {cost})", MessageKind.Warning);
                return false;
            }

            State.population.soldiers -= count;
            State.population.civilians += count;

            // a part of the swords and armors comes back
            int returned = EquipmentReturned(count);
            if (returned > 0)
            {
                foreach (ItemData item in Cfg.soldierEquipment)
                    if (item != null) State.storage.Add(item, returned);
            }

            Debug.Log($"[Military] Discharged {count} soldiers for {cost} gold, {returned} sets of equipment returned");
            GameMessages.Show($"{count} soldiers were discharged and joined the villagers (paid {cost} gold)", MessageKind.Success);
            return true;
        }
    }
}