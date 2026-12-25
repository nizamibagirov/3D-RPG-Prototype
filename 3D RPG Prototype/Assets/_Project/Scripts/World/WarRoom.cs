using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The war room. After the bridge is rebuilt the army can be sent to the enemy village from here.
    /// The character who gives the order leads the army (a fit commander gives a power bonus).
    /// </summary>
    public class WarRoom : CrisisStation
    {
        [SerializeField, Min(1f)] float assaultSeconds = 15f;

        // the forecast runs 200 simulations: remember it until a number changes
        int cacheSent = -1, cacheDefenders = -1, cachePower = -1, cacheEnemy = -1;
        Forecast cacheValue;

        WarManager War => WarManager.Instance;

        void Reset()
        {
            displayName = "War room";
            interactDistance = 3.5f;
        }

        protected override string UnavailableReason()
        {
            if (War == null) return "WarManager is missing on the Game object";
            if (!State.bridge.built) return "The bridge is not rebuilt yet: the army cannot cross.";
            if (State.phase == Phase.Night) return "The army cannot march at night.";
            return null;
        }

        protected override string WindowHeader()
        {
            return $"Enemy defenders (scouts): <b>{War.EnemyDefenders}</b>, level <b>{War.EnemyLevel}</b> (power x{War.EnemyPower:0.00})\n" +
                   $"Free soldiers <b>{State.FreeSoldiers}</b> (at the gates {State.TotalGarrison})";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            List<AssaultItem> items = Cfg.assaultItems.FindAll(a => a.item != null);

            var tab = new CrisisTab
            {
                title = "Final assault",
                intro = "Send the army over the bridge. The supplies come from the storage and make the soldiers stronger. " +
                        "A rested, fed commander adds more. The soldiers at the gates stay home.",
                kind = JobKind.None,
                seconds = assaultSeconds
            };

            tab.sliders.Add(new CrisisSlider
            {
                label = "Soldiers to send",
                max = () => State.FreeSoldiers
            });

            foreach (AssaultItem i in items)
            {
                AssaultItem item = i;       // the lambda must not see a changing loop variable

                tab.sliders.Add(new CrisisSlider
                {
                    label = $"{item.item.displayName} ({item.powerPoints:0.##} pts each)",
                    max = () => State.storage.CountOf(item.item.id)
                });
            }

            tab.preview = values => BuildPreview(agent, items, values);

            tab.blockedReason = values => values[0] <= 0 ? "Choose how many soldiers to send." : null;

            tab.execute = (a, values) => Execute(a, items, values);

            return new List<CrisisTab> { tab };
        }

        static float Points(List<AssaultItem> items, int[] values)
        {
            float sum = 0f;
            for (int i = 0; i < items.Count && i + 1 < values.Length; i++)
                sum += values[i + 1] * items[i].powerPoints;
            return sum;
        }

        string BuildPreview(CharacterAgent agent, List<AssaultItem> items, int[] values)
        {
            int sent = values[0];
            int defenders = War.EnemyDefenders;

            bool fit = War.CommanderFit(agent);
            float points = Points(items, values);
            float multiplier = War.ForceMultiplier(points, fit);
            float power = WarRules.SoldierPower(Cfg, State) * multiplier;

            string commander = fit
                ? $"<color=#88ff88>{agent.DisplayName} leads the army (+{Cfg.assaultCommanderBonus:P0}, " +
                  $"-{Cfg.commanderStaminaCost:0} stamina)</color>"
                : $"<color=#ffcc66>{agent.DisplayName} is not fit to command: no commander bonus</color>";

            string text = $"Soldiers sent: <b>{sent}</b>    Army power: <b>x{power:0.00}</b> " +
                          $"(weapons level {State.weaponLevel}, supplies +{War.SupplyBonus(points):P0})\n{commander}";

            if (sent <= 0 || defenders <= 0) return text;

            int powerKey = Mathf.RoundToInt(power * 100f);
            int enemyKey = Mathf.RoundToInt(War.EnemyPower * 100f);
            if (enemyKey != cacheEnemy || sent != cacheSent || defenders != cacheDefenders || powerKey != cachePower)
            {
                cacheValue = BattleForecast.Estimate(sent, defenders, power, War.EnemyPower, Cfg.killRate, Cfg.battleRandomness);
                cacheSent = sent;
                cacheDefenders = defenders;
                cachePower = powerKey;
                cacheEnemy = enemyKey;
            }

            Forecast f = cacheValue;
            string color = f.winChance >= 0.7f ? "#88ff88" : f.winChance >= 0.4f ? "#ffcc66" : "#ff6666";

            return text +
                   $"\nChance to take the village: <color={color}><b>{f.winChance:P0}</b></color>" +
                   $"\nExpected losses: ours ~{f.avgAttackerLosses:0}, the enemy ~{f.avgDefenderLosses:0} (of {defenders})";
        }

        void Execute(CharacterAgent leader, List<AssaultItem> items, int[] values)
        {
            if (!State.bridge.built || State.phase == Phase.Night)
            {
                GameMessages.Show("The army cannot march now.", MessageKind.Warning);
                return;
            }

            // the supplies leave the storage (all or nothing is not needed: what is missing is simply not taken)
            float points = 0f;
            for (int i = 0; i < items.Count && i + 1 < values.Length; i++)
            {
                int n = Mathf.Min(values[i + 1], State.storage.CountOf(items[i].item.id));
                if (n <= 0 || !State.storage.Remove(items[i].item.id, n)) continue;

                points += n * items[i].powerPoints;
            }

            War.LaunchAssault(leader, values[0], points);
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            if (War == null) return $"<b>{displayName}</b>";

            if (!State.bridge.built)
                return $"<b>{displayName}</b>\n<color=#ff6666>The bridge is not rebuilt yet</color>";

            return $"<b>{displayName}</b>\nEnemy defenders: {War.EnemyDefenders} (level {War.EnemyLevel})\nFree soldiers: {State.FreeSoldiers}" +
                   "\nRight-click to plan the final assault";
        }
    }
}
