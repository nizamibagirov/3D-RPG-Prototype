using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{

    /// <summary>Temporary: task above the character and the item being carried (IMGUI). Will be removed when the actual UI is implemented.</summary>
    [RequireComponent(typeof(CharacterAgent))]
    public class AgentOverlay : MonoBehaviour
    {
        const float HeadHeight = 2.2f;

        CharacterAgent agent;
        CharacterActions actions;       // the model can stand a little away from the character (cutting a tree)
        Camera cam;
        AgentLabelView label;
        RectTransform labelRect;

        readonly StringBuilder text = new StringBuilder();
        float nextInventoryRefresh;

        void Awake()
        {
            agent = GetComponent<CharacterAgent>();
            actions = GetComponentInChildren<CharacterActions>();
            cam = Camera.main;
        }

        void Start()
        {
            HudRoot hud = HudRoot.Instance;
            if (hud == null || hud.agentLabelPrefab == null)
            {
                Debug.LogError("AgentOverlay: the HudRoot has no Agent Label Prefab.");
                enabled = false;
                return;
            }

            label = Instantiate(hud.agentLabelPrefab, hud.transform);
            label.transform.SetAsFirstSibling();            // the windows and the panels are drawn above the labels
            labelRect = (RectTransform)label.transform;
        }

        void OnDestroy()
        {
            if (label != null) Destroy(label.gameObject);
        }

        void LateUpdate()
        {
            if (label == null) return;
            if (cam == null) cam = Camera.main;

            Vector3 head = transform.position + Vector3.up * HeadHeight;
            if (actions != null) head += actions.Offset;
            Vector3 screen = cam != null ? cam.WorldToScreenPoint(head) : Vector3.back;
            bool visible = cam != null && screen.z > 0f && agent.Inventory != null;       // not behind the camera

            UIHelper.SetActive(label.gameObject, visible);
            if (!visible) return;

            labelRect.anchoredPosition = (Vector2)screen / HudRoot.Instance.Canvas.scaleFactor;

            bool selected = CharacterRoster.Instance != null && CharacterRoster.Instance.Selected == agent;

            // name and specialty (yellow when selected)
            string title = agent.CharacterSpecialty == Specialty.None
                ? agent.DisplayName
                : $"{agent.DisplayName} [{agent.CharacterSpecialty}]";
            UIHelper.SetText(label.title, title);
            label.title.color = selected ? Color.yellow : Color.white;

            // job progress and the current speed multiplier
            IJob job = agent.CurrentJob;
            UIHelper.SetActive(label.jobGroup, job != null);
            if (job != null)
            {
                UIHelper.SetText(label.jobLabel, $"{job.Name}  x{agent.SpeedFor(job.Kind):0.##}");
                label.progress.value = job.Progress;
            }

            // inventory contents (selected character only, a few times per second)
            if (!selected)
            {
                UIHelper.SetActive(label.inventory.gameObject, false);
                return;
            }

            if (Time.unscaledTime < nextInventoryRefresh) return;
            nextInventoryRefresh = Time.unscaledTime + 0.2f;

            text.Clear();
            Inventory inv = agent.Inventory;
            for (int i = 0; i < inv.Size; i++)
            {
                ItemStack stack = inv.Get(i);
                if (stack.IsEmpty) continue;

                ItemData item = GameManager.Instance.Items.Get(stack.itemId);
                string name = item != null ? item.displayName : stack.itemId;
                text.AppendLine($"{name} x{stack.count}");
            }

            UIHelper.SetOptional(label.inventory, text.ToString().TrimEnd());
        }
    }
}
