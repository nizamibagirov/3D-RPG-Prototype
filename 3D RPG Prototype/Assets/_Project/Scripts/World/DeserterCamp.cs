using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Where the deserters hide. Persuade them with gifts or bring them back by force.</summary>
    public class DeserterCamp : CrisisStation
    {
        [Header("Talk")]
        [Tooltip("What can be offered and how much persuasion one unit gives")]
        [SerializeField] GiftOffer[] gifts;
        [SerializeField, Min(1f)] float persuasionPerDeserter = 10f;
        [SerializeField, Min(1f)] float talkSeconds = 8f;

        [Header("Force")]
        [SerializeField, Min(1f)] float forceSeconds = 6f;

        readonly ForecastCache forecast = new ForecastCache();

        void Reset()
        {
            displayName = "Deserters' camp";
            interactDistance = 3.5f;
        }

        protected override string UnavailableReason()
        {
            return State.deserters > 0 ? null : "Nobody is hiding here";
        }

        protected override string WindowHeader()
        {
            return $"Deserters hiding: <b>{State.deserters}</b>    Soldiers: <b>{State.population.soldiers}</b>";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            return new List<CrisisTab> { BuildTalkTab(agent), BuildForceTab() };
        }

        // ---------- Talk ----------

        int ReturnedFor(List<GiftOffer> used, int[] values, float bonus)
        {
            float persuasion = GiftPower(used, values) * (1f + bonus);
            return Mathf.Min(State.deserters, Mathf.FloorToInt(persuasion / persuasionPerDeserter));
        }

        CrisisTab BuildTalkTab(CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Talk",
                intro = "\"There is a warm meal waiting for you. Come back.\"",
                kind = JobKind.Talk,
                seconds = talkSeconds
            };

            List<GiftOffer> used = AddGiftSliders(tab, agent, gifts, "persuasion");
            float bonus = agent.ChanceBonusFor(JobKind.Talk);

            tab.preview = values =>
            {
                float persuasion = GiftPower(used, values) * (1f + bonus);
                int returned = ReturnedFor(used, values, bonus);

                string text = $"Persuasion: {persuasion:0.#}   (one deserter needs {persuasionPerDeserter:0.#})\n" +
                              $"Returns: <b>{returned}</b> of {State.deserters} deserters";

                if (bonus > 0f)
                    text += $"\n<color=#88ff88>Persuasive speaker: gifts work {bonus:P0} better</color>";

                return text;
            };

            tab.blockedReason = values =>
            {
                if (used.Count == 0) return "No gifts are set up for this camp (see the Gifts list in the Inspector).";
                return ReturnedFor(used, values, bonus) <= 0
                    ? $"Offer more: one deserter needs {persuasionPerDeserter:0.#} persuasion."
                    : null;
            };

            tab.execute = (a, values) =>
            {
                int count = ReturnedFor(used, values, a.ChanceBonusFor(JobKind.Talk));
                if (count <= 0)
                {
                    GameMessages.Show("Nobody was persuaded.", MessageKind.Warning);
                    return;
                }

                if (!TakeGifts(a, used, values)) return;

                ReturnDeserters(count);
                GameMessages.Show($"{count} deserter(s) accepted the offer and returned", MessageKind.Success);
            };

            return tab;
        }

        // ---------- Force ----------

        CrisisTab BuildForceTab()
        {
            var tab = new CrisisTab
            {
                title = "Use force",
                intro = "Send soldiers to drag the deserters back. Some of the beaten deserters will not survive.",
                kind = JobKind.None,
                seconds = forceSeconds
            };

            tab.sliders.Add(new CrisisSlider
            {
                label = "Soldiers to send",
                max = () => State.population.soldiers
            });

            tab.preview = values => ForcePreview(values[0]);
            tab.blockedReason = values => values[0] <= 0 ? "Choose how many soldiers to send." : null;
            tab.execute = (a, values) => ExecuteForce(values[0]);

            return tab;
        }

        string ForcePreview(int sent)
        {
            int deserters = State.deserters;
            string head = $"Deserters: {deserters}    Soldiers sent: {sent}";
            if (deserters <= 0 || sent <= 0) return head;

            if (BattleForecast.IsOverwhelming(sent, Cfg.soldierPower, deserters, Cfg.deserterPower, Cfg.fearRatio))
            {
                return head + $"\n<color=#88ff88>They will surrender without a fight: all {deserters} return.</color>" +
                       $"\nUnrest +{Cfg.forceHarshness:0.#}";
            }

            Forecast f = forecast.Get(sent, deserters, Cfg.soldierPower, Cfg.deserterPower, Cfg.killRate, Cfg.battleRandomness);
            string color = f.winChance >= 0.7f ? "#88ff88" : f.winChance >= 0.4f ? "#ffcc66" : "#ff6666";

            float captured = f.avgDefenderLosses * Cfg.deserterCaptureShare;

            return head +
                   $"\nChance to defeat all of them: <color={color}><b>{f.winChance:P0}</b></color>" +
                   $"\nExpected: soldiers lost ~{f.avgAttackerLosses:0}, deserters captured ~{captured:0}, " +
                   $"deserters killed ~{f.avgDefenderLosses - captured:0}" +
                   $"\nUnrest +{Cfg.forceHarshness:0.#}";
        }

        void ExecuteForce(int sent)
        {
            sent = Mathf.Min(sent, State.population.soldiers);
            int deserters = State.deserters;

            if (sent <= 0 || deserters <= 0)
            {
                GameMessages.Show("There was nobody to send or nobody to catch.", MessageKind.Warning);
                return;
            }

            State.ChangeUnrest(Cfg.forceHarshness);

            // they surrender without a fight
            if (BattleForecast.IsOverwhelming(sent, Cfg.soldierPower, deserters, Cfg.deserterPower, Cfg.fearRatio))
            {
                ReturnDeserters(deserters);
                GameMessages.Show($"All {deserters} deserters surrendered to {sent} soldiers", MessageKind.Success);
                return;
            }

            BattleResult r = CombatResolver.Fight(sent, deserters, Cfg.soldierPower, Cfg.deserterPower,
                                                  Cfg.killRate, Cfg.battleRandomness);

            State.population.soldiers = Mathf.Max(0, State.population.soldiers - r.AttackerLosses);
            State.soldiersLost += r.AttackerLosses;

            int down = r.DefenderLosses;                                    // deserters who are out of action
            int captured = Mathf.RoundToInt(down * Cfg.deserterCaptureShare);
            int killed = down - captured;

            State.deserters -= down;
            State.population.conscripts += captured;
            State.desertersReturned += captured;

            Debug.Log($"[Deserters] {sent} soldiers vs {deserters}: soldiers lost {r.AttackerLosses}, captured {captured}, killed {killed}");

            bool won = r.defendersLeft <= 0 && r.attackersLeft > 0;
            GameMessages.Show($"{(won ? "The camp was taken" : "The fight was hard")}: lost {r.AttackerLosses} soldiers, " +
                              $"{captured} deserters returned, {killed} died, {State.deserters} still hiding",
                              won ? MessageKind.Success : MessageKind.Warning);
        }

        void ReturnDeserters(int count)
        {
            count = Mathf.Min(count, State.deserters);
            State.deserters -= count;
            State.population.conscripts += count;
            State.desertersReturned += count;
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            if (State.deserters <= 0) return $"<b>{displayName}</b>\nNobody is hiding here";

            return $"<b>{displayName}</b>\nDeserters hiding: {State.deserters}\nRight-click to persuade them or use force";
        }
    }
}