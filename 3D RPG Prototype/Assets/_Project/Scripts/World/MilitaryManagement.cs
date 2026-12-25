using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The army headquarters: discharge soldiers back into the village (costs several days of wages).</summary>
    public class MilitaryManagement : CrisisStation
    {
        [SerializeField, Min(1f)] float dischargeSeconds = 5f;
        [SerializeField, Min(1f)] float upgradeSeconds = 12f;

        MilitaryManager military;

        MilitaryManager Military
        {
            get
            {
                if (military == null) military = GameManager.Instance.GetComponent<MilitaryManager>();
                return military;
            }
        }

        void Reset()
        {
            displayName = "Military management";
            interactDistance = 3.5f;
        }

        protected override string UnavailableReason()
        {
            return Military == null ? "MilitaryManager is missing on the Game object" : null;
        }

        protected override string WindowHeader()
        {
            string power = $"\nWeapons level <b>{State.weaponLevel}</b> of {Cfg.maxUpgradeLevel}    " +
                           $"Soldiers' power <b>x{WarRules.SoldierPower(Cfg, State):0.00}</b>";

            int days = Military.DailyWage > 0 ? Military.Gold / Military.DailyWage : 0;

            return $"Soldiers <b>{State.population.soldiers}</b>    Wages <b>{Military.DailyWage}</b> gold/day    " +
                   $"Gold in storage <b>{Military.Gold}</b> ({days} day(s) of wages){power}";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Discharge soldiers",
                intro = $"Discharged soldiers return to the villagers and help the production. " +
                        $"Each one is paid {Cfg.dischargeWageDays} days of wages ({Military.DischargeCostEach} gold).",
                kind = JobKind.None,
                seconds = dischargeSeconds
            };

            tab.sliders.Add(new CrisisSlider
            {
                label = "Soldiers to discharge",
                max = () => State.FreeSoldiers
            });

            tab.preview = values =>
            {
                int count = values[0];
                int cost = count * Military.DischargeCostEach;
                int gold = Military.Gold;
                int wageSaved = count * Cfg.soldierWagePerDay;

                string goldColor = cost <= gold ? "#ffffff" : "#ff6666";

                return $"Cost: <color={goldColor}><b>{cost}</b> gold</color>   (storage: {gold} -> {gold - cost})\n" +
                       $"Daily wages: {Military.DailyWage} -> <b>{Military.DailyWage - wageSaved}</b> gold\n" +
                       $"Villagers: {State.population.civilians} -> <b>{State.population.civilians + count}</b>\n" +
                       $"Equipment back to the storage: <b>{Military.EquipmentReturned(count)}</b> sets";
            };

            tab.blockedReason = values =>
            {
                if (values[0] <= 0) return "Choose how many soldiers to discharge.";

                int cost = values[0] * Military.DischargeCostEach;
                return cost > Military.Gold
                    ? $"Not enough gold in the storage: need {cost}, have {Military.Gold}."
                    : null;
            };

            tab.execute = (a, values) => Military.TryDischarge(values[0]);

            return new List<CrisisTab> { tab, BuildWeaponsTab() };
        }

        CrisisTab BuildWeaponsTab()
        {
            return new CrisisTab
            {
                title = "Upgrade weapons",
                intro = $"Better weapons for the whole army: +{Cfg.weaponPowerPerLevel:P0} power per level, at the gates and in the final " +
                        "assault. The enemy village gets stronger too. The materials come from the storage.",
                kind = JobKind.Craft,
                seconds = upgradeSeconds,

                preview = values =>
                {
                    if (Military.WeaponsMaxed) return "The weapons are at the highest level.";
                    return $"Level {State.weaponLevel} -> <b>{State.weaponLevel + 1}</b>\n" +
                           $"Cost: {WarRules.CostText(State, Military.WeaponCost)}";
                },

                blockedReason = values =>
                {
                    if (Military.WeaponsMaxed) return "The weapons are at the highest level.";
                    if (Military.WeaponCost.Count == 0) return "Weapon Upgrade Cost is not set in the config.";
                    return WarRules.CanPay(State, Military.WeaponCost) ? null : "Not enough materials in the storage.";
                },

                execute = (a, values) => Military.UpgradeWeapons()
            };
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nSoldiers: {State.population.soldiers}\n" +
                   $"Wages: {Military.DailyWage} gold/day\nRight-click to manage the army";
        }
    }
}
