using UnityEngine;
using UnityEngine.EventSystems;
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
        InputAction inventoryAction;

        void Awake()
        {
            cam = Camera.main;

            pointAction = new InputAction("Point", InputActionType.Value, "<Mouse>/position");
            moveAction = new InputAction("Move", InputActionType.Button, "<Mouse>/leftButton");
            interactAction = new InputAction("Interact", InputActionType.Button, "<Mouse>/rightButton");
            inventoryAction = new InputAction("Inventory", InputActionType.Button, "<Keyboard>/e");
        }

        void OnEnable()
        {
            pointAction.Enable();
            moveAction.Enable();
            interactAction.Enable();
            inventoryAction.Enable();

            moveAction.performed += OnMove;
            interactAction.performed += OnInteract;
            inventoryAction.performed += OnInventory;
        }

        void OnDisable()
        {
            moveAction.performed -= OnMove;
            interactAction.performed -= OnInteract;
            inventoryAction.performed -= OnInventory;

            pointAction.Disable();
            moveAction.Disable();
            interactAction.Disable();
            inventoryAction.Disable();
        }

        void OnDestroy()
        {
            pointAction.Dispose();
            moveAction.Dispose();
            interactAction.Dispose();
            inventoryAction.Dispose();
        }

        void OnMove(InputAction.CallbackContext ctx)
        {
            if (selected == null || PointerOverUI()) return;

            if (TryRaycast(out RaycastHit hit))
                selected.MoveTo(hit.point);
        }

        void OnInteract(InputAction.CallbackContext ctx)
        {
            if (selected == null || PointerOverUI()) return;

            if (TryRaycast(out RaycastHit hit))
            {
                Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
                if (interactable != null)
                    selected.Interact(interactable);
            }
        }

        void OnInventory(InputAction.CallbackContext ctx)
        {
            if (selected == null || TransferWindow.Instance == null) return;
            TransferWindow.Instance.ToggleCharacter(selected);
        }

        bool PointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        bool TryRaycast(out RaycastHit hit)
        {
            Vector2 screenPos = pointAction.ReadValue<Vector2>();
            Ray ray = cam.ScreenPointToRay(screenPos);
            return Physics.Raycast(ray, out hit, 200f);
        }
    }
}
