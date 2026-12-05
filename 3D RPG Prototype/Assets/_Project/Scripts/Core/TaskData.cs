using System;
using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    public enum TaskScope { Daily, Personal, Night}

    /// <summary>When a task may be offered. New values are added together with the systems they need.</summary>
    public enum TaskAvailability { Always, HasBrokenBuilding, HasConscripts, HasUnrest, HasDeserters, HasFreeHousing }          // later: HasFreeHousing, ...

    public enum ObjectiveType { StorageGain, RepairBuildings, TrainSoldiers, CalmUnrest, ReturnDeserters, GainSettlers }        // later: PersuadeConscript, ...

    /// <summary>How the item of an objective is chosen when the task is generated.</summary>
    public enum ItemSource { Fixed, Scarcest }

    /// <summary>Template of one step. It becomes an ObjectiveProgress when the task is generated.</summary>
    [Serializable]
    public class ObjectiveTemplate
    {
        public ObjectiveType type = ObjectiveType.StorageGain;
        public ItemSource itemSource = ItemSource.Fixed;

        [Tooltip("Used when Item Source is Fixed")]
        public ItemData item;

        [Tooltip("Used when Item Source is Scarcest: the candidate with the lowest stock is chosen")]
        public List<ItemData> candidates = new List<ItemData>();

        [Min(1)] public int amount = 1;
    }

    /// <summary>Definition of a task (an asset). Runtime progress lives in GameState as TaskProgress.</summary>
    [CreateAssetMenu(fileName = "Task_", menuName = "Game/Task")]
    public class TaskData : ScriptableObject
    {
        [Tooltip("Saved in the game state. Do not change it after saves exist.")]
        public string id;
        public string title;
        [TextArea] public string description;

        public TaskScope scope = TaskScope.Daily;
        public TaskAvailability availability = TaskAvailability.Always;
        public Specialty recommendedSpecialty = Specialty.None; // a hint only, nothing is locked


        [Header("Generator")]
        [Min(1)] public int workload = 5;       // cost against the daily workload budget
        [Min(0.01f)] public float weight = 1f;  // higher = picked more often

        [Header("Objectives (completed in order")]
        public List<ObjectiveTemplate> objectives = new List<ObjectiveTemplate>();

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id)) id = name;
            if (string.IsNullOrEmpty(title)) title = name;
        }
    }
}
