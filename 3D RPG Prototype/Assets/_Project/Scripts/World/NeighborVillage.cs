using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>A neighbor village: settlers come in return for food, but only while there is free housing.</summary>
    public class NeighborVillage : TalkStation
    {
        [SerializeField] ItemData payItem;
        [SerializeField, Min(1)] int payAmount = 100;
        [SerializeField, Min(1)] int settlers = 20;
        [SerializeField, Range(0f, 1f)] float chance = 0.6f;

        GameState State => GameManager.Instance.State;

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
        }

        protected override string UnavailableReason()
        {
            return FreeHousing > 0 ? null : "There is no free housing: repair or build houses first";
        }

        protected override List<TalkChoice> BuildChoices(CharacterAgent agent)
        {
            var choices = new List<TalkChoice>();
            if (payItem == null) return choices;

            choices.Add(new TalkChoice
            {
                label = $"Invite settlers ({payItem.displayName} x{payAmount})",
                speech = "\"Send us families, and we will feed them through the winter.\"",
                baseChance = chance,
                seconds = 10f,
                cost = new[] { new ItemAmount { item = payItem, amount = payAmount } },
                onSuccess = a => Settle(),
                onFailure = a => GameMessages.Show("The neighbors refused to send anyone", MessageKind.Warning)
            });

            return choices;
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
