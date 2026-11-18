using UnityEngine;

namespace _3DRPGPrototype
{

    /// <summary>Temporary: task above the character and the item being carried (IMGUI). Will be removed when the actual UI is implemented.</summary>
    [RequireComponent(typeof(CharacterAgent))]
    public class AgentOverlay : MonoBehaviour
    {
        CharacterAgent agent;
        Camera cam;

        void Awake()
        {
            agent = GetComponent<CharacterAgent>();
            cam = Camera.main;
        }

        void OnGUI()
        {
            if (cam == null || agent.Inventory == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.4f);
            if (screen.z < 0f) return;

            float x = screen.x - 50f;
            float y = Screen.height - screen.y;

            if (agent.CurrentJob != null)
            {
                GUI.Label(new Rect(x, y - 38f, 160f, 20f), agent.CurrentJob.Name);
                GUI.Box(new Rect(x, y - 16f, 100f, 12f), GUIContent.none);
                GUI.DrawTexture(new Rect(x + 1f, y - 15f, 98f * agent.CurrentJob.Progress, 10f),
                                Texture2D.whiteTexture);
            }

            // Content of inventory
            var inv = agent.Inventory;
            int line = 0;
            for (int i = 0; i < inv.Size; i++)
            {
                ItemStack stack = inv.Get(i);
                if (stack.IsEmpty) continue;

                ItemData item = GameManager.Instance.Items.Get(stack.itemId);
                string label = item != null ? item.displayName : stack.itemId;
                GUI.Label(new Rect(x, y + line * 18f, 180f, 20f), $"{label} x{stack.count}");
                line++;
            }
        }
    }
}
