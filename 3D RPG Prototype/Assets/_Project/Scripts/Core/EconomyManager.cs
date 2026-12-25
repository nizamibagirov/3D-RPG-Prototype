using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Daily settlement: civilians produce items, the whole population eats.</summary>
    [RequireComponent(typeof(GameManager))]
    public class EconomyManager : MonoBehaviour
    {
        GameManager game;
        ProsperityManager prosperity;
        UnrestManager unrest;
        bool foodWarned;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        /// <summary>Current production multiplier (low prosperity = less production).</summary>
        public float ProductionMultiplier => prosperity != null ? prosperity.ProductionMultiplier : 1f;

        /// <summary>How much food the whole population eats in one day.</summary>
        public int DailyFoodNeed => Mathf.CeilToInt(
            (State.population.civilians + State.population.conscripts) * Cfg.foodPerPersonPerDay +
            State.population.soldiers * Cfg.soldierFoodPerDay);

        private void Start()
        {
            game = GetComponent<GameManager>();
            prosperity = GetComponent<ProsperityManager>();
            unrest = GetComponent<UnrestManager>();

            if (game.State == null)
            {
                Debug.LogError("EconomyManager: GameState is missing.");
                enabled = false;
                return;
            }

            GameEvents.OnDayChanged += OnDayChanged;
        }

        private void OnDestroy()
        {
            GameEvents.OnDayChanged -= OnDayChanged;
        }

        /// <summary>
        /// Fires when the night ends, BEFORE the new morning starts: this is the end of the day that just finished.
        /// Production comes first (it is part of the finished day), then the population eats.
        /// </summary>
        void OnDayChanged(int day)
        {
            Produce();
            Consume();
        }

        // ---------- Production ----------

        /// <summary>What the civilians would produce right now (used by the panel and by Produce).</summary>
        public List<ItemAmount> PreviewProduction()
        {
            var result = new List<ItemAmount>();
            if (Cfg.production == null) return result;

            // the crowd in the village center does not work
            int workers = unrest != null ? unrest.Workers : State.population.civilians;

            foreach (ProductionRule rule in Cfg.production)
            {
                if (rule == null || rule.item == null) continue;

                int amount = Mathf.RoundToInt(workers * rule.perCivilianPerDay * ProductionMultiplier);
                if (amount > 0) result.Add(new ItemAmount { item = rule.item, amount = amount });
            }
            return result;
        }

        void Produce()
        {
            var report = new StringBuilder();
            int lost = 0;

            foreach (ItemAmount entry in PreviewProduction())
            {
                int leftover = State.storage.Add(entry.item, entry.amount);
                int stored = entry.amount - leftover;
                lost += leftover;

                if (stored > 0)
                {
                    if (report.Length > 0) report.Append(", ");
                    report.Append($"{entry.item.displayName} +{stored}");
                }
            }

            if (report.Length > 0)
            {
                Debug.Log($"[Economy] Produced: {report}");
                GameMessages.Show($"Villagers produced: {report}", MessageKind.Success);
            }

            if (lost > 0)
                GameMessages.Show($"The storage is full: {lost} items were lost", MessageKind.Warning);
        }

        void Consume()
        {
            ItemData food = Cfg.foodItem;
            if (food == null)
            {
                if (!foodWarned)
                {
                    Debug.LogWarning("EconomyManager: Food Item is not set in the config, nobody eats.");
                    foodWarned = true;
                }
                return;
            }

            int need = DailyFoodNeed;
            if (need <= 0) return;

            int eaten = Mathf.Min(State.storage.CountOf(food.id), need);
            if (eaten > 0) State.storage.Remove(food.id, eaten);

            int missing = need - eaten;
            if (missing <= 0)
            {
                Debug.Log($"[Economy] Ate {eaten} {food.displayName}");
                GameMessages.Show($"The villagers ate {eaten} {food.displayName}");
                return;
            }

            // famine: the penalty grows with the missing share of the food
            float penalty = (float)missing / need * Cfg.maxStarvationPenalty;
            if (prosperity != null) prosperity.Change(-penalty);

            Debug.Log($"[Economy] Famine! Missing {missing} of {need} {food.displayName}, prosperity -{penalty:0.#}");
            GameMessages.Show($"Famine! {missing} {food.displayName} missing, prosperity -{penalty:0.#}", MessageKind.Warning);
        }

    }
}
