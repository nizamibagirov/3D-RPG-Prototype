using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The army headquarters: discharge soldiers back into the village (costs several days of wages).</summary>
    public class MilitaryManagement : CrisisStation
    {
        [SerializeField, Min(1f)] float dischargeSeconds = 5f;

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
            int days = Military.DailyWage > 0 ? Military.Gold / Military.DailyWage : 0;

            return $"Soldiers <b>{State.population.soldiers}</b>    Wages <b>{Military.DailyWage}</b> gold/day    " +
                   $"Gold in storage <b>{Military.Gold}</b> ({days} day(s) of wages)";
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
                max = () => State.population.soldiers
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
                       $"Villagers: {State.population.civilians} -> <b>{State.population.civilians + count}</b>";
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

            return new List<CrisisTab> { tab };
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nSoldiers: {State.population.soldiers}\n" +
                   $"Wages: {Military.DailyWage} gold/day\nRight-click to manage the army";
        }
    }
}
