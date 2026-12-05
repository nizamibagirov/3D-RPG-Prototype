using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Temporary IMGUI tooltip near the mouse for the hovered interactable. Replaced in the UI pass.</summary>
    public class HoverTooltip : MonoBehaviour
    {
        [SerializeField] ClickController click;

        GUIStyle style;

        void Awake()
        {
            if (click == null) click = FindAnyObjectByType<ClickController>();
        }

        void OnGUI()
        {
            if (click == null || click.Hovered == null) return;

            CharacterAgent viewer = CharacterRoster.Instance != null ? CharacterRoster.Instance.Selected : null;
            string text = click.Hovered.GetHoverText(viewer);
            if (string.IsNullOrEmpty(text)) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    richText = true,
                    wordWrap = true,
                    fontSize = 14,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(8, 8, 6, 6)
                };
            }

            var content = new GUIContent(text);
            // a little extra room: bold rich text is drawn slightly wider than CalcSize measures
            float width = Mathf.Min(300f, style.CalcSize(content).x + 12f);
            float height = style.CalcHeight(content, width);

            Vector2 mouse = click.PointerPosition;
            float x = Mathf.Min(mouse.x + 18f, Screen.width - width - 4f);
            float y = Mathf.Min(Screen.height - mouse.y + 18f, Screen.height - height - 4f);   // IMGUI y starts at the top

            GUI.Box(new Rect(x, y, width, height), content, style);
        }
    }
}

