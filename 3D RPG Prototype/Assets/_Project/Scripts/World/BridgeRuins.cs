using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The old broken bridge is visible only until the new foundation stands.</summary>
    public class BridgeRuins : MonoBehaviour
    {
        [Tooltip("The model of the broken bridge")]
        public GameObject ruins;
        [Tooltip("The model of the first stage: when it appears, the ruins are gone")]
        public GameObject foundation;

        void Start()
        {
            Refresh();
        }

        void LateUpdate()
        {
            Refresh();
        }

        void Refresh()
        {
            if (ruins == null || foundation == null) return;

            bool show = !foundation.activeSelf;
            if (ruins.activeSelf != show) ruins.SetActive(show);
        }
    }
}
