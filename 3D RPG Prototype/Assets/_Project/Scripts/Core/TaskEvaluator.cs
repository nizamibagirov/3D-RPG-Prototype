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

                case ObjectiveType.CalmUnrest:
                    return Mathf.Clamp(objective.baseline - Mathf.RoundToInt(state.unrest), 0, objective.amount);

                case ObjectiveType.ReturnDeserters:
                    return Mathf.Clamp(state.desertersReturned - objective.baseline, 0, objective.amount);

                case ObjectiveType.GainSettlers:
                    return Mathf.Clamp(state.settlersArrived - objective.baseline, 0, objective.amount);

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
                case ObjectiveType.CalmUnrest:
                    objective.baseline = Mathf.RoundToInt(state.unrest);
                    break;

                case ObjectiveType.ReturnDeserters:
                    objective.baseline = state.desertersReturned;
                    break;

                case ObjectiveType.GainSettlers:
                    objective.baseline = state.settlersArrived;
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

                case ObjectiveType.CalmUnrest:
                    return $"Lower the unrest by {objective.amount}";

                case ObjectiveType.ReturnDeserters:
                    return $"Bring back {objective.amount} deserter(s)";

                case ObjectiveType.GainSettlers:
                    return $"Settle {objective.amount} newcomers in the village";

                default:
                    return objective.type.ToString();
            }
        }
    }
}
