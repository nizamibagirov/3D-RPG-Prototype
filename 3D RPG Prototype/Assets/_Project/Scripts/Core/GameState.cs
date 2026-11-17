using UnityEngine;

namespace _3DRPGPrototype
{
    public enum ResourceType
    {
        Food,
        Wood,
        Iron,
        Gold,
        Soil
    }

    [System.Serializable]
    public class PopulationState
    {
        public int civilians;
        public int soldiers;
        public int Total => civilians + soldiers;
    }

    [System.Serializable]
    public class ResourceStock
    {
        [UnityEngine.SerializeField]
        int[] amounts = new int[System.Enum.GetValues(typeof(ResourceType)).Length];

        public int Get(ResourceType type)
        {
            return amounts[(int)type];
        }

        public void Add(ResourceType type, int amount)
        {
            amounts[(int)type] = Mathf.Max(0, amounts[(int)type] + amount);
        }

        public bool TryRemove(ResourceType type, int amount)
        {
            if (amounts[(int)type] < amount)
                return false;   //Havent enough

            amounts[(int)type] -= amount;
            return true;        //Subtracted
        }
    }

    [System.Serializable]
    public class GameState
    {
        public int day = 1;
        public Phase phase = Phase.Morning;
        public float phaseElapsed;          //how much second passed from start of phase
        public PopulationState population = new PopulationState();
        public ResourceStock storage = new ResourceStock();
        public float tonightRaidChance;
    }
}
