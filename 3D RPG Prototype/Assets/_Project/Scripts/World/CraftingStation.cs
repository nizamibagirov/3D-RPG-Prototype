using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>A building where characters craft items from recipes (workshop, blacksmith...).</summary>
    public class CraftingStation : Interactable
    {
        [SerializeField] RecipeData[] recipes;

        class PendingOrder
        {
            public RecipeData recipe;
            public int quantity;
        }

        // an order waits here between pressing Start in the window and the character starting the job
        readonly Dictionary<CharacterAgent, PendingOrder> pending = new Dictionary<CharacterAgent, PendingOrder>();

        void Reset()
        {
            displayName = "Workshop";
            interactDistance = 3.5f;
        }

        public override IJob CreateJob(CharacterAgent agent)
        {
            // second visit: the player pressed Start, so now the real crafting job begins
            if (pending.TryGetValue(agent, out PendingOrder order))
            {
                pending.Remove(agent);
                return CreateCraftJob(order);
            }

            if (OrderWindow.Instance == null)
            {
                Debug.LogError("CraftingStation: there is no OrderWindow in the scene.");
                return null;
            }

            // first visit: an instant job that opens the order window
            return new TimedJob($"Opening {displayName}", 0f, a =>
                OrderWindow.Instance.Open(a, transform, interactDistance + 1f, displayName, () => BuildOptions(a)));
        }

        IJob CreateCraftJob(PendingOrder order)
        {
            RecipeData recipe = order.recipe;

            return new BatchJob($"Crafting {recipe.output.displayName}", JobKind.Craft,
                                recipe.secondsPerUnit, order.quantity, a => CraftOne(a, recipe));
        }

        // ---------- Crafting one unit ----------
        bool CraftOne(CharacterAgent agent, RecipeData recipe)
        {
            // the materials may have been moved away while working
            foreach (ItemAmount input in recipe.inputs)
            {
                if (input.item == null) continue;

                if (agent.Inventory.CountOf(input.item.id) < Needed(input, agent))
                {
                    GameMessages.Show($"{agent.DisplayName}: out of materials for {recipe.output.displayName}",
                                      MessageKind.Warning);
                    return false;
                }
            }

            foreach (ItemAmount input in recipe.inputs)
            {
                if (input.item != null) agent.Inventory.Remove(input.item.id, Needed(input, agent));
            }

            int leftover = agent.Inventory.Add(recipe.output, recipe.outputAmount);
            if (leftover > 0)
            {
                // the inventory is full: the rest drops in front of the character
                Vector3 position = agent.transform.position + agent.transform.forward * 1.5f;
                position.y += 0.25f;
                WorldItem.Spawn(recipe.output, leftover, position);

                GameMessages.Show($"{agent.DisplayName}: inventory is full, {leftover} {recipe.output.displayName} " +
                                  "dropped on the ground", MessageKind.Warning);
            }

            return true;
        }

        /// <summary>Input amount for this character (a specialty can lower it, at least 1).</summary>
        static int Needed(ItemAmount input, CharacterAgent agent)
        {
            return Mathf.Max(1, Mathf.RoundToInt(input.amount * agent.CostFor(JobKind.Craft)));
        }

        // ---------- Window options ----------

        List<OrderOption> BuildOptions(CharacterAgent agent)
        {
            var options = new List<OrderOption>();
            if (recipes == null) return options;

            foreach (RecipeData recipe in recipes)
            {
                if (recipe == null || recipe.output == null) continue;

                RecipeData captured = recipe;          // the lambda below must not see a changing loop variable
                float seconds = recipe.secondsPerUnit / Mathf.Max(0.01f, agent.SpeedFor(JobKind.Craft));

                options.Add(new OrderOption
                {
                    label = recipe.outputAmount > 1 ? $"{recipe.output.displayName} x{recipe.outputAmount}" : recipe.output.displayName,
                    details = Describe(recipe, agent, seconds),
                    maxQuantity = MaxCraftable(recipe, agent),
                    secondsPerUnit = seconds,
                    start = quantity =>
                    {
                        pending[agent] = new PendingOrder { recipe = captured, quantity = quantity };
                        agent.Interact(this);          // already close, so the job starts right away
                    }
                });
            }

            return options;
        }

        int MaxCraftable(RecipeData recipe, CharacterAgent agent)
        {
            int max = int.MaxValue;

            foreach (ItemAmount input in recipe.inputs)
            {
                if (input.item == null) continue;
                max = Mathf.Min(max, agent.Inventory.CountOf(input.item.id) / Needed(input, agent));
            }

            return max == int.MaxValue ? 0 : max;
        }

        string Describe(RecipeData recipe, CharacterAgent agent, float seconds)
        {
            var sb = new StringBuilder();
            sb.Append($"Makes: {recipe.output.displayName} x{recipe.outputAmount}");
            sb.Append("\nMaterials per unit (in the character's inventory):");

            foreach (ItemAmount input in recipe.inputs)
            {
                if (input.item == null) continue;
                sb.Append("\n" + OrderWindow.Requirement(input.item.displayName,
                                                         agent.Inventory.CountOf(input.item.id), Needed(input, agent)));
            }

            sb.Append($"\nTime per unit: {seconds:0.#} s");
            return sb.ToString();
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nRight-click to craft";
        }
    }
}
