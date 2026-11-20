using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Smoothly follows the selected character. Camera rotation is set in the scene.</summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] CharacterRoster roster;
        [SerializeField] Vector3 offset = new Vector3(0f, 14f, -10f);
        [SerializeField] float smoothTime = 0.25f;

        Transform target;
        Vector3 velocity;

        void Start()
        {
            if (roster == null) roster = CharacterRoster.Instance;

            roster.SelectionChanged += OnSelectionChanged;
            if (roster.Selected != null) OnSelectionChanged(roster.Selected);
        }

        private void OnDestroy()
        {
            if (roster != null) roster.SelectionChanged -= OnSelectionChanged;
        }

        void OnSelectionChanged(CharacterAgent agent)
        {
            bool first = target == null;
            target = agent.transform;

            // first selection: snap, so the camera does not fly in from its editor position
            if (first) transform.position = target.position + offset;
        }

        // LateUpdate: runs after all movement of this frame, so the camera does not jitter
        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + offset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        }
    }
}
