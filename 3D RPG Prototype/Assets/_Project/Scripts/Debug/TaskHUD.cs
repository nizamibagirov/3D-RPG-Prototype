using UnityEngine;
using _3DRPGPrototype;

/// <summary>Temporary IMGUI panel that lists today's tasks. Replaced by real UI later.</summary>
public class TaskHUD : MonoBehaviour
{
    GameManager game;
    BuildingManager buildings;

    void Awake()
    {
        game = GetComponent<GameManager>();
        buildings = GetComponent<BuildingManager>();
    }

    void OnGUI()
    {
        if (game == null || game.State == null || game.Tasks == null) return;

        GameState state = game.State;

        GUILayout.BeginArea(new Rect(Screen.width - 420, 10, 410, 380), GUI.skin.box);

        GUILayout.Label($"Daily tasks (day {state.day})");

        foreach (TaskProgress progress in state.dailyTasks)
        {
            TaskData data = game.Tasks.Get(progress.taskId);
            string title = data != null ? data.title : progress.taskId;
            string hint = data != null && data.recommendedSpecialty != Specialty.None
                ? $"  (best: {data.recommendedSpecialty})"
                : "";

            GUILayout.Label($"{(progress.completed ? "[x]" : "[ ]")} {title}{hint}");

            if (!progress.completed)
            {
                ObjectiveProgress active = progress.objectives[progress.objectiveIndex];
                int current = TaskEvaluator.GetProgress(state, active);

                GUILayout.Label($"      step {progress.objectiveIndex + 1}/{progress.objectives.Count}: " +
                                $"{TaskEvaluator.Describe(active, game.Items)} ({current}/{active.amount})");
            }
        }

        GUILayout.Space(8);
        GUILayout.Label($"Prosperity: {state.prosperity:0.#} / 100");
        GUILayout.Label($"Unrest: {state.unrest:0.#} / 100  |  Deserters: {state.deserters}");
        var military = game.GetComponent<MilitaryManager>();
        if (military != null)
            GUILayout.Label($"Gold: {military.Gold}  |  Soldier wages: {military.DailyWage}/day");
        if (state.raidEnemies > 0)
            GUILayout.Label($"RAID: {state.raidEnemies} enemies vs {state.population.soldiers} soldiers");
        else
            GUILayout.Label($"Raid chance tonight: {state.tonightRaidChance:P0}");

        GUILayout.Label($"Raids repelled: {state.raidsRepelled}  |  lost: {state.raidsLost}  |  soldiers lost: {state.soldiersLost}");

        if (buildings != null && buildings.HouseCount > 0)
        {
            GUILayout.Label($"Housing: {state.population.Total} people / {buildings.HousingCapacity} places" +
                            $"  (broken buildings: {buildings.BrokenCount})");
        }

        GUILayout.EndArea();
    }
}