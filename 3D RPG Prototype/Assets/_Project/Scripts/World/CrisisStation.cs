using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;


namespace _3DRPGPrototype
{
    /// <summary>An item the player can give and how strong its effect is per unit (calm, persuasion...).</summary>
    [System.Serializable]
    public struct GiftOffer
    {
        public ItemData item;
        [Min(0.01f)] public float effectPerUnit;
    }

    /// <summary>
    /// A place with a crisis (the crowd, the deserters). Right click opens the CrisisWindow;
    /// subclasses only describe the tabs. The window, the job and the order handling live here.
    /// </summary>
    public abstract class CrisisStation : Interactable
    {
        struct PendingOrder
        {
            public CrisisTab tab;
            public int[] values;
            public float time;
        }

        // an order that was not picked up (the character was stopped) must not start by itself much later
        const float PendingLifetime = 15f;

        readonly Dictionary<CharacterAgent, PendingOrder> pending = new Dictionary<CharacterAgent, PendingOrder>();
        UnrestManager unrest;

        protected GameState State => GameManager.Instance.State;
        protected BalanceConfig Cfg => GameManager.Instance.Config;

        protected UnrestManager Unrest
        {
            get
            {
                if (unrest == null) unrest = GameManager.Instance.GetComponent<UnrestManager>();
                return unrest;
            }
        }

        /// <summary>Builds the tabs once, when the window opens (the slider values stay while it is open).</summary>
        protected abstract List<CrisisTab> BuildTabs(CharacterAgent agent);

        /// <summary>One or two lines of live information at the top of the window (rich text).</summary>
        protected abstract string WindowHeader();

        /// <summary>When not null, the window does not open (the text is shown to the player).</summary>
        protected virtual string UnavailableReason()
        {
            return null;
        }

        public override IJob CreateJob(CharacterAgent agent)
        {
            string reason = UnavailableReason();
            if (reason != null)
            {
                pending.Remove(agent);
                GameMessages.Show(reason);
                return null;
            }

            // second visit: the player pressed Start in the window
            if (pending.TryGetValue(agent, out PendingOrder found))
            {
                pending.Remove(agent);

                if (Time.unscaledTime - found.time < PendingLifetime)
                {
                    PendingOrder order = found;
                    return new TimedJob($"{displayName}: {order.tab.title}", order.tab.seconds,
                                        a => order.tab.execute?.Invoke(a, order.values), order.tab.kind);
                }
            }

            if (CrisisWindow.Instance == null)
            {
                Debug.LogError($"{displayName}: there is no CrisisWindow in the scene.");
                return null;
            }

            // first visit: an instant job that opens the window
            return new TimedJob($"Opening {displayName}", 0f, a =>
                CrisisWindow.Instance.Open(a, transform, interactDistance + 1f, displayName,
                                           WindowHeader, BuildTabs(a), OnStart));
        }

        void OnStart(CharacterAgent agent, CrisisTab tab, int[] values)
        {
            pending[agent] = new PendingOrder { tab = tab, values = values, time = Time.unscaledTime };
            agent.Interact(this);       // already close, so the job starts right away
        }

        // ---------- Helpers for the gift sliders ----------
        /// <summary>Adds one slider per gift (the limit is what the character carries). Returns the list in slider order.</summary>
        protected static List<GiftOffer> AddGiftSliders(CrisisTab tab, CharacterAgent agent, GiftOffer[] gifts, string effectName)
        {
            var used = new List<GiftOffer>();
            if (gifts == null) return used;

            foreach (GiftOffer gift in gifts)
            {
                if (gift.item == null) continue;

                GiftOffer g = gift;         // the lambda below must not see a changing loop variable
                used.Add(g);

                tab.sliders.Add(new CrisisSlider
                {
                    label = $"{g.item.displayName} ({g.effectPerUnit:0.##} {effectName} each)",
                    max = () => agent.Inventory.CountOf(g.item.id)
                });
            }

            return used;
        }

        /// <summary>Total effect of the chosen gifts, before the specialty bonus.</summary>
        protected static float GiftPower(List<GiftOffer> used, int[] values)
        {
            float sum = 0f;
            for (int i = 0; i < used.Count && i < values.Length; i++)
                sum += values[i] * used[i].effectPerUnit;
            return sum;
        }

        /// <summary>Takes the chosen gifts from the inventory. All or nothing.</summary>
        protected static bool TakeGifts(CharacterAgent agent, List<GiftOffer> used, int[] values)
        {
            for (int i = 0; i < used.Count && i < values.Length; i++)
            {
                if (values[i] > 0 && agent.Inventory.CountOf(used[i].item.id) < values[i])
                {
                    GameMessages.Show($"{agent.DisplayName}: not enough {used[i].item.displayName}", MessageKind.Warning);
                    return false;
                }
            }

            for (int i = 0; i < used.Count && i < values.Length; i++)
            {
                if (values[i] > 0) agent.Inventory.Remove(used[i].item.id, values[i]);
            }

            return true;
        }
    }
}
