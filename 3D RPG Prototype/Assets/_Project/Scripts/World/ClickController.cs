using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace _3DRPGPrototype
{

    /// <summary>Reads mouse/keyboard input and sends commands to the selected character.</summary>
    public class ClickController : MonoBehaviour
    {
        [SerializeField] CharacterRoster roster;

        Camera cam;
        InputAction pointAction;
        InputAction moveAction;
        InputAction interactAction;
        InputAction inventoryAction;

        // Is the pointer over UI? Calculated once per frame in Update, because
        // EventSystem.IsPointerOverGameObject() must not be called inside input callbacks.
        bool pointerOverUI;

        /// <summary>The interactable under the mouse (null when over UI or over nothing).</summary>
        public Interactable Hovered { get; private set; }

        public Vector2 PointerPosition => pointAction.ReadValue<Vector2>();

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

        // finds what is under the mouse every frame (used by the hover tooltip)
        void Update()
        {
            pointerOverUI = CheckPointerOverUI();

            Hovered = null;
            if (cam == null || pointerOverUI) return;

            if (TryRaycast(out RaycastHit hit))
                Hovered = hit.collider.GetComponentInParent<Interactable>();
        }

        CharacterAgent Selected => roster != null ? roster.Selected : null;

        void OnMove(InputAction.CallbackContext ctx)
        {
            if (Selected == null || pointerOverUI) return;

            if (TryRaycast(out RaycastHit hit))
                Selected.MoveTo(hit.point);
        }

        void OnInteract(InputAction.CallbackContext ctx)
        {
            Debug.Log($"[Click] right click: selected={(Selected != null ? Selected.DisplayName : "none")}, " +
                      $"overUI={pointerOverUI} (order window={OrderWindow.PointerOver}, crisis window={CrisisWindow.PointerOver})");

            if (Selected == null || pointerOverUI) return;

            if (TryRaycast(out RaycastHit hit))
            {
                Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
                Debug.Log($"[Click] hit '{hit.collider.name}', interactable = {(interactable != null ? interactable.displayName : "none")}");

                if (interactable != null)
                    Selected.Interact(interactable);
            }
            else
            {
                Debug.Log("[Click] the ray hit nothing");
            }
        }

        void OnInventory(InputAction.CallbackContext ctx)
        {
            if (Selected == null || TransferWindow.Instance == null) return;
            TransferWindow.Instance.ToggleCharacter(Selected);
        }

        // only call this from Update, never from an input callback
        bool CheckPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()
                || OrderWindow.PointerOver
                || CrisisWindow.PointerOver;
        }

        bool TryRaycast(out RaycastHit hit)
        {
            Vector2 screenPos = pointAction.ReadValue<Vector2>();
            Ray ray = cam.ScreenPointToRay(screenPos);
            return Physics.Raycast(ray, out hit, 200f);
        }
    }
}
