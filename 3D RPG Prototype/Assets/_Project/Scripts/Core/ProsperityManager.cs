using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Owns the village prosperity: the evening settlement, the raid chance derived from it
    /// and the production multiplier (used by the economy later).
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class ProsperityManager : MonoBehaviour
    {
        GameManager game;
        BuildingManager buildings;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        /// <summary>Villagers produce less when prosperity is low (1 = full production).</summary>
        public float ProductionMultiplier =>
            Mathf.Lerp(Cfg.minProductionMultiplier, 1f, State.prosperity / 100f);

        void Start()
        {
            game = GetComponent<GameManager>();
            buildings = GetComponent<BuildingManager>();

            if (game.State == null || game.Items == null)
            {
                Debug.LogError("ProsperityManager: GameState or Item Database is missing.");
                enabled = false;
                return;
            }

            GameEvents.OnPhaseChanged += OnPhaseChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(Phase phase)
        {
            if (phase == Phase.Evening) EvaluateEvening();
        }

        // ---------- Evening settlement ----------

        void EvaluateEvening()
        {
            float shortagePenalty = CalculateShortage() * Cfg.maxShortagePenalty;

            // homeless people lower the prosperity in proportion to their share of the population
            int homeless = buildings != null ? buildings.Homeless : 0;
            int total = State.population.Total;
            float homelessPenalty = total > 0 ? (float)homeless / total * Cfg.maxHomelessPenalty : 0f;

            bool allDone = true;
            foreach (TaskProgress progress in State.dailyTasks)
            {
                if (!progress.completed)
                {
                    allDone = false;
                    break;
                }
            }
            float taskChange = allDone ? Cfg.taskDoneBonus : -Cfg.taskFailPenalty;

            Change(taskChange - shortagePenalty - homelessPenalty);
            State.tonightRaidChance = RaidChanceFor(State.prosperity);

            Debug.Log($"[Prosperity] Evening: tasks {(allDone ? "done" : "FAILED")} ({taskChange:+0.#;-0.#}), " +
                      $"shortage -{shortagePenalty:0.#}, homeless -{homelessPenalty:0.#} -> prosperity {State.prosperity:0.#}, " +
                      $"raid chance tonight = {State.tonightRaidChance:P0}");

            if (allDone)
                GameMessages.Show("All daily tasks are done.", MessageKind.Success);
            else
                GameMessages.Show("Daily tasks unfinished: prosperity falls.", MessageKind.Warning);

            if (homelessPenalty > 0f)
                GameMessages.Show($"{homeless} homeless people: prosperity -{homelessPenalty:0.#}", MessageKind.Warning);

            GameMessages.Show($"Prosperity {State.prosperity:0}, raid chance tonight {State.tonightRaidChance:P0}",
                              State.tonightRaidChance > Cfg.baseRaidChance ? MessageKind.Warning : MessageKind.Info);
        }

        /// <summary>Average shortage (0 = everything in stock, 1 = everything missing) of tracked items.</summary>
        float CalculateShortage()
        {
            float sum = 0f;
            int count = 0;

            foreach (ItemData item in game.Items.All)
            {
                if (item == null || !item.countsForProsperity) continue;

                float ratio = Mathf.Clamp01((float)State.storage.CountOf(item.id) / Mathf.Max(1, item.desiredStock));
                sum += 1f - ratio;
                count++;
            }

            return count > 0 ? sum / count : 0f;
        }

        /// <summary>Base chance while comfortable, rising linearly to the max as prosperity falls to 0.</summary>
        float RaidChanceFor(float prosperity)
        {
            float t = Mathf.Clamp01((Cfg.prosperityComfort - prosperity) / Cfg.prosperityComfort);
            return Mathf.Lerp(Cfg.baseRaidChance, Cfg.maxRaidChance, t);
        }

        // ---------- Public API ----------

        /// <summary>Called by the night system when the raid is over.</summary>
        public void ApplyRaidResult(bool raidSucceeded)
        {
            Change(raidSucceeded ? -Cfg.raidLossPenalty : Cfg.raidHeldBonus);
        }

        public void Change(float delta)
        {
            State.prosperity = Mathf.Clamp(State.prosperity + delta, 0f, 100f);
        }
    }
}
