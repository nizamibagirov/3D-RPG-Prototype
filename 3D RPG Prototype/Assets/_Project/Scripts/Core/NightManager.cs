using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The night: rolls the raid when the night starts, then the raiders attack the two gates.
    /// Every gate is a separate battle: its garrison and its defense items against its part of the raiders.
    /// A fallen gate lets its raiders into the village.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class NightManager : MonoBehaviour
    {
        GameManager game;
        ProsperityManager prosperity;
        BuildingManager buildings;

        float arrivalTimer;     // runtime only: seconds until the raiders arrive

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

            Debug.Log($"[Night] Raid! {State.raidEnemies} enemies, soldiers at the gates: {State.TotalGarrison}");
            GameMessages.Show($"Raiders spotted: {State.raidEnemies} enemies! " +
                              $"Soldiers at the gates: {State.TotalGarrison}. They arrive in {Cfg.raidArrivalSeconds:0} s",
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

        // ---------- The battles ----------

        void ResolveRaid()
        {
            int enemies = State.raidEnemies;
            State.raidEnemies = 0;                  // the raid is over, whatever the result is
            if (enemies <= 0) return;

            GateManager gates = GateManager.Instance;

            // no gates in the scene: everything is open, the raid breaks through
            if (gates == null || State.gates.Count == 0)
            {
                Debug.LogWarning("[Night] There are no gates, the raiders walk into the village.");
                if (prosperity != null) prosperity.ApplyRaidResult(true);
                State.raidsLost++;
                GameMessages.Show("The village has no gates! The raiders walked in.", MessageKind.Warning);
                ApplyDefeat(1f);
                return;
            }

            int[] attackers = SplitEnemies(enemies, State.gates.Count);
            bool anyBreach = false;

            for (int i = 0; i < State.gates.Count; i++)
            {
                GateState gate = State.gates[i];
                int atk = attackers[i];

                if (atk <= 0)
                {
                    GameMessages.Show($"{gate.name}: nobody attacked", MessageKind.Info);
                    continue;
                }

                float reduction = gates.EnemyReduction(gate);
                bool breached;
                float share;

                if (gate.garrison <= 0)
                {
                    // nobody defends the gate
                    breached = true;
                    share = 1f;
                    Debug.Log($"[Night] {gate.name}: {atk} enemies, no garrison -> breached");
                    GameMessages.Show($"{gate.name} had no defenders! {atk} raiders broke in", MessageKind.Warning);
                }
                else
                {
                    BattleResult r = CombatResolver.Fight(
                        atk, gate.garrison,
                        Cfg.enemyPower * (1f - reduction), Cfg.soldierPower,
                        Cfg.killRate, Cfg.battleRandomness);

                    gate.garrison = r.defendersLeft;
                    State.population.soldiers = Mathf.Max(0, State.population.soldiers - r.DefenderLosses);
                    State.soldiersLost += r.DefenderLosses;

                    breached = !r.DefendersWon;
                    share = r.AttackerSurvivorShare;

                    Debug.Log($"[Night] {gate.name}: {atk} enemies (power -{reduction:P0}) vs {r.defendersStart} soldiers, " +
                              $"{r.rounds} rounds -> enemies left {r.attackersLeft}, soldiers left {r.defendersLeft}");

                    if (breached)
                        GameMessages.Show($"{gate.name} fell! All {r.DefenderLosses} defenders died, {r.attackersLeft} raiders broke in",
                                          MessageKind.Warning);
                    else
                        GameMessages.Show($"{gate.name} held: lost {r.DefenderLosses} soldiers, killed {r.AttackerLosses} raiders",
                                          MessageKind.Success);
                }

                gates.WearAfterRaid(gate);

                if (breached)
                {
                    anyBreach = true;
                    ApplyDefeat(share * atk / enemies);     // the damage is proportional to this gate's part of the raid
                }
            }

            // ApplyRaidResult(true) means "the raid succeeded", which is bad for the village
            if (prosperity != null) prosperity.ApplyRaidResult(anyBreach);

            if (anyBreach) State.raidsLost++;
            else State.raidsRepelled++;
        }

        /// <summary>Splits the raiders between the gates (a little randomly).</summary>
        int[] SplitEnemies(int enemies, int gateCount)
        {
            var result = new int[gateCount];
            var weights = new float[gateCount];
            float sum = 0f;

            for (int i = 0; i < gateCount; i++)
            {
                weights[i] = Mathf.Max(0.05f, 1f + Random.Range(-Cfg.raidGateSplitSpread, Cfg.raidGateSplitSpread));
                sum += weights[i];
            }

            int left = enemies;
            for (int i = 0; i < gateCount - 1; i++)
            {
                result[i] = Mathf.Min(left, Mathf.RoundToInt(enemies * weights[i] / sum));
                left -= result[i];
            }
            result[gateCount - 1] = left;

            return result;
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