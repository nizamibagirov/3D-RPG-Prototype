using UnityEngine;
using UnityEngine.InputSystem;

namespace _3DRPGPrototype
{

    /// <summary>Reads mouse clicks and gives order to selected character</summary>
    public class ClickController : MonoBehaviour
    {
        [SerializeField] CharacterAgent selected;

        Camera cam;
        InputAction pointAction;
        InputAction moveAction;
        InputAction interactAction;

        void Awake()
        {
            cam = Camera.main;

            pointAction = new InputAction("Point", InputActionType.Value, "<Mouse>/position");
            moveAction = new InputAction("Move", InputActionType.Button, "<Mouse>/leftButton");
            interactAction = new InputAction("Interact", InputActionType.Button, "<Mouse>/rightButton");
        }

        void OnEnable()
        {
            pointAction.Enable();
            moveAction.Enable();
            interactAction.Enable();

            moveAction.performed += OnMove;
            interactAction.performed += OnInteract;
        }

        void OnDisable()
        {
            moveAction.performed -= OnMove;
            interactAction.performed -= OnInteract;

            pointAction.Disable();
            moveAction.Disable();
            interactAction.Disable();
        }

        void OnDestroy()
        {
            pointAction.Dispose();
            moveAction.Dispose();
            interactAction.Dispose();
        }

        void OnMove(InputAction.CallbackContext ctx)
        {
            if (selected == null) return;

            if (TryRaycast(out RaycastHit hit))
                selected.MoveTo(hit.point);
        }

        void OnInteract(InputAction.CallbackContext ctx)
        {
            if (selected == null) return;

            if (TryRaycast(out RaycastHit hit))
            {
                Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
                if (interactable != null)
                    selected.Interact(interactable);
            }
        }

        bool TryRaycast(out RaycastHit hit)
        {
            Vector2 screenPos = pointAction.ReadValue<Vector2>();
            Ray ray = cam.ScreenPointToRay(screenPos);
            return Physics.Raycast(ray, out hit, 200f);
        }
    }
}
