using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The saved progress of the bridge reconstruction.</summary>
    [System.Serializable]
    public class BridgeState
    {
        public int stage;           // finished stages (0 = nothing built yet)
        public float progress;      // work done in the current stage
        public bool paid;           // the materials of the current stage are already paid
        public bool built;          // the bridge is complete: the way to the enemy village is open
    }
}
