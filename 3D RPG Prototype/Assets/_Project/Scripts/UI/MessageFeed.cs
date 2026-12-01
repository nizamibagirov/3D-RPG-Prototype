using NUnit.Framework;
using NUnit.Framework.Constraints;
using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Temporary IMGUI list of short on-screen messages. Replaced by real UI in the UI pass.</summary>
    public class MessageFeed : MonoBehaviour
    {
        class Entry
        {
            public string text;
            public MessageKind kind;
            public float time;
        }

        [SerializeField] float lifetime = 4f;
        [SerializeField] int maxVisible = 5;

        readonly List<Entry> entries = new List<Entry>();
        GUIStyle style;

        private void OnEnable()
        {
            GameMessages.OnMessage += Add;
        }

        private void OnDisable()
        {
            GameMessages.OnMessage -= Add;
        }

        void Add(string text, MessageKind kind)
        {
            entries.Add(new Entry { text = text, kind = kind, time = Time.unscaledTime });

            // keep only the newest messages
            while (entries.Count > maxVisible) entries.RemoveAt(0);
        }

        private void OnGUI()
        {
            entries.RemoveAll(e => Time.unscaledTime - e.time > lifetime);
            if (entries.Count == 0) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 16,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
            }

            const float width = 560f;
            const float lineHeight = 30f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 70f - entries.Count * (lineHeight + 4f);

            Color oldColor = GUI.color;             // GUI.color is global: save and restore

            foreach (Entry entry in entries)
            {
                float age = Time.unscaledTime - entry.time;
                float alpha = Mathf.Clamp01(lifetime - age);    // fades out during the last second

                Color tint = entry.kind == MessageKind.Success ? new Color(0.6f, 1f, 0.6f)
                    : entry.kind == MessageKind.Warning ? new Color(1f, 0.8f, 0.4f)
                    : Color.white;
                tint.a = alpha;

                GUI.color = tint;
                GUI.Box(new Rect(x, y, width, lineHeight), entry.text, style);
                y += lineHeight + 4f;
            }

            GUI.color = oldColor;
        }

    }
}
