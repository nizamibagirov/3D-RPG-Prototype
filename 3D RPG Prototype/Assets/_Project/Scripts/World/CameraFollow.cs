using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Smoothly follows the selected character. Camera rotation is set in the scene.</summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] CharacterRoster roster;
        [SerializeField] Vector3 offset = new Vector3(0f, 14f, -10f);
        [SerializeField] float smoothTime = 0.25f;

        [Header("Aerial view (the night")]
        [Tooltip("An empty object above the village. Its position and rotation are the aerial camera")]
        [SerializeField] Transform aerialView;
        [SerializeField] float aerialSmoothTime = 1.2f;
        [SerializeField] float aerialTurnSpeed = 2f;

        Transform target;
        Vector3 velocity;
        Quaternion followRotation;      // the rotation of the scene camera, restored after the aerial view
        bool aerial;

        void Start()
        {
            if (roster == null) roster = CharacterRoster.Instance;

            followRotation = transform.rotation;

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

        /// <summary>Switches between following the character and the aerial view.</summary>
        public void SetAerial(bool on)
        {
            if (on && aerialView == null)
            {
                Debug.LogWarning("CameraFollow: Aerial View is not assigned, the camera stays where it is.");
                aerial = false;
                return;
            }

            aerial = on;
        }

        // LateUpdate: runs after all movement of this frame, so the camera does not jitter
        private void LateUpdate()
        {
            // the unscaled time: the night animation must look the same at any game speed
            float dt = Time.unscaledDeltaTime;
            float turn = 1f - Mathf.Exp(-aerialTurnSpeed * dt);

            if (aerial && aerialView != null)
            {
                transform.position = Vector3.SmoothDamp(transform.position, aerialView.position, ref velocity,
                                                        aerialSmoothTime, Mathf.Infinity, dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, aerialView.rotation, turn);
                return;
            }

            if (target == null) return;

            Vector3 desired = target.position + offset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, followRotation, turn);
        }
    }
}
