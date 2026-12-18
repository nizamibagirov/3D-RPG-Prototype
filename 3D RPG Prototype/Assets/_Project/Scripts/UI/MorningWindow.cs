using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The morning report: a summary of the village at the start of the day.
    /// "Start the day" ends the morning, "Plan the day first" closes it (the morning waits, the draft can be changed).
    /// </summary>
    public class MorningWindow : MonoBehaviour
    {
        public static MorningWindow Instance { get; private set; }

        /// <summary>True while the window is open (the clicks in the world are ignored).</summary>
        public static bool PointerOver => Instance != null && Instance.isOpen;

        [SerializeField] MorningWindowView windowPrefab;

        MorningWindowView view;
        bool isOpen;
        float nextRefresh;
        readonly StringBuilder text = new StringBuilder();


        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            if (windowPrefab == null || HudRoot.Instance == null || HudRoot.Instance.modalContainer == null)
            {
                Debug.LogError("MorningWindow: the window prefab is not assigned or the HudRoot has no Modal Container.");
                enabled = false;
                return;
            }

            view = Instantiate(windowPrefab, HudRoot.Instance.modalContainer);
            view.startButton.onClick.AddListener(OnStartDay);
            view.planButton.onClick.AddListener(() => isOpen = false);
            view.reopenButton.onClick.AddListener(() => { isOpen = true; Refresh(); });

            GameEvents.OnPhaseChanged += OnPhaseChanged;

            // the first morning of the game may already have started
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (state != null && state.phase == Phase.Morning) Open();

            ApplyVisibility();
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            if (Instance == this) Instance = null;
        }

        void OnPhaseChanged(Phase phase)
        {
            if (phase == Phase.Morning) Open();
            else isOpen = false;
        }

        void Open()
        {
            isOpen = true;

            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();
            if (TransferWindow.Instance != null) TransferWindow.Instance.Close();

            if (view != null) Refresh();
        }

        void OnStartDay()
        {
            isOpen = false;

            DayCycleManager cycle = GameManager.Instance.GetComponent<DayCycleManager>();
            if (cycle != null) cycle.NextPhase();
        }

        void Update()
        {
            if (view == null) return;

            ApplyVisibility();

            if (isOpen && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.2f;
                Refresh();
            }
        }

        void ApplyVisibility()
        {
            GameManager gm = GameManager.Instance;
            bool morning = gm != null && gm.State != null && gm.State.phase == Phase.Morning;

            UIHelper.SetActive(view.modal, isOpen);

            // a small button brings the report back while the morning waits
            UIHelper.SetActive(view.reopenButton.gameObject, !isOpen && morning && !NightSequence.Blocking);
        }

        void Refresh()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            GameState state = gm.State;
            BalanceConfig cfg = gm.Config;

            UIHelper.SetText(view.title, $"<b>Day {state.day} - Morning</b>");

            text.Clear();

            // last night
            NightManager night = gm.GetComponent<NightManager>();
            NightReport last = night != null ? night.LastReport : null;
            if (last != null && state.day > 1)
            {
                if (!last.raid)
                    text.AppendLine("Last night: <color=#7CFC7C>a quiet night</color>");
                else if (last.breached)
                    text.AppendLine($"Last night: <color=#FF6666>{last.enemies} raiders broke through</color>, soldiers lost {last.soldiersLost}");
                else
                    text.AppendLine($"Last night: <color=#7CFC7C>{last.enemies} raiders repelled</color>, soldiers lost {last.soldiersLost}");
            }

            // people
            UnrestManager unrest = gm.GetComponent<UnrestManager>();
            int crowd = unrest != null ? unrest.Crowd : 0;
            PopulationState p = state.population;
            text.AppendLine($"People: villagers <b>{p.civilians}</b> (crowd {crowd}), conscripts <b>{p.conscripts}</b>, " +
                            $"soldiers <b>{p.soldiers}</b> (at the gates {state.TotalGarrison}, free {state.FreeSoldiers})");
            text.AppendLine($"Prosperity <b>{state.prosperity:0}</b>/100    Unrest <b>{state.unrest:0}</b>/100    " +
                            $"Deserters <b>{state.deserters}</b>");

            // food
            if (cfg.foodItem != null)
            {
                int food = state.storage.CountOf(cfg.foodItem.id);
                float need = p.Total * cfg.foodPerPersonPerDay;
                float days = need > 0f ? food / need : 99f;
                string color = days < 2f ? "#FF6666" : "#FFFFFF";
                text.AppendLine($"Food <color={color}><b>{food}</b> ({days:0.#} day(s) of meals)</color>");
            }

            // gold
            MilitaryManager military = gm.GetComponent<MilitaryManager>();
            if (military != null)
            {
                int wage = military.DailyWage;
                string color = wage > 0 && military.Gold < wage ? "#FF6666" : "#FFFFFF";
                text.AppendLine($"Gold <color={color}><b>{military.Gold}</b></color>    Soldier wages <b>{wage}</b> gold/day");
            }

            BuildingManager buildings = gm.GetComponent<BuildingManager>();
            if (buildings != null && buildings.BrokenCount > 0)
                text.AppendLine($"<color=#FFAA55>Broken buildings: {buildings.BrokenCount}</color>");

            text.AppendLine($"Raid chance tonight: <b>{state.tonightRaidChance:P0}</b>");

            // the bridge and the enemy village
            if (BridgeBuilding.Instance != null)
            {
                BridgeBuilding bridge = BridgeBuilding.Instance;
                text.AppendLine(state.bridge.built
                    ? "Bridge: <color=#7CFC7C>rebuilt, the way to the enemy village is open</color>"
                    : $"Bridge: <b>{state.bridge.stage}/{bridge.StageCount}</b> stages finished");
            }

            if (state.bridge.built && WarManager.Instance != null)
                text.AppendLine($"Enemy village: about <b>{WarManager.Instance.EnemyDefenders}</b> defenders. " +
                                "The war room can launch the final assault.");

            // tasks
            text.AppendLine();
            text.AppendLine("<b>Today's tasks</b>");
            foreach (TaskProgress progress in state.dailyTasks)
            {
                TaskData data = gm.Tasks != null ? gm.Tasks.Get(progress.taskId) : null;
                string title = data != null ? data.title : progress.taskId;
                text.AppendLine($"  {(progress.completed ? "[x]" : "[ ]")} {title}");
            }

            UIHelper.SetText(view.body, text.ToString().TrimEnd());
        }
    }
}