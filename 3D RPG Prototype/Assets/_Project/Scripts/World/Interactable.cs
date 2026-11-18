using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary> The basis for everything that can be right-clicked </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string displayName = "Object";
        public float interactDistance = 2.5f;

        /// <summary> Create a job for this character. If there is no job, return null. </summary>
        public abstract IJob CreateJob(CharacterAgent agent);
    }
}
