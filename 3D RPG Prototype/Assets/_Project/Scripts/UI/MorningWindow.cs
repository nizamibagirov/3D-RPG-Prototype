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

        const float Width = 580f;

        bool isOpen;
        GUIStyle richStyle;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            GameEvents.OnPhaseChanged += OnPhaseChanged;

            // the first morning of the game may already have started
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (state != null && state.phase == Phase.Morning) Open();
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
        }

        void OnGUI()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            GameState state = gm.State;
            BalanceConfig cfg = gm.Config;

            GUI.depth = -5;

            if (!isOpen)
            {
                // a small button to bring the report back while the morning waits
                if (state.phase == Phase.Morning && !NightSequence.Blocking)
                {
                    if (GUI.Button(new Rect((Screen.width - 150f) * 0.5f, 8f, 150f, 26f), "Morning report")) isOpen = true;
                }
                return;
            }

            if (richStyle == null)
                richStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

            float height = 400f + state.dailyTasks.Count * 22f;
            var rect = new Rect((Screen.width - Width) * 0.5f, Mathf.Max(10f, (Screen.height - height) * 0.5f), Width, height);

            GUILayout.BeginArea(rect, GUI.skin.box);

            GUILayout.Label($"<b>Day {state.day} - Morning</b>", richStyle);
            GUILayout.Space(4);

            // last night
            NightManager night = gm.GetComponent<NightManager>();
            NightReport last = night != null ? night.LastReport : null;
            if (last != null && state.day > 1)
            {
                if (!last.raid)
                    GUILayout.Label("Last night: <color=#7CFC7C>a quiet night</color>", richStyle);
                else if (last.breached)
                    GUILayout.Label($"Last night: <color=#FF6666>{last.enemies} raiders broke through</color>, soldiers lost {last.soldiersLost}", richStyle);
                else
                    GUILayout.Label($"Last night: <color=#7CFC7C>{last.enemies} raiders repelled</color>, soldiers lost {last.soldiersLost}", richStyle);
            }

            // people
            UnrestManager unrest = gm.GetComponent<UnrestManager>();
            int crowd = unrest != null ? unrest.Crowd : 0;
            PopulationState p = state.population;
            GUILayout.Label($"People: villagers <b>{p.civilians}</b> (crowd {crowd}), conscripts <b>{p.conscripts}</b>, " +
                            $"soldiers <b>{p.soldiers}</b> (at the gates {state.TotalGarrison}, free {state.FreeSoldiers})", richStyle);
            GUILayout.Label($"Prosperity <b>{state.prosperity:0}</b>/100    Unrest <b>{state.unrest:0}</b>/100    " +
                            $"Deserters <b>{state.deserters}</b>", richStyle);

            // food
            if (cfg.foodItem != null)
            {
                int food = state.storage.CountOf(cfg.foodItem.id);
                float need = p.Total * cfg.foodPerPersonPerDay;
                float days = need > 0f ? food / need : 99f;
                string color = days < 2f ? "#FF6666" : "#FFFFFF";
                GUILayout.Label($"Food <color={color}><b>{food}</b> ({days:0.#} day(s) of meals)</color>", richStyle);
            }

            // gold
            MilitaryManager military = gm.GetComponent<MilitaryManager>();
            if (military != null)
            {
                int wage = military.DailyWage;
                string color = wage > 0 && military.Gold < wage ? "#FF6666" : "#FFFFFF";
                GUILayout.Label($"Gold <color={color}><b>{military.Gold}</b></color>    Soldier wages <b>{wage}</b> gold/day", richStyle);
            }

            BuildingManager buildings = gm.GetComponent<BuildingManager>();
            if (buildings != null && buildings.BrokenCount > 0)
                GUILayout.Label($"<color=#FFAA55>Broken buildings: {buildings.BrokenCount}</color>", richStyle);

            GUILayout.Label($"Raid chance tonight: <b>{state.tonightRaidChance:P0}</b>", richStyle);

            // the bridge and the enemy village
            if (BridgeBuilding.Instance != null)
            {
                BridgeBuilding bridge = BridgeBuilding.Instance;
                GUILayout.Label(state.bridge.built
                    ? "Bridge: <color=#7CFC7C>rebuilt, the way to the enemy village is open</color>"
                    : $"Bridge: <b>{state.bridge.stage}/{bridge.StageCount}</b> stages finished", richStyle);
            }

            if (state.bridge.built && WarManager.Instance != null)
                GUILayout.Label($"Enemy village: about <b>{WarManager.Instance.EnemyDefenders}</b> defenders. " +
                                "The war room can launch the final assault.", richStyle);

            // tasks
            GUILayout.Space(6);
            GUILayout.Label("<b>Today's tasks</b>", richStyle);
            foreach (TaskProgress progress in state.dailyTasks)
            {
                TaskData data = gm.Tasks != null ? gm.Tasks.Get(progress.taskId) : null;
                string title = data != null ? data.title : progress.taskId;
                GUILayout.Label($"  {(progress.completed ? "[x]" : "[ ]")} {title}", richStyle);
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Start the day"))
            {
                isOpen = false;
                DayCycleManager cycle = gm.GetComponent<DayCycleManager>();
                if (cycle != null) cycle.NextPhase();
            }

            if (GUILayout.Button("Plan the day first (close)")) isOpen = false;

            GUILayout.EndArea();
        }
    }
}