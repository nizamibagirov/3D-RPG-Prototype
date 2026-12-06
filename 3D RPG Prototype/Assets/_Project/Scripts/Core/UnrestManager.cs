using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Daily unrest: grows when the prosperity is low, causes desertions and revolts.</summary>
    [RequireComponent(typeof(GameManager))]
    public class UnrestManager : MonoBehaviour
    {
        GameManager game;
        ProsperityManager prosperity;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        bool Ready => game != null && game.State != null && game.Config != null;

        /// <summary>How many civilians would stand in the village center at this unrest level.</summary>
        public int CrowdFor(float unrestValue)
        {
            if (!Ready) return 0;
            return Mathf.RoundToInt(State.population.civilians * Mathf.Clamp01(unrestValue / 100f) * Cfg.crowdShareAtMaxUnrest);
        }

        /// <summary>The crowd right now (they do not work).</summary>
        public int Crowd => Ready ? CrowdFor(State.unrest) : 0;

        /// <summary>Civilians who are not in the crowd: only they produce.</summary>
        public int Workers => Ready ? Mathf.Max(0, State.population.civilians - Crowd) : 0;

        private void Start()
        {
            game = GetComponent<GameManager>();
            prosperity = GetComponent<ProsperityManager>();

            if (game.State == null)
            {
                Debug.LogError("UnrestManager: GameState is missing.");
                enabled = false;
                return;
            }

            GameEvents.OnDayChanged += OnDayChanged;
        }

        private void OnDestroy()
        {
            GameEvents.OnDayChanged -= OnDayChanged;
        }

        /// <summary>The end of the day that just finished (before the new morning and its tasks).</summary>
        void OnDayChanged(int day)
        {
            UpdateUnrest();
            RollDesertion();
            CheckRevolt();
        }

        void UpdateUnrest()
        {
            // the further the prosperity is below the comfort level, the faster the unrest grows
            float t = Mathf.Clamp01((Cfg.prosperityComfort - State.prosperity) / Cfg.prosperityComfort);
            float delta = t > 0f ? t * Cfg.maxDailyUnrestGain : -Cfg.dailyUnrestDecay;

            State.ChangeUnrest(delta);
            Debug.Log($"[Unrest] {delta:+0.#;-0.#} -> {State.unrest:0.#} (prosperity {State.prosperity:0.#})");
        }

        void RollDesertion()
        {
            int conscripts = State.population.conscripts;
            if (conscripts <= 0) return;

            float chance = State.unrest / 100f * Cfg.maxDesertionChance;
            if (Random.value >= chance) return;

            int count = Mathf.Min(conscripts, Random.Range(1, 4));
            State.population.conscripts -= count;
            State.deserters += count;

            Debug.Log($"[Unrest] {count} conscript(s) deserted (chance was {chance:P0})");
            GameMessages.Show($"{count} conscript(s) deserted and are hiding outside the village", MessageKind.Warning);
        }

        void CheckRevolt()
        {
            if (State.unrest < Cfg.revoltThreshold) return;

            int fled = Mathf.RoundToInt(State.population.civilians * Cfg.revoltCivilianLossFraction);
            State.population.civilians -= fled;

            if (prosperity != null) prosperity.Change(-Cfg.revoltProsperityPenalty);
            State.unrest = Cfg.unrestAfterRevolt;

            Debug.Log($"[Unrest] Revolt! {fled} civilians fled");
            GameMessages.Show($"Revolt! {fled} civilians left the village, prosperity -{Cfg.revoltProsperityPenalty:0.#}",
                              MessageKind.Warning);
        }
    }
}
