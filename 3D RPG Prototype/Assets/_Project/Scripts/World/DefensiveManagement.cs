using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The defense headquarters: assigns the soldiers to the two gates.</summary>
    public class DefensiveManagement : CrisisStation
    {
        [SerializeField, Min(1f)] float orderSeconds = 3f;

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

            return new List<CrisisTab> { tab };
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nAt the gates: {State.TotalGarrison}   Free: {State.FreeSoldiers}\n" +
                   "Right-click to assign soldiers to the gates";
        }
    }
}
