using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>A crafting recipe (an asset): inputs are turned into one output item type.</summary>
    [CreateAssetMenu(fileName = "Recipe_", menuName = "Game/Recipe")]
    public class RecipeData : ScriptableObject
    {
        [Header("Output")]
        public ItemData output;
        [Min(1)] public int outputAmount = 1;

        [Header("Inputs (per one unit")]
        public ItemAmount[] inputs;

        [Header("Time")]
        [Tooltip("Seconds needed for one unit by a character with speed 1")]
        [Min(0.1f)] public float secondsPerUnit = 5f;
    }
}
