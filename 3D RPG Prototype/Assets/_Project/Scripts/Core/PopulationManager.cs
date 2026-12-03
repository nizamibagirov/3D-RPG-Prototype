using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Moves people between civilians and conscripts (only in the morning).</summary>
    [RequireComponent(typeof(GameManager))]
    public class PopulationManager : MonoBehaviour
    {
        GameManager game;

        PopulationState Pop => game.State.population;

        private void Awake()
        {
            game = GetComponent<GameManager>();
        }

        /// <summary>Conscripts can only be changed in the morning (the planning phase).</summary>
        public bool CanChangeConscripts => game.State != null && game.State.phase == Phase.Morning;

        /// <summary>Civilians and conscripts together (soldiers are not part of the slider).</summary>
        public int MaxConscripts => Pop.civilians + Pop.conscripts;

        /// <summary>Sets the number of conscripts; the rest of the draftable people stay civilians.</summary>
        public bool SetConscripts(int target)
        {
            if (!CanChangeConscripts) return false;

            int draftable = MaxConscripts;
            target = Mathf.Clamp(target, 0, draftable);

            Pop.conscripts = target;
            Pop.civilians = draftable - target;
            return true;
        }
    }
}
