using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Lists all task assets and finds them by id (the state stores ids only).</summary>
    [CreateAssetMenu(fileName = "TaskDatabase", menuName = "Game/TaskDatabase")]
    public class TaskDatabase : ScriptableObject
    {
        [SerializeField] List<TaskData> tasks = new List<TaskData>();

        Dictionary<string, TaskData> byId;

        public IReadOnlyList<TaskData> All => tasks;

        public TaskData Get(string id)
        {
            if (byId == null) Build();

            byId.TryGetValue(id ?? "", out TaskData task);
            return task;
        }

        void Build()
        {
            byId = new Dictionary<string, TaskData>();

            foreach (TaskData task in tasks)
            {
                if (task == null) continue;

                if (byId.ContainsKey(task.id))
                    Debug.LogWarning($"TaskDatabase: duplicate task id '{task.id}'", this);
                else
                    byId.Add(task.id, task);
            }
        }

        // rebuild the dictionary after edits in the Inspector
        void OnValidate() { byId = null; }
        void OnEnable() { byId = null; }
    }
}
