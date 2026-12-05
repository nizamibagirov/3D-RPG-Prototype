using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The night: rolls the raid when the night starts, resolves the battle a little later
    /// and applies the consequences. Only soldiers fight.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class NightManager : MonoBehaviour
    {
        GameManager game;
        ProsperityManager prosperity;
        BuildingManager buildings;

        float arrivalTimer;     // runtime only: seconds untill the raiders arrive

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        void Start()
        {
            game = GetComponent<GameManager>();
            prosperity = GetComponent<ProsperityManager>();
            buildings = GetComponent<BuildingManager>();

            if (game.State == null)
            {
                Debug.LogError("NightManager: GameState is missing.");
                enabled = false;
                return;
            }

            GameEvents.OnPhaseChanged += OnPhaseChanged;
            GameEvents.OnDayChanged += OnDayChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            GameEvents.OnDayChanged -= OnDayChanged;
        }

        void Update()
        {
            if (State.raidEnemies <= 0 || State.phase != Phase.Night) return;

            arrivalTimer -= Time.deltaTime;
            if (arrivalTimer <= 0f) ResolveRaid();
        }

        // ---------- Night start ----------
        void OnPhaseChanged(Phase phase)
        {
            if (phase != Phase.Night) return;

            State.raidEnemies = 0;

            if (Random.value >= State.tonightRaidChance)
            {
                Debug.Log($"[Night] No raid (chance was {State.tonightRaidChance:P0})");
                GameMessages.Show("A quiet night.", MessageKind.Info);
                return;
            }

            State.raidEnemies = RollEnemyCount();
            arrivalTimer = Cfg.raidArrivalSeconds;

            Debug.Log($"[Night] Raid! {State.raidEnemies} enemies vs {State.population.soldiers} soldiers");
            GameMessages.Show($"Raiders spotted: {State.raidEnemies} enemies! " +
                              $"Our soldiers: {State.population.soldiers}. They arrive in {Cfg.raidArrivalSeconds:0} s",
                              MessageKind.Warning);
        }

        /// <summary>The day ended before the raiders arrived (the night was skipped): fight now, the raid is never lost.</summary>
        void OnDayChanged(int day)
        {
            if (State.raidEnemies > 0) ResolveRaid();
        }

        int RollEnemyCount()
        {
            float baseCount = Cfg.raidBaseEnemies + Cfg.raidEnemiesPerDay * (State.day - 1);
            float luck = 1f + Random.Range(-Cfg.raidEnemyVariance, Cfg.raidEnemyVariance);
            return Mathf.Max(1, Mathf.RoundToInt(baseCount * luck));
        }

        // ---------- The battle ----------

        void ResolveRaid()
        {
            int enemies = State.raidEnemies;
            State.raidEnemies = 0;                  // the raid is over, whatever the result is
            if (enemies <= 0) return;

            BattleResult result = CombatResolver.Fight(
                enemies, State.population.soldiers,
                Cfg.enemyPower, Cfg.soldierPower,
                Cfg.killRate, Cfg.battleRandomness);

            State.population.soldiers = result.defendersLeft;
            State.soldiersLost += result.DefenderLosses;

            Debug.Log($"[Night] Battle: {result.attackersStart} enemies vs {result.defendersStart} soldiers, " +
                      $"{result.rounds} rounds -> enemies left {result.attackersLeft}, soldiers left {result.defendersLeft}");

            // ApplyRaidResult(true) means "the raid succeeded", which is bad for the village
            if (prosperity != null) prosperity.ApplyRaidResult(!result.DefendersWon);

            if (result.DefendersWon)
            {
                State.raidsRepelled++;
                GameMessages.Show($"Raid repelled! Lost {result.DefenderLosses} soldiers, " +
                                  $"killed {result.AttackerLosses} raiders (prosperity +{Cfg.raidHeldBonus:0.#})",
                                  MessageKind.Success);
            }
            else
            {
                State.raidsLost++;
                GameMessages.Show($"The raid broke through! All {result.DefenderLosses} defenders fell, " +
                                  $"{result.attackersLeft} raiders remain (prosperity -{Cfg.raidLossPenalty:0.#})",
                                  MessageKind.Warning);
                ApplyDefeat(result.AttackerSurvivorShare);
            }
        }

        /// <summary>The stronger the surviving raiders, the heavier the damage.</summary>
        void ApplyDefeat(float share)
        {
            // loot: a part of every item in the storage
            int looted = 0;
            foreach (ItemData item in game.Items.All)
            {
                if (item == null) continue;

                int take = Mathf.FloorToInt(State.storage.CountOf(item.id) * Cfg.lootFraction * share);
                if (take > 0 && State.storage.Remove(item.id, take)) looted += take;
            }
            if (looted > 0) GameMessages.Show($"Raiders looted {looted} items from the storage", MessageKind.Warning);

            // civilians
            int dead = Mathf.RoundToInt(State.population.civilians * Cfg.raidCivilianLossFraction * share);
            if (dead > 0)
            {
                State.population.civilians -= dead;
                GameMessages.Show($"{dead} civilians were killed", MessageKind.Warning);
            }

            // buildings (BreakRandom shows its own message for each one)
            if (buildings != null)
            {
                int toBreak = Mathf.CeilToInt(Cfg.maxBuildingsDamaged * share);
                for (int i = 0; i < toBreak; i++)
                {
                    if (!buildings.BreakRandom()) break;
                }
            }
        }

    }
}