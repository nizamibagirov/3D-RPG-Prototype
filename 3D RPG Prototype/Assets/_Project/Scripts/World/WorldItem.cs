using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    public class WorldItem:Interactable
    {
        public ItemData item;
        public int amount = 1;

        // every item that currently lies in the world (the save reads this list)
        static readonly List<WorldItem> all = new List<WorldItem>();
        public static IReadOnlyList<WorldItem> All => all;

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary> Creates item in world(drops from tree, enemy etc.</summary>
        public static WorldItem Spawn(ItemData item, int amount, Vector3 position)
        {
            GameObject go;

            if (item.worldPrefab != null)
            {
                go = Instantiate(item.worldPrefab, position, Quaternion.identity);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.position = position;
                go.transform.localScale = Vector3.one * 0.5f;
                go.GetComponent<Renderer>().material.color = item.worldColor;
            }

            go.name = "Drop_" + item.displayName;

            var worldItem = go.GetComponent<WorldItem>();
            if (worldItem == null) worldItem = go.AddComponent<WorldItem>();

            worldItem.item = item;
            worldItem.amount = amount;
            worldItem.displayName = item.displayName;
            worldItem.interactDistance = 1.5f;
            return worldItem;
        }

        public override IJob CreateJob(CharacterAgent agent)
        {
            if (agent.Inventory.FreeSpaceFor(item) <= 0)
            {
                GameMessages.Show($"{agent.DisplayName}: inventory is full", MessageKind.Warning);
                return null;
            }

            return new TimedJob("Collecting", 0.5f, a =>
            {
                // If it doesn't all fit, the remaining part stays on the ground.
                amount = a.Inventory.Add(item, amount);

                if (amount <= 0) 
                    Destroy(gameObject);
                else
                    GameMessages.Show($"{a.DisplayName}: inventory is full, {amount} {item.displayName} left on the ground",
                                      MessageKind.Warning);
            }, JobKind.Carry);
        }
    }
}
