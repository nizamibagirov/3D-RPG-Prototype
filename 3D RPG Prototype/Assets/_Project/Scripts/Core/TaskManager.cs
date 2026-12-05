using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Generates the daily tasks and tracks their progress.</summary>
    [RequireComponent(typeof(GameManager))]
    public class TaskManager : MonoBehaviour
    {
        GameManager game;
        BuildingManager buildings;

        GameState State => game.State;

        private void Start()
        {
            game = GetComponent<GameManager>();
            if (game.State == null || game.Tasks == null)
            {
                Debug.LogError("TaskManager: GameState or Task Database is missing.");
                enabled = false;
                return;
            }

            GameEvents.OnPhaseChanged += OnPhaseChanged;
            State.storage.Changed += Refresh;   //note: must be re-subscribed after SetState (loading, later)

            // DayCycleManager may have entered Morning before we subscribed.
            // GenerateDailyTasks is safe to call twice (see the tasksDay guard).
            if (State.phase == Phase.Morning) GenerateDailyTasks();
        }

        private void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            if (game != null && game.State != null) game.State.storage.Changed -= Refresh; 
        }

        void OnPhaseChanged(Phase phase)
        {
            if (phase == Phase.Morning) GenerateDailyTasks();
        }

        // ---------- Generation ----------

        public void GenerateDailyTasks()
        {
            GameState state = State;
            if (state.tasksDay == state.day) return;       // already generated for this day

            state.tasksDay = state.day;
            state.dailyTasks.Clear();

            BalanceConfig cfg = game.Config;
            float budget = state.characters.Count * cfg.workPointsPerCharacter * cfg.dailyWorkloadFraction;

            // candidates: daily tasks that are available and have valid objectives
            var pool = new List<TaskData>();
            foreach (TaskData task in game.Tasks.All)
            {
                if (task != null && task.scope == TaskScope.Daily
                    && IsAvailable(task) && HasValidObjectives(task))
                    pool.Add(task);
            }

            // pick weighted random tasks while they still fit into the budget
            float used = 0f;
            while (pool.Count > 0)
            {
                List<TaskData> fitting = pool.FindAll(t => used + t.workload <= budget);
                if (fitting.Count == 0) break;

                TaskData picked = PickWeighted(fitting);
                pool.Remove(picked);
                used += picked.workload;
                AddTask(picked);
            }

            // always give at least one task (the cheapest), even with a tiny budget
            if (state.dailyTasks.Count == 0 && pool.Count > 0)
            {
                pool.Sort((a, b) => a.workload.CompareTo(b.workload));
                used += pool[0].workload;
                AddTask(pool[0]);
            }

            Debug.Log($"[Tasks] Day {state.day}: {state.dailyTasks.Count} tasks, workload {used}/{budget:0.#}");
            GameMessages.Show($"Day {state.day}: {state.dailyTasks.Count} tasks assigned");
        }

        void AddTask(TaskData data)
        {
            TaskProgress progress = CreateProgress(data);
            State.dailyTasks.Add(progress);

            Debug.Log($"[Tasks]   - {data.title}: " +
                      TaskEvaluator.Describe(progress.objectives[progress.objectiveIndex], game.Items));
        }

        /// <summary>Availability gate. New cases are added together with the systems they need.</summary>
        bool IsAvailable(TaskData task)
        {
            switch (task.availability)
            {
                case TaskAvailability.Always:
                    return true;

                case TaskAvailability.HasBrokenBuilding:
                    return State.CountBroken() > 0;

                case TaskAvailability.HasConscripts:
                    return State.population.conscripts > 0;

                case TaskAvailability.HasUnrest:
                    return State.unrest >= game.Config.calmTaskThreshold;

                case TaskAvailability.HasDeserters:
                    return State.deserters > 0;

                case TaskAvailability.HasFreeHousing:
                    return buildings != null && buildings.FreeHousing > 0;

                default:
                    return false;
            }
        }

        static bool HasValidObjectives(TaskData task)
        {
            if (task.objectives == null || task.objectives.Count == 0) return false;

            foreach (ObjectiveTemplate template in task.objectives)
            {
                // only storage objectives need an item; other types ignore the item fields
                if (template.type != ObjectiveType.StorageGain) continue;

                if (template.itemSource == ItemSource.Fixed && template.item == null) return false;

                if (template.itemSource == ItemSource.Scarcest)
                {
                    if (template.candidates == null || template.candidates.Count == 0) return false;
                    foreach (ItemData candidate in template.candidates)
                        if (candidate == null) return false;
                }
            }
            return true;
        }

        static TaskData PickWeighted(List<TaskData> list)
        {
            float total = 0f;
            foreach (TaskData t in list) total += t.weight;

            float roll = Random.value * total;
            foreach (TaskData t in list)
            {
                roll -= t.weight;
                if (roll <= 0f) return t;
            }
            return list[list.Count - 1];        // floating point safety
        }

        /// <summary>Turns the templates into resolved progress (for example "scarcest" becomes a concrete item).</summary>
        TaskProgress CreateProgress(TaskData data)
        {
            var progress = new TaskProgress { taskId = data.id };

            foreach (ObjectiveTemplate template in data.objectives)
                progress.objectives.Add(Resolve(template));

            // the first step is active from the start
            TaskEvaluator.Activate(State, progress.objectives[0]);
            return progress;
        }

        ObjectiveProgress Resolve(ObjectiveTemplate template)
        {
            // objectives without an item: the amount is limited by what actually exists right now
            int cap = -1;
            switch (template.type)
            {
                case ObjectiveType.RepairBuildings:
                    cap = State.CountBroken();
                    break;
                case ObjectiveType.TrainSoldiers:
                    cap = State.population.conscripts;
                    break;
                case ObjectiveType.CalmUnrest:
                    cap = Mathf.RoundToInt(State.unrest);
                    break;
                case ObjectiveType.ReturnDeserters:
                    cap = State.deserters;
                    break;
                case ObjectiveType.GainSettlers:
                    cap = buildings != null ? buildings.FreeHousing : 0;
                    break;
            }

            if (cap >= 0)
            {
                return new ObjectiveProgress
                {
                    type = template.type,
                    itemId = "",
                    amount = Mathf.Clamp(template.amount, 1, Mathf.Max(1, cap))
                };
            }

            ItemData item = template.itemSource == ItemSource.Scarcest
                ? FindScarcest(template.candidates)
                : template.item;

            return new ObjectiveProgress
            {
                type = template.type,
                itemId = item.id,
                amount = template.amount
            };
        }

        /// <summary>The candidate with the lowest stock relative to its desired stock (ties are random).</summary>
        ItemData FindScarcest(List<ItemData> candidates)
        {
            float lowest = float.MaxValue;
            var best = new List<ItemData>();

            foreach (ItemData candidate in candidates)
            {
                float ratio = (float)State.storage.CountOf(candidate.id) / Mathf.Max(1, candidate.desiredStock);

                if (ratio < lowest - 0.0001f)
                {
                    lowest = ratio;
                    best.Clear();
                    best.Add(candidate);
                }
                else if (Mathf.Abs(ratio - lowest) <= 0.0001f)
                {
                    best.Add(candidate);
                }
            }

            return best[Random.Range(0, best.Count)];
        }

        // ---------- Progress ----------

        /// <summary>Advances every unfinished task whose active step is satisfied.</summary>
        void Refresh()
        {
            // tasks are closed after the evening check: night production or eating must not complete them
            if (State.phase != Phase.Morning && State.phase != Phase.Day) return;

            foreach (TaskProgress progress in State.dailyTasks)
            {
                // advance through the chain while the active step is satisfied
                while (!progress.completed)
                {
                    ObjectiveProgress active = progress.objectives[progress.objectiveIndex];
                    if (!TaskEvaluator.IsSatisfied(State, active)) break;

                    progress.objectiveIndex++;

                    TaskData data = game.Tasks.Get(progress.taskId);
                    string title = data != null ? data.title : progress.taskId;

                    if (progress.objectiveIndex >= progress.objectives.Count)
                    {
                        progress.completed = true;
                        Debug.Log($"[Tasks] Completed: {title}");
                        GameMessages.Show($"Task completed: {title}", MessageKind.Success);
                    }
                    else
                    {
                        // the next step starts counting from the current situation
                        ObjectiveProgress next = progress.objectives[progress.objectiveIndex];
                        TaskEvaluator.Activate(State, next);
                        GameMessages.Show($"{title}: next step - {TaskEvaluator.Describe(next, game.Items)}");
                    }
                }
            }
        }
    }
}
