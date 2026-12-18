using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Logic of the message feed (the look is in the MessageEntry prefab).</summary>
    public class MessageFeed : MonoBehaviour
    {
        class Entry
        {
            public MessageEntryView view;
            public float time;
        }

        [SerializeField] MessageEntryView entryPrefab;
        [SerializeField] float lifetime = 4f;
        [SerializeField] int maxVisible = 5;

        static readonly Color InfoColor = new Color(0.92f, 0.92f, 0.95f);
        static readonly Color SuccessColor = new Color(0.60f, 1.00f, 0.60f);
        static readonly Color WarningColor = new Color(1.00f, 0.80f, 0.40f);

        readonly List<Entry> entries = new List<Entry>();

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
            if (entryPrefab == null || HudRoot.Instance == null) return;

            MessageEntryView view = Instantiate(entryPrefab, HudRoot.Instance.messageContainer);
            view.label.text = text;
            view.label.color = kind == MessageKind.Success ? SuccessColor
                             : kind == MessageKind.Warning ? WarningColor
                             : InfoColor;

            entries.Add(new Entry { view = view, time = Time.unscaledTime });

            // keep only the newest messages
            while (entries.Count > maxVisible) Remove(0);
        }

        void Remove(int index)
        {
            entries[index].view.gameObject.SetActive(false);     // leaves the layout at once
            Destroy(entries[index].view.gameObject);
            entries.RemoveAt(index);
        }

        private void Update()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - entries[i].time;

                if (age > lifetime) Remove(i);
                else entries[i].view.group.alpha = Mathf.Clamp01(lifetime - age);   // fades during the last second
            }
        }
    }
}
