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

        /// <summary>
        /// Text shown near the cursor while the mouse is over this object (rich text is allowed).
        /// viewer is the selected character (can be null).
        /// </summary>
        public virtual string GetHoverText(CharacterAgent viewer)
        {
            return displayName;
        }
    }
}
