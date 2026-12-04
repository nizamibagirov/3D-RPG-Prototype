using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Turns conscripts into soldiers: one sword and one armor (from the character's inventory) per soldier.</summary>
    public class Barracks : Interactable
    {
        [Header("Equipment per soldier")]
        [SerializeField] ItemData swordItem;
        [SerializeField] ItemData armorItem;

        [Header("Training")]
        [Tooltip("Seconds needed to train one soldier by a character with speed 1")]
        [SerializeField, Min(0.1f)] float trainSecondsPerSoldier = 5f;

        // an order waits here between pressing Start in the window and the character starting the job
        readonly Dictionary<CharacterAgent, int> pending = new Dictionary<CharacterAgent, int>();

        private void Reset()
        {
            displayName = "Barracks";
            interactDistance = 3.5f;
        }

        PopulationState Population => GameManager.Instance.State.population;

        public override IJob CreateJob(CharacterAgent agent)
        {
            if (swordItem == null || armorItem == null)
            {
                Debug.LogError("Barracks: Sword Item and Armor Item must be assigned.");
                return null;
            }

            // second visit: the player pressed Start, so the training job begins
            if (pending.TryGetValue(agent, out int quantity))
            {
                pending.Remove(agent);
                return new BatchJob("Training soldiers", JobKind.Train, trainSecondsPerSoldier, quantity, TrainOne);
            }

            if (OrderWindow.Instance == null)
            {
                Debug.LogError("Barracks: there is no OrderWindow in the scene.");
                return null;
            }

            // first visit: an instant job that opens the order window
            return new TimedJob($"Opening {displayName}", 0f, a =>
                OrderWindow.Instance.Open(a, transform, interactDistance + 1f, displayName, () => BuildOptions(a)));
        }

        bool TrainOne(CharacterAgent agent)
        {
            GameState state = GameManager.Instance.State;

            if (state.population.conscripts <= 0)
            {
                GameMessages.Show("No conscripts left to train", MessageKind.Warning);
                return false;
            }

            if (agent.Inventory.CountOf(swordItem.id) < 1 || agent.Inventory.CountOf(armorItem.id) < 1)
            {
                GameMessages.Show($"{agent.DisplayName}: out of equipment", MessageKind.Warning);
                return false;
            }

            agent.Inventory.Remove(swordItem.id, 1);
            agent.Inventory.Remove(armorItem.id, 1);

            state.population.conscripts--;
            state.population.soldiers++;
            state.soldiersTrained++;
            return true;
        }

        // ---------- Window options ----------

        List<OrderOption> BuildOptions(CharacterAgent agent)
        {
            int conscripts = Population.conscripts;
            int swords = agent.Inventory.CountOf(swordItem.id);
            int armors = agent.Inventory.CountOf(armorItem.id);

            float seconds = trainSecondsPerSoldier / Mathf.Max(0.01f, agent.SpeedFor(JobKind.Train));

            var details = new StringBuilder();
            details.Append($"Conscripts waiting: {conscripts}");
            details.Append("\nEquipment per soldier (in the character's inventory):");
            details.Append("\n" + OrderWindow.Requirement(swordItem.displayName, swords, 1));
            details.Append("\n" + OrderWindow.Requirement(armorItem.displayName, armors, 1));
            details.Append($"\nTime per soldier: {seconds:0.#} s");

            return new List<OrderOption>
            {
                new OrderOption
                {
                    label = "Train soldiers",
                    details = details.ToString(),
                    maxQuantity = Mathf.Min(conscripts, Mathf.Min(swords, armors)),
                    secondsPerUnit = seconds,
                    start = quantity =>
                    {
                        pending[agent] = quantity;
                        agent.Interact(this);          // already close, so the job starts right away
                    }
                }
            };
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nConscripts waiting: {Population.conscripts}\nRight-click to train soldiers";
        }
    }
}