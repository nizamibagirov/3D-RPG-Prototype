using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The place to calm the people: a speech (free) or a food distribution (costs food).</summary>
    public class TownSquare : CrisisStation
    {
        [Header("Talk")]
        [Tooltip("What can be given to the people and how much unrest one unit removes")]
        [SerializeField] GiftOffer[] gifts;
        [SerializeField, Min(1f)] float talkSeconds = 8f;

        [Header("Force")]
        [SerializeField, Min(1f)] float forceSeconds = 6f;

        readonly ForecastCache forecast = new ForecastCache();

        void Reset()
        {
            displayName = "Town square";
            interactDistance = 3.5f;
        }

        protected override string WindowHeader()
        {
            return $"Unrest <b>{State.unrest:0.#}</b>/100    Crowd <b>{Unrest.Crowd}</b>    Soldiers <b>{State.population.soldiers}</b>";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            return new List<CrisisTab> { BuildTalkTab(agent), BuildForceTab() };
        }

        // ---------- Talk ----------
        CrisisTab BuildTalkTab(CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Talk",
                intro = "\"A full table makes a calmer street.\" Choose what to give to the people.",
                kind = JobKind.Talk,
                seconds = talkSeconds
            };

            List<GiftOffer> used = AddGiftSliders(tab, agent, gifts, "calm");
            float bonus = agent.ChanceBonusFor(JobKind.Talk);       // a diplomat makes the gifts work better

            tab.preview = values =>
            {
                float relief = GiftPower(used, values) * (1f + bonus);
                float after = Mathf.Max(0f, State.unrest - relief);

                string text = $"Unrest: {State.unrest:0.#} -> <b>{after:0.#}</b>   (-{State.unrest - after:0.#})\n" +
                              $"Crowd in the center: {Unrest.Crowd} -> <b>{Unrest.CrowdFor(after)}</b>";

                if (bonus > 0f)
                    text += $"\n<color=#88ff88>Persuasive speaker: gifts work {bonus:P0} better</color>";

                return text;
            };

            tab.blockedReason = values =>
            {
                if (used.Count == 0) return "No gifts are set up for this square (see the Gifts list in the Inspector).";
                if (State.unrest <= 0f) return "The people are already calm.";
                return GiftPower(used, values) <= 0f ? "Choose what to give to the people." : null;
            };

            tab.execute = (a, values) =>
            {
                if (!TakeGifts(a, used, values)) return;

                float relief = GiftPower(used, values) * (1f + a.ChanceBonusFor(JobKind.Talk));
                float before = State.unrest;
                int crowdBefore = Unrest.Crowd;

                State.ChangeUnrest(-relief);

                GameMessages.Show($"The people calmed down: unrest -{before - State.unrest:0.#}, " +
                                  $"crowd {crowdBefore} -> {Unrest.Crowd}", MessageKind.Success);
            };

            return tab;
        }

        // ---------- Force ----------

        CrisisTab BuildForceTab()
        {
            var tab = new CrisisTab
            {
                title = "Use force",
                intro = "Send soldiers to break up the crowd. The more soldiers, the safer, but blood makes the people bitter.",
                kind = JobKind.None,
                seconds = forceSeconds
            };

            tab.sliders.Add(new CrisisSlider
            {
                label = "Soldiers to send",
                max = () => State.population.soldiers
            });

            tab.preview = values => ForcePreview(values[0]);

            tab.blockedReason = values =>
            {
                if (Unrest.Crowd <= 0) return "Nobody is gathered in the center.";
                return values[0] <= 0 ? "Choose how many soldiers to send." : null;
            };

            tab.execute = (a, values) => ExecuteForce(values[0]);

            return tab;
        }

        float SuppressedUnrest()
        {
            return Mathf.Clamp(State.unrest * Cfg.suppressedUnrestKept + Cfg.forceHarshness, 0f, 100f);
        }

        string ForcePreview(int sent)
        {
            int crowd = Unrest.Crowd;
            string head = $"Crowd: {crowd}    Soldiers sent: {sent}";
            if (crowd <= 0 || sent <= 0) return head;

            float after = SuppressedUnrest();

            if (BattleForecast.IsOverwhelming(sent, Cfg.soldierPower, crowd, Cfg.crowdPower, Cfg.fearRatio))
            {
                return head + "\n<color=#88ff88>The crowd will disperse in fear: no fight, no losses.</color>" +
                       $"\nUnrest: {State.unrest:0.#} -> <b>{after:0.#}</b>";
            }

            Forecast f = forecast.Get(sent, crowd, Cfg.soldierPower, Cfg.crowdPower, Cfg.killRate, Cfg.battleRandomness);
            string color = f.winChance >= 0.7f ? "#88ff88" : f.winChance >= 0.4f ? "#ffcc66" : "#ff6666";

            return head +
                   $"\nChance to break the crowd: <color={color}><b>{f.winChance:P0}</b></color>" +
                   $"\nExpected losses: soldiers ~{f.avgAttackerLosses:0}, civilians ~{f.avgDefenderLosses:0}" +
                   $"\nOn success the unrest becomes {after:0.#}. On failure: +{Cfg.forceFailUnrest:0.#}";
        }

        void ExecuteForce(int sent)
        {
            sent = Mathf.Min(sent, State.population.soldiers);
            int crowd = Unrest.Crowd;

            if (sent <= 0 || crowd <= 0)
            {
                GameMessages.Show("There was nobody to send or nobody to disperse.", MessageKind.Warning);
                return;
            }

            // the crowd gives up without a fight
            if (BattleForecast.IsOverwhelming(sent, Cfg.soldierPower, crowd, Cfg.crowdPower, Cfg.fearRatio))
            {
                State.unrest = SuppressedUnrest();
                GameMessages.Show($"The crowd of {crowd} dispersed in fear of {sent} soldiers (unrest {State.unrest:0.#})",
                                  MessageKind.Success);
                return;
            }

            BattleResult r = CombatResolver.Fight(sent, crowd, Cfg.soldierPower, Cfg.crowdPower,
                                                  Cfg.killRate, Cfg.battleRandomness);

            State.population.soldiers = Mathf.Max(0, State.population.soldiers - r.AttackerLosses);
            State.soldiersLost += r.AttackerLosses;
            State.population.civilians = Mathf.Max(0, State.population.civilians - r.DefenderLosses);

            Debug.Log($"[Crowd] {sent} soldiers vs crowd {crowd}: soldiers lost {r.AttackerLosses}, civilians died {r.DefenderLosses}");

            bool won = r.defendersLeft <= 0 && r.attackersLeft > 0;
            if (won)
            {
                State.unrest = SuppressedUnrest();
                GameMessages.Show($"The crowd was broken. Lost {r.AttackerLosses} soldiers, {r.DefenderLosses} civilians died " +
                                  $"(unrest {State.unrest:0.#})", MessageKind.Success);
            }
            else
            {
                State.ChangeUnrest(Cfg.forceFailUnrest);
                GameMessages.Show($"The soldiers were overwhelmed! Lost {r.AttackerLosses}, " +
                                  $"{r.DefenderLosses} civilians died, unrest +{Cfg.forceFailUnrest:0.#}", MessageKind.Warning);
            }
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nUnrest: {State.unrest:0.#} / 100\nCrowd in the center: {Unrest.Crowd}" +
                   "\nRight-click to talk or use force";
        }
    }
}
