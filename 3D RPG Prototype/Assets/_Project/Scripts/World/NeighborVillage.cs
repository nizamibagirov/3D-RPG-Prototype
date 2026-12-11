using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The neighbor village. It only buys our goods for gold (the "Sell goods" tab).
    /// It also sends settlers in return for food, but only while there is free housing.
    /// </summary>
    public class NeighborVillage : TradeStation
    {
        [Header("Settlers")]
        [SerializeField] ItemData payItem;
        [SerializeField, Min(1)] int payAmount = 100;
        [SerializeField, Min(1)] int settlers = 20;
        [SerializeField, Range(0f, 1f)] float chance = 0.6f;
        [SerializeField, Min(1f)] float settlersSeconds = 10f;

        int FreeHousing
        {
            get
            {
                BuildingManager buildings = GameManager.Instance.GetComponent<BuildingManager>();
                return buildings != null ? buildings.FreeHousing : 0;
            }
        }

        void Reset()
        {
            displayName = "Neighbor village";
            interactDistance = 3.5f;
            stationId = "neighbor";
        }

        protected override string UnavailableReason()
        {
            return FreeHousing > 0 ? null : "There is no free housing: repair or build houses first";
        }

        protected override string WindowHeader()
        {
            return $"{base.WindowHeader()}    Free housing <b>{FreeHousing}</b>";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            List<CrisisTab> tabs = base.BuildTabs(agent);       // "Sell goods"
            if (payItem != null) tabs.Add(BuildSettlersTab(agent));
            return tabs;
        }

        CrisisTab BuildSettlersTab(CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Invite settlers",
                intro = "\"Send us families, and we will feed them through the winter.\" " +
                        "The food is paid from the character's inventory, even if the neighbors refuse.",
                kind = JobKind.Talk,
                seconds = settlersSeconds
            };

            tab.preview = values =>
            {
                float c = Mathf.Clamp01(chance + agent.ChanceBonusFor(JobKind.Talk));
                int have = agent.Inventory.CountOf(payItem.id);

                return $"Chance of success: <b>{c:P0}</b>\n" +
                       OrderWindow.Requirement(payItem.displayName, have, payAmount) + "\n" +
                       $"Free housing: {FreeHousing} (up to {Mathf.Min(settlers, FreeHousing)} settlers)";
            };

            tab.blockedReason = values =>
            {
                if (FreeHousing <= 0) return "There is no free housing: repair or build houses first.";
                if (agent.Inventory.CountOf(payItem.id) < payAmount)
                    return $"The character needs {payAmount} {payItem.displayName} in the inventory.";
                return null;
            };

            tab.execute = (a, values) =>
            {
                if (a.Inventory.CountOf(payItem.id) < payAmount)
                {
                    GameMessages.Show($"{a.DisplayName}: not enough {payItem.displayName}", MessageKind.Warning);
                    return;
                }

                a.Inventory.Remove(payItem.id, payAmount);

                float c = Mathf.Clamp01(chance + a.ChanceBonusFor(JobKind.Talk));
                bool success = Random.value < c;

                Debug.Log($"[Talk] {a.DisplayName}: invite settlers, chance {c:P0} -> {(success ? "success" : "failure")}");

                if (success) Settle();
                else GameMessages.Show("The neighbors refused to send anyone", MessageKind.Warning);
            };

            return tab;
        }

        void Settle()
        {
            int count = Mathf.Min(settlers, FreeHousing);
            if (count <= 0)
            {
                GameMessages.Show("There is no room for the newcomers", MessageKind.Warning);
                return;
            }

            State.population.civilians += count;
            State.settlersArrived += count;

            GameMessages.Show($"{count} settlers arrived from the neighbor village", MessageKind.Success);
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nFree housing: {FreeHousing}\nRight-click to negotiate";
        }
    }
}
