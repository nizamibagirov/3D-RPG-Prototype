using UnityEngine;
using _3DRPGPrototype;
using System.Text;

/// <summary>Logic of the task panel (the look is in the TaskPanel prefab).</summary>
public class TaskHUD : MonoBehaviour
{
    [SerializeField] InfoPanelView panelPrefab;

    GameManager game;
    BuildingManager buildings;
    MilitaryManager military;
    InfoPanelView view;

    readonly StringBuilder text = new StringBuilder();
    float nextRefresh;

    void Awake()
    {
        game = GetComponent<GameManager>();
        buildings = GetComponent<BuildingManager>();
        military = GetComponent<MilitaryManager>();
    }

    private void Start()
    {
        if (panelPrefab == null || HudRoot.Instance == null)
        {
            Debug.LogError("TaskHUD: the panel prefab is not assigned or there is no HudRoot in the scene.");
            enabled = false;
            return;
        }

        view = HudRoot.Instance.AddPanel(panelPrefab, HudSide.Right, 0);
    }

    void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.2f;

        if (game == null || game.State == null || game.Tasks == null) return;

        GameState state = game.State;
        text.Clear();

        text.AppendLine($"<b>Daily tasks (day {state.day})</b>");

        foreach (TaskProgress progress in state.dailyTasks)
        {
            TaskData data = game.Tasks.Get(progress.taskId);
            string title = data != null ? data.title : progress.taskId;
            string hint = data != null && data.recommendedSpecialty != Specialty.None
                ? $"  <color=#9a9eaa>(best: {data.recommendedSpecialty})</color>"
                : "";

            string mark = progress.completed ? "<color=#99ff99>[x]</color>" : "[ ]";
            text.AppendLine($"{mark} {title}{hint}");

            if (!progress.completed)
            {
                ObjectiveProgress active = progress.objectives[progress.objectiveIndex];
                int current = TaskEvaluator.GetProgress(state, active);

                text.AppendLine($"      <color=#9a9eaa>step {progress.objectiveIndex + 1}/{progress.objectives.Count}: " +
                                $"{TaskEvaluator.Describe(active, game.Items)} ({current}/{active.amount})</color>");
            }
        }

        text.AppendLine();
        text.AppendLine($"Prosperity: {state.prosperity:0.#} / 100");
        text.AppendLine($"Unrest: {state.unrest:0.#} / 100  |  Deserters: {state.deserters}");

        if (military != null)
            text.AppendLine($"Gold: {military.Gold}  |  Soldier wages: {military.DailyWage}/day");

        if (state.raidEnemies > 0)
            text.AppendLine($"<color=#ff8866>RAID: {state.raidEnemies} enemies vs {state.population.soldiers} soldiers</color>");
        else
            text.AppendLine($"Raid chance tonight: {state.tonightRaidChance:P0}");

        text.AppendLine($"Raids repelled: {state.raidsRepelled}  |  lost: {state.raidsLost}  |  soldiers lost: {state.soldiersLost}");
        text.AppendLine($"Soldiers: {state.population.soldiers}  |  at gates: {state.TotalGarrison}  |  free: {state.FreeSoldiers}");

        if (GateManager.Instance != null)
        {
            foreach (GateState gate in state.gates)
            {
                float points = GateManager.Instance.DefensePoints(gate);
                text.AppendLine($"{gate.name}: garrison {gate.garrison}, defense {points:0} (enemy -{GateManager.Instance.ReductionFor(points):P0})");
            }
        }

        if (buildings != null && buildings.HouseCount > 0)
        {
            text.AppendLine($"Housing: {state.population.Total} people / {buildings.HousingCapacity} places" +
                            $"  (broken buildings: {buildings.BrokenCount})");
        }

        view.info.text = text.ToString().TrimEnd();
    }
}