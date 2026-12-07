using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>A deployed item. The count is a float because the items wear out partially.</summary>
    [System.Serializable]
    public class DeployedItem
    {
        public string itemId;
        public float count;
    }

    /// <summary>The saved data of one gate: its garrison and the deployed defense items.</summary>
    [System.Serializable]
    public class GateState
    {
        public string id;                   // "gate_a" / "gate_b" (stable key)
        public string name;                 // shown to the player
        public int garrison;                // soldiers standing at this gate
        public List<DeployedItem> deployed = new List<DeployedItem>();
    }
}
