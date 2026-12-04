using UnityEngine;

namespace _3DRPGPrototype
{

    public class TaskEvaluator
    {
        /// <summary>Current progress of an objective, clamped to [0, amount].</summary>
        public static int GetProgress(GameState state, ObjectiveProgress objective)
        {
            switch (objective.type)
            {
                case ObjectiveType.StorageGain:
                    int gain = state.storage.CountOf(objective.itemId) - objective.baseline;
                    return Mathf.Clamp(gain, 0, objective.amount);

                case ObjectiveType.RepairBuildings:
                    int repaired = state.buildingsRepaired - objective.baseline;
                    return Mathf.Clamp(repaired, 0, objective.amount);

                case ObjectiveType.TrainSoldiers:
                    int trained = state.soldiersTrained - objective.baseline;
                    return Mathf.Clamp(trained, 0, objective.amount);

                default:
                    return 0;
            }
        }

        public static bool IsSatisfied(GameState state, ObjectiveProgress objective)
        {
            return GetProgress(state, objective) >= objective.amount;
        }

        /// <summary>Called when a step becomes active: remembers the starting situation.</summary>
        public static void Activate(GameState state, ObjectiveProgress objective)
        {
            switch (objective.type)
            {
                case ObjectiveType.StorageGain:
                    objective.baseline = state.storage.CountOf(objective.itemId);
                    break;

                case ObjectiveType.RepairBuildings:
                    objective.baseline = state.buildingsRepaired;
                    break;

                case ObjectiveType.TrainSoldiers:
                    objective.baseline = state.soldiersTrained;
                    break;
            }
        }

        public static string Describe(ObjectiveProgress objective, ItemDatabase items)
        {
            switch (objective.type)
            {
                case ObjectiveType.StorageGain:
                    ItemData item = items.Get(objective.itemId);
                    string itemName = item != null ? item.displayName : objective.itemId;
                    return $"Add {objective.amount} {itemName} to the storage";

                case ObjectiveType.RepairBuildings:
                    return $"Repair {objective.amount} damaged building(s)";

                case ObjectiveType.TrainSoldiers:
                    return $"Train {objective.amount} conscript(s) into soldiers";

                default:
                    return objective.type.ToString();
            }
        }
    }
}
