using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>An item that can be deployed at a gate and how much defense it gives.</summary>
    [System.Serializable]
    public class DefenseItem
    {
        public ItemData item;
        [Min(0.1f)] public float defensePoints = 1f;                // points per unit
        [Range(0f, 1f)] public float wearPerRaid = 0.2f;            // share of the deployed units lost after a raid at this gate
    }
}
