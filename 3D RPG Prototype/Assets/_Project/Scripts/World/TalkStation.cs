using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>One thing the character can say or offer at a talk station.</summary>
    public class TalkChoice
    {
        public string label;
        public string speech;                   // short flavor text shown in the window
        public float baseChance = 1f;           // 0..1, before the specialty bonus
        public float seconds = 5f;              // talking time for a character with speed 1
        public ItemAmount[] cost;               // paid when the talk ends (even when it fails)
        public string blockedReason;            // not null: this choice cannot be used now
        public System.Action<CharacterAgent> onSuccess;
        public System.Action<CharacterAgent> onFailure;
    }

    /// <summary>
    /// A place where a character talks to someone. Subclasses only list the choices and what they do;
    /// the window, the timing, the payment and the dice roll are handled here.
    /// </summary>
    public abstract class TalkStation : Interactable
    {
        // the chosen talk waits here between pressing Start in the window and the character starting the job
        readonly Dictionary<CharacterAgent, TalkChoice> pending = new Dictionary<CharacterAgent, TalkChoice>();

        /// <summary>The choices for this character (rebuilt every frame while the window is open).</summary>
        protected abstract List<TalkChoice> BuildChoices(CharacterAgent agent);

        /// <summary>When not null, nobody can talk here now (the text is shown to the player).</summary>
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

            // second visit: the player pressed Start, so the talk begins
            if (pending.TryGetValue(agent, out TalkChoice choice))
            {
                pending.Remove(agent);
                return new TimedJob($"Talking: {choice.label}", choice.seconds, a => Resolve(a, choice), JobKind.Talk);
            }

            if (OrderWindow.Instance == null)
            {
                Debug.LogError($"{displayName}: there is no OrderWindow in the scene.");
                return null;
            }

            // first visit: an instant job that opens the window
            return new TimedJob($"Opening {displayName}", 0f, a =>
                OrderWindow.Instance.Open(a, transform, interactDistance + 1f, displayName, () => BuildOptions(a)));
        }

        // ---------- The talk itself ----------
        void Resolve(CharacterAgent agent, TalkChoice choice)
        {
            // pay first (the offer is spent even when the other side refuses
            if (choice.cost != null)
            {
                foreach (ItemAmount c in choice.cost)
                {
                    if (c.item != null && agent.Inventory.CountOf(c.item.id) < c.amount)
                    {
                        GameMessages.Show($"{agent.DisplayName}: not enough {c.item.displayName}", MessageKind.Warning);
                        return;
                    }
                }

                foreach (ItemAmount c in choice.cost)
                {
                    if (c.item != null) agent.Inventory.Remove(c.item.id, c.amount);
                }
            }

            float chance = Mathf.Clamp01(choice.baseChance + agent.ChanceBonusFor(JobKind.Talk));
            bool success = Random.value < chance;

            Debug.Log($"[Talk] {agent.DisplayName}: {choice.label}, chance {chance:P0} -> {(success ? "success" : "failure")}");

            if (success) choice.onSuccess?.Invoke(agent);
            else choice.onFailure?.Invoke(agent);
        }

        // ---------- Window options ----------
        List<OrderOption> BuildOptions(CharacterAgent agent)
        {
            var options = new List<OrderOption>();
            float bonus = agent.ChanceBonusFor(JobKind.Talk);

            foreach (TalkChoice choice in BuildChoices(agent))
            {
                TalkChoice captured = choice;          // the lambda below must not see a changing loop variable

                float chance = Mathf.Clamp01(choice.baseChance + bonus);
                float seconds = choice.seconds / Mathf.Max(0.01f, agent.SpeedFor(JobKind.Talk));

                var details = new StringBuilder();
                if (!string.IsNullOrEmpty(choice.speech)) details.Append($"<i>{choice.speech}</i>\n");

                details.Append($"\nChance of success: {chance:P0}");
                if (bonus > 0f) details.Append($"  (specialty bonus +{bonus:P0})");

                bool affordable = true;
                if (choice.cost != null && choice.cost.Length > 0)
                {
                    details.Append("\nCost (in the character's inventory):");
                    foreach (ItemAmount c in choice.cost)
                    {
                        if (c.item == null) continue;

                        int have = agent.Inventory.CountOf(c.item.id);
                        if (have < c.amount) affordable = false;
                        details.Append("\n" + OrderWindow.Requirement(c.item.displayName, have, c.amount));
                    }
                }

                details.Append($"\nTime: {seconds:0.#} s");
                if (choice.blockedReason != null)
                    details.Append($"\n<color=#ff6666>{choice.blockedReason}</color>");

                options.Add(new OrderOption
                {
                    label = choice.label,
                    details = details.ToString(),
                    maxQuantity = choice.blockedReason == null && affordable ? 1 : 0,
                    secondsPerUnit = seconds,
                    start = quantity =>
                    {
                        pending[agent] = captured;
                        agent.Interact(this);          // already close, so the talk starts right away
                    }
                });
            }

            return options;
        }
    }
}
