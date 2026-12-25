using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The defense headquarters: assigns the soldiers to the two gates.</summary>
    public class DefensiveManagement : CrisisStation
    {
        [SerializeField, Min(1f)] float orderSeconds = 3f;
        [SerializeField, Min(1f)] float upgradeSeconds = 12f;

        GateManager Manager => GateManager.Instance;

        void Reset()
        {
            displayName = "Defensive management";
            interactDistance = 3.5f;
        }

        protected override string UnavailableReason()
        {
            if (Manager == null) return "GateManager is missing on the Game object";
            if (State.gates.Count == 0) return "There are no gates in the scene";
            return null;
        }

        protected override string WindowHeader()
        {
            string text = $"Soldiers <b>{State.population.soldiers}</b>    At the gates <b>{State.TotalGarrison}</b>    " +
                          $"Free <b>{State.FreeSoldiers}</b>";

            int days = WarRules.DaysToBigRaid(Cfg, State);
            text += $"\nIf raiders come tonight: about <b>{WarRules.ExpectedRaiders(Cfg, State):0}</b>, " +
                    $"power x{WarRules.RaiderPower(Cfg, State):0.00}" +
                    (days == 0 ? "    <color=#ff6666><b>BIG RAID TONIGHT</b></color>" : days > 0 ? $"    Big raid in <b>{days}</b> day(s)" : "");

            foreach (GateState gate in State.gates)
            {
                float points = Manager.DefensePoints(gate);
                text += $"\n{gate.name}: <b>{gate.garrison}</b> soldiers, defense {points:0} (enemy -{Manager.ReductionFor(points):P0})";
            }
            return text;
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Garrison",
                intro = "Choose how many soldiers stand at each gate. The enemy attacks only the gates, " +
                        "so a gate without soldiers falls at once.",
                kind = JobKind.None,
                seconds = orderSeconds
            };

            var gates = new List<GateState>(State.gates);

            for (int i = 0; i < gates.Count; i++)
            {
                int index = i;

                tab.sliders.Add(new CrisisSlider
                {
                    label = $"{gates[i].name}: soldiers",
                    value = gates[i].garrison,
                    // the limit is the army minus what the other sliders already took
                    max = () =>
                    {
                        int others = 0;
                        for (int k = 0; k < tab.sliders.Count; k++)
                            if (k != index) others += tab.sliders[k].value;
                        return Mathf.Max(0, State.population.soldiers - others);
                    }
                });
            }

            tab.preview = values =>
            {
                int total = 0;
                foreach (int v in values) total += v;
                return $"Free soldiers after the order: <b>{State.population.soldiers - total}</b>";
            };

            tab.blockedReason = values =>
            {
                for (int i = 0; i < gates.Count && i < values.Length; i++)
                    if (values[i] != gates[i].garrison) return null;
                return "Nothing changed.";
            };

            tab.execute = (a, values) =>
            {
                // first the gates that lose soldiers, then the gates that get them
                for (int i = 0; i < gates.Count && i < values.Length; i++)
                    if (values[i] < gates[i].garrison) Manager.SetGarrison(gates[i], values[i]);

                for (int i = 0; i < gates.Count && i < values.Length; i++)
                    if (values[i] > gates[i].garrison) Manager.SetGarrison(gates[i], values[i]);

                Debug.Log($"[Defense] Garrison set. Free soldiers: {State.FreeSoldiers}");
                GameMessages.Show($"Garrisons updated. Free soldiers: {State.FreeSoldiers}", MessageKind.Success);
            };

            return new List<CrisisTab> { tab, BuildWallsTab() };
        }

        // ---------- The walls ----------

        CrisisTab BuildWallsTab()
        {
            return new CrisisTab
            {
                title = "Strengthen walls",
                intro = $"Stronger walls give {Cfg.wallPointsPerLevel:0} defense points per level to EVERY gate, and they never wear out. " +
                        "The materials come from the storage.",
                kind = JobKind.Repair,
                seconds = upgradeSeconds,

                preview = values =>
                {
                    if (State.wallLevel >= Cfg.maxUpgradeLevel) return "The walls are at the highest level.";
                    return $"Level {State.wallLevel} -> <b>{State.wallLevel + 1}</b> of {Cfg.maxUpgradeLevel}\n" +
                           $"Cost: {WarRules.CostText(State, WallCost)}";
                },

                blockedReason = values =>
                {
                    if (State.wallLevel >= Cfg.maxUpgradeLevel) return "The walls are at the highest level.";
                    if (WallCost.Count == 0) return "Wall Upgrade Cost is not set in the config.";
                    return WarRules.CanPay(State, WallCost) ? null : "Not enough materials in the storage.";
                },

                execute = (a, values) => StrengthenWalls()
            };
        }

        List<ItemAmount> WallCost => WarRules.UpgradeCost(Cfg.wallUpgradeCost, State.wallLevel);

        void StrengthenWalls()
        {
            List<ItemAmount> cost = WallCost;
            if (State.wallLevel >= Cfg.maxUpgradeLevel || cost.Count == 0) return;

            if (!WarRules.TryPay(State, cost))
            {
                GameMessages.Show("The storage does not have the materials for the walls.", MessageKind.Warning);
                return;
            }

            State.wallLevel++;
            GameMessages.Show($"Walls level {State.wallLevel}: every gate has {Manager.WallPoints:0} defense points from the walls",
                              MessageKind.Success);
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nAt the gates: {State.TotalGarrison}   Free: {State.FreeSoldiers}\n" +
                   "Right-click to assign soldiers to the gates";
        }
    }
}
