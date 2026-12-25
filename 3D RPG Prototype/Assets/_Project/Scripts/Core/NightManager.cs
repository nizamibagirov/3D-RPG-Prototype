using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The night. When it starts the raid is rolled (the player does not know it). The NightWindow offers to choose
    /// a commander; when the night is confirmed (with or without a commander) the raid (if any) is fought at the two
    /// gates and the morning comes. Without a commander the soldiers fight with a penalty.
    /// Every gate is a separate battle: its garrison and defense items against its part of the raiders.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class NightManager : MonoBehaviour
    {
        GameManager game;
        DayCycleManager cycle;
        ProsperityManager prosperity;
        BuildingManager buildings;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        /// <summary>The report of the last finished night (null before the first night).</summary>
        public NightReport LastReport { get; private set; }

        const float ReminderShare = 0.15f;      // the warning comes when this share of the day is left
        bool reminded;

        void Start()
        {
            game = GetComponent<GameManager>();
            cycle = GetComponent<DayCycleManager>();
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

        /// <summary>There is no free time after the day, so the player is warned before it ends.</summary>
        void Update()
        {
            if (reminded || State.phase != Phase.Day) return;

            GameClock clock = cycle != null ? cycle.Clock : null;
            if (clock == null || !clock.IsTimed || clock.Remaining > clock.Duration * ReminderShare) return;

            reminded = true;
            GameMessages.Show($"The night is near! A commander needs at least {Cfg.commanderMinStamina:0} stamina and " +
                              $"at most {Cfg.commanderMaxHunger:0} hunger. Check the gates, feed and rest your people.", MessageKind.Info);
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            GameEvents.OnDayChanged -= OnDayChanged;
        }

        // ---------- Phases ----------
        void OnPhaseChanged(Phase phase)
        {
            if (phase == Phase.Day) reminded = false;
            if (phase != Phase.Night) return;

            // roll the raid now, but keep it secret until the night is confirmed
            State.raidEnemies = 0;

            if (Random.value < State.tonightRaidChance)
                State.raidEnemies = RollEnemyCount();

            Debug.Log($"[Night] Night begins. Raid: {(State.raidEnemies > 0 ? State.raidEnemies + " enemies" : "none")} " +
                      $"(chance was {State.tonightRaidChance:P0}), soldiers at the gates: {State.TotalGarrison}");
        }

        /// <summary>The night was skipped (the debug button): the raid is never lost, and there is no commander.</summary>
        void OnDayChanged(int day)
        {
            if (State.raidEnemies <= 0) return;

            Debug.LogWarning("[Night] The night was skipped, the raid is fought now without a commander.");

            var report = new NightReport();
            ResolveRaid(null, report);
            LastReport = report;
            ShowInFeed(report);     // there is no night animation to show it
        }

        int RollEnemyCount()
        {
            float baseCount = WarRules.ExpectedRaiders(Cfg, State);
            float luck = 1f + Random.Range(-Cfg.raidEnemyVariance, Cfg.raidEnemyVariance);
            return Mathf.Max(1, Mathf.RoundToInt(baseCount * luck));
        }

        // ---------- Confirmation (called by the NightWindow) ----------

        /// <summary>
        /// The night is decided: the commander (can be null) pays his cost, the raid (if any) is fought
        /// and the morning starts.
        /// </summary>
        public bool ConfirmNight(CharacterAgent commander)
        {
            if (State.phase != Phase.Night) return false;

            var report = new NightReport { commanderName = commander != null ? commander.DisplayName : null };

            if (commander != null)
            {
                if (VitalsManager.Instance != null) VitalsManager.Instance.PayCommand(commander);

                Debug.Log($"[Night] Commander: {commander.DisplayName}");
            }
            else
            {
                Debug.Log("[Night] No commander.");
            }

            if (State.raidEnemies > 0) ResolveRaid(commander, report);

            LastReport = report;

            NightSequence sequence = GetComponent<NightSequence>();
            if (sequence != null)
            {
                sequence.Begin();
            }
            else
            {
                // no presentation in the scene: show everything at once and start the morning
                ShowInFeed(report);
                if (!report.raid) GameMessages.Show("A quiet night.", MessageKind.Info);
                cycle.NextPhase();      // Night -> next day, Morning
            }

            return true;
        }

        static void ShowInFeed(NightReport report)
        {
            foreach (NightReport.Line line in report.lines)
                GameMessages.Show(line.text, line.kind);
        }

        // ---------- The battles ----------

        void ResolveRaid(CharacterAgent commander, NightReport report)
        {
            var previous = GameMessages.Interceptor;
            GameMessages.Interceptor = report.Capture;

            try
            {
                FightRaid(commander, report);
            }
            finally
            {
                GameMessages.Interceptor = previous;
            }
        }

        void FightRaid(CharacterAgent commander, NightReport report)
        {
            int enemies = State.raidEnemies;
            State.raidEnemies = 0;                  // the raid is over, whatever the result is
            if (enemies <= 0) return;

            report.raid = true;
            report.enemies = enemies;

            GateManager gates = GateManager.Instance;

            // without a commander the soldiers fight worse
            float soldierPower = WarRules.SoldierPower(Cfg, State);
            if (commander == null) soldierPower *= Cfg.noCommanderPowerMultiplier;

            GameMessages.Show($"Raiders attack the gates: {enemies} enemies!", MessageKind.Warning);
            if (commander == null)
                GameMessages.Show($"No commander: our soldiers fight at {Cfg.noCommanderPowerMultiplier:P0} strength!", MessageKind.Warning);

            // no gates in the scene: everything is open, the raid breaks through
            if (gates == null || State.gates.Count == 0)
            {
                Debug.LogWarning("[Night] There are no gates, the raiders walk into the village.");
                if (prosperity != null) prosperity.ApplyRaidResult(true);
                State.raidsLost++;
                report.breached = true;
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
                        WarRules.RaiderPower(Cfg, State) * (1f - reduction), soldierPower,
                        Cfg.killRate, Cfg.battleRandomness);

                    gate.garrison = r.defendersLeft;
                    State.population.soldiers = Mathf.Max(0, State.population.soldiers - r.DefenderLosses);
                    State.soldiersLost += r.DefenderLosses;

                    report.soldiersLost += r.DefenderLosses;
                    report.raidersKilled += r.AttackerLosses;

                    // the raiders who died here are missing in the enemy village
                    State.enemyVillageLosses += Mathf.RoundToInt(r.AttackerLosses * Cfg.raidKillsWeakenVillage);

                    breached = !r.DefendersWon;
                    share = r.AttackerSurvivorShare;

                    Debug.Log($"[Night] {gate.name}: {atk} enemies (power -{reduction:P0}) vs {r.defendersStart} soldiers " +
                              $"(power {soldierPower:0.##}), {r.rounds} rounds -> enemies left {r.attackersLeft}, soldiers left {r.defendersLeft}");

                    if (breached)
                        GameMessages.Show($"{gate.name} fell! All {r.DefenderLosses} defenders died, {r.attackersLeft} raiders broke in",
                                          MessageKind.Warning);
                    else
                    {
                        // the gate held: a part of the fallen soldiers is only wounded
                        int wounded = Mathf.RoundToInt(r.DefenderLosses * Cfg.woundedShare);
                        State.population.conscripts += wounded;
                        State.soldiersLost -= wounded;
                        report.soldiersLost -= wounded;

                        GameMessages.Show($"{gate.name} held: lost {r.DefenderLosses} soldiers, killed {r.AttackerLosses} raiders",
                                          MessageKind.Success);

                        if (wounded > 0)
                            GameMessages.Show($"{wounded} of them are only wounded: they are conscripts now and need new equipment",
                                              MessageKind.Info);
                    }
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

            report.breached = anyBreach;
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
