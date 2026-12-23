using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Follows the selected character. Mouse wheel zooms (closest = the scene camera as placed, farthest = a high,
    /// steep view of the village), A / D orbit around the character.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] CharacterRoster roster;
        [SerializeField] Vector3 offset = new Vector3(0f, 14f, -10f);
        [SerializeField] float smoothTime = 0.25f;

        [Header("Zoom (mouse wheel)")]
        [Tooltip("How many times farther than the normal distance the camera goes at the farthest zoom")]
        [SerializeField, Min(1f)] float maxZoomMultiplier = 4f;
        [Tooltip("Extra downward tilt (degrees) at the farthest zoom: the far view looks more from above")]
        [SerializeField, Range(0f, 40f)] float farPitchDelta = 25f;
        [Tooltip("Share of the whole zoom range per wheel notch")]
        [SerializeField, Range(0.02f, 0.5f)] float zoomStep = 0.1f;
        [SerializeField] float zoomSmoothSpeed = 8f;

        [Header("Rotation (A / D)")]
        [Tooltip("Degrees per second while A or D is held")]
        [SerializeField] float rotateSpeed = 90f;
        [SerializeField] float rotateSmoothSpeed = 10f;

        [Header("Aerial view (the night")]
        [Tooltip("An empty object above the village. Its position and rotation are the aerial camera")]
        [SerializeField] Transform aerialView;
        [SerializeField] float aerialSmoothTime = 1.2f;
        [SerializeField] float aerialTurnSpeed = 2f;

        Transform target;
        Vector3 velocity;
        Quaternion followRotation;      // the rotation of the scene camera = the closest zoom, restored after the aerial view
        bool aerial;
        bool returningFromAerial;       // the rotation turns smoothly back after the aerial view

        float zoomTarget, zoomCurrent;  // 0 = closest, 1 = farthest
        float yawTarget, yawCurrent;    // degrees around the character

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

            if (aerial && !on) returningFromAerial = true;
            aerial = on;
        }

        // ---------- Input ----------
        void ReadInput(float dt)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float direction = 0f;
                if (keyboard.dKey.isPressed) direction += 1f;
                if (keyboard.aKey.isPressed) direction -= 1f;
                yawTarget += direction * rotateSpeed * dt;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

                // wheel up = closer, wheel down = farther
                if (Mathf.Abs(scroll) > 0.01f && !overUi)
                    zoomTarget = Mathf.Clamp01(zoomTarget - Mathf.Sign(scroll) * zoomStep);
            }
        }

        // LateUpdate: runs after all movement of this frame, so the camera does not jitter
        private void LateUpdate()
        {
            // the unscaled time: the camera must feel the same at any game speed and during the night animation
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

            ReadInput(dt);

            zoomCurrent = Mathf.Lerp(zoomCurrent, zoomTarget, 1f - Mathf.Exp(-zoomSmoothSpeed * dt));
            yawCurrent = Mathf.Lerp(yawCurrent, yawTarget, 1f - Mathf.Exp(-rotateSmoothSpeed * dt));

            // the rig: turn around the character, and tilt more from above when zoomed out.
            // The same rotation moves the offset and turns the camera, so it keeps looking at the character.
            float pitchDelta = Mathf.Lerp(0f, farPitchDelta, zoomCurrent);
            Quaternion rig = Quaternion.Euler(0f, yawCurrent, 0f) * Quaternion.AngleAxis(pitchDelta, Vector3.right);
            float distance = Mathf.Lerp(1f, maxZoomMultiplier, zoomCurrent);

            Vector3 desiredPosition = target.position + rig * (offset * distance);
            Quaternion desiredRotation = rig * followRotation;

            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime, Mathf.Infinity, dt);

            if (returningFromAerial)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, turn);
                if (Quaternion.Angle(transform.rotation, desiredRotation) < 1f) returningFromAerial = false;
            }
            else
            {
                transform.rotation = desiredRotation;
            }
        }
    }
}