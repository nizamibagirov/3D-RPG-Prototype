using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Logic of the tooltip (the look is in the HudRoot object).</summary>
    public class HoverTooltip : MonoBehaviour
    {
        [SerializeField] ClickController click;

        const float MaxWidth = 340f;
        const float PadX = 10f;
        const float PadY = 7f;

        string lastText;

        void Awake()
        {
            if (click == null) click = FindAnyObjectByType<ClickController>();
        }

        // after the ClickController.Update, which finds the hovered object
        private void LateUpdate()
        {
            HudRoot hud = HudRoot.Instance;
            if (hud == null) return;

            string text = null;
            if (click != null && click.Hovered != null)
            {
                CharacterAgent viewer = CharacterRoster.Instance != null ? CharacterRoster.Instance.Selected : null;
                text = click.Hovered.GetHoverText(viewer);
            }

            RectTransform panel = hud.tooltipPanel;

            if (string.IsNullOrEmpty(text))
            {
                if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
                return;
            }

            if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);

            if (text != lastText)
            {
                hud.tooltipLabel.text = text;
                lastText = text;
            }

            // size from the wrapped text
            Vector2 preferred = hud.tooltipLabel.GetPreferredValues(text, MaxWidth - 2f * PadX, 0f);
            float width = Mathf.Min(MaxWidth, preferred.x + 2f * PadX + 4f);
            float height = preferred.y + 2f * PadY;
            panel.sizeDelta = new Vector2(width, height);

            // near the mouse, inside the screen (canvas units, origin at the bottom-left)
            float scale = hud.Canvas.scaleFactor;
            Vector2 mouse = click.PointerPosition / scale;
            float screenWidth = Screen.width / scale;
            float screenHeight = Screen.height / scale;

            float x = Mathf.Min(mouse.x + 18f, screenWidth - width - 4f);
            float top = Mathf.Clamp(mouse.y - 18f, height + 4f, screenHeight - 4f);
            panel.anchoredPosition = new Vector2(x, top);
        }
    }
}

