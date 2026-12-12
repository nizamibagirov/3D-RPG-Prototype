using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>A supply the army takes to the final assault (cannons, iron, food...). Taken from the storage.</summary>
    [System.Serializable]
    public class AssaultItem
    {
        public ItemData item;
        [Min(0.1f)] public float powerPoints = 1f;          // points per unit
    }
}
