using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The war: the enemy village, the final assault over the bridge and the end of the game (victory or defeat).
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class WarManager : MonoBehaviour
    {
        public static WarManager Instance { get; private set; }

        GameManager game;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        /// <summary>Defenders of the enemy village now (grows every day, earlier assaults killed some).</summary>
        public int EnemyDefenders
        {
            get
            {
                return WarRules.EnemyDefenders(Cfg, State);
            }
        }

        /// <summary>The level of the enemy village (every level makes its soldiers stronger).</summary>
        public int EnemyLevel => WarRules.EnemyLevel(Cfg, State);

        /// <summary>Power of one defender of the enemy village today.</summary>
        public float EnemyPower => WarRules.EnemyVillagePower(Cfg, State);

        void Awake()
        {
            Instance = this;
            game = GetComponent<GameManager>();
            GameEvents.OnPhaseChanged += OnPhaseChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            if (Instance == this) Instance = null;
        }

        // ---------- The news of the scouts ----------

        /// <summary>When the day starts the player hears what the enemy is doing, so the army can be planned in time.</summary>
        void OnPhaseChanged(Phase phase)
        {
            if (phase != Phase.Day || State == null || State.result != GameResult.None) return;

            if (Cfg.enemyLevelEveryDays > 0 && State.day > 1 && (State.day - 1) % Cfg.enemyLevelEveryDays == 0)
                GameMessages.Show($"The enemy village grew to level {EnemyLevel}: its soldiers are stronger now", MessageKind.Warning);

            int days = WarRules.DaysToBigRaid(Cfg, State);
            int raiders = Mathf.RoundToInt(WarRules.ExpectedRaiders(Cfg, State));

            if (days == 0)
                GameMessages.Show($"Scouts: a BIG RAID comes tonight, about {raiders} raiders! Man and strengthen both gates", MessageKind.Warning);
            else if (days == 1)
                GameMessages.Show("Scouts: the enemy gathers for a big raid tomorrow night", MessageKind.Warning);
        }

        // ---------- Power ----------

        /// <summary>The power bonus of the supplies (0..max), a saturating curve like the gate defense.</summary>
        public float SupplyBonus(float points)
        {
            if (points <= 0f) return 0f;
            return Cfg.maxAssaultPowerBonus * points / (points + Cfg.assaultHalfPoints);
        }

        /// <summary>Total multiplier of the soldiers' power: supplies and the commander.</summary>
        public float ForceMultiplier(float supplyPoints, bool commanderFit)
        {
            return (1f + SupplyBonus(supplyPoints)) * (1f + (commanderFit ? Cfg.assaultCommanderBonus : 0f));
        }

        /// <summary>True when the leader may command (stamina and hunger are fine).</summary>
        public bool CommanderFit(CharacterAgent leader)
        {
            return leader != null && VitalsManager.Instance != null && VitalsManager.Instance.CommandIssue(leader) == null;
        }

        // ---------- The final assault ----------

        /// <summary>Sends the soldiers over the bridge. The supplies are already taken from the storage.</summary>
        public void LaunchAssault(CharacterAgent leader, int sent, float supplyPoints)
        {
            if (State.result != GameResult.None) return;

            sent = Mathf.Min(sent, State.FreeSoldiers);
            if (sent <= 0)
            {
                GameMessages.Show("There were no free soldiers to send.", MessageKind.Warning);
                return;
            }

            bool fit = CommanderFit(leader);
            if (fit) VitalsManager.Instance.PayCommand(leader);

            float power = WarRules.SoldierPower(Cfg, State) * ForceMultiplier(supplyPoints, fit);
            int defenders = EnemyDefenders;

            State.assaultsLaunched++;

            Debug.Log($"[War] Assault: {sent} soldiers (power {power:0.##}, supplies {supplyPoints:0}, commander {(fit ? "yes" : "no")}) " +
                      $"vs {defenders} defenders (power {EnemyPower:0.##})");

            if (defenders <= 0)
            {
                Victory($"The enemy village had no defenders left. {sent} soldiers marched in.");
                return;
            }

            BattleResult r = CombatResolver.Fight(sent, defenders, power, EnemyPower,
                                                  Cfg.killRate, Cfg.battleRandomness);

            State.population.soldiers = Mathf.Max(0, State.population.soldiers - r.AttackerLosses);
            State.soldiersLost += r.AttackerLosses;
            State.enemyVillageLosses += r.DefenderLosses;

            Debug.Log($"[War] Result: {r.rounds} rounds, our losses {r.AttackerLosses}, enemy losses {r.DefenderLosses}, " +
                      $"left {r.attackersLeft} vs {r.defendersLeft}");

            bool won = r.defendersLeft <= 0 && r.attackersLeft > 0;

            if (won)
            {
                Victory($"{r.attackersLeft} of {sent} soldiers survived and the enemy village fell after {r.rounds} rounds. " +
                        $"We lost {r.AttackerLosses}, the enemy lost {r.DefenderLosses}.");
            }
            else
            {
                GameMessages.Show($"The assault failed! We lost {r.AttackerLosses} of {sent} soldiers, the enemy lost {r.DefenderLosses} " +
                                  $"({EnemyDefenders} defenders remain). {r.attackersLeft} soldiers retreated.",
                                  MessageKind.Warning);
            }
        }

        // ---------- The end of the game ----------

        void Update()
        {
            if (State == null || State.result != GameResult.None) return;

            // never in the middle of the night (the raid report must be seen first)
            if (State.phase == Phase.Night || NightSequence.Blocking) return;

            if (State.population.Total <= Cfg.defeatPopulation)
            {
                Defeat($"Only {State.population.Total} people are left. The village has fallen.");
                return;
            }

            if (Cfg.defeatRaidsLost > 0 && State.raidsLost >= Cfg.defeatRaidsLost)
                Defeat($"The raiders broke through {State.raidsLost} times. The village could not stand any longer.");
        }

        public void Victory(string text)
        {
            End(GameResult.Victory, text);
        }

        public void Defeat(string text)
        {
            End(GameResult.Defeat, text);
        }

        void End(GameResult result, string text)
        {
            if (State.result != GameResult.None) return;

            State.result = result;
            State.resultDay = State.day;
            State.resultText = text;

            Debug.Log($"[War] GAME OVER: {result} on day {State.day}. {text}");

            // the world stops, the end window (unscaled) takes over
            Time.timeScale = 0f;

            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();
            if (TransferWindow.Instance != null) TransferWindow.Instance.Close();
        }
    }
}