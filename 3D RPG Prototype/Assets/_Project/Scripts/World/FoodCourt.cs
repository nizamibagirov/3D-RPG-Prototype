using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The food court: a character eats food from the village storage and gets less hungry.</summary>
    public class FoodCourt : CrisisStation
    {
        [SerializeField, Min(1f)] float eatSeconds = 4f;

        VitalsManager Vitals => VitalsManager.Instance;

        int FoodInStorage => Cfg.foodItem != null ? State.storage.CountOf(Cfg.foodItem.id) : 0;

        void Reset()
        {
            displayName = "Food court";
            interactDistance = 3.5f;
        }

        protected override string UnavailableReason()
        {
            if (Vitals == null) return "VitalsManager is missing on the Game object";
            if (Cfg.foodItem == null) return "Food Item is not set in the config";
            return null;
        }

        protected override string WindowHeader()
        {
            CharacterAgent who = CharacterRoster.Instance != null ? CharacterRoster.Instance.Selected : null;
            string vitals = who != null ? $"{who.DisplayName}: {Vitals.Describe(who)}\n" : "";
            return $"{vitals}Food in storage <b>{FoodInStorage}</b>";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Eat",
                intro = $"The meal comes from the village storage. One portion removes {Cfg.hungerPerPortion:0} hunger.",
                kind = JobKind.None,
                seconds = eatSeconds
            };

            tab.sliders.Add(new CrisisSlider
            {
                label = "Portions of food",
                // no sense in eating more than the hunger needs
                max = () => Mathf.Min(FoodInStorage, Mathf.CeilToInt(Vitals.Hunger(agent) / Cfg.hungerPerPortion))
            });

            tab.preview = values =>
            {
                float before = Vitals.Hunger(agent);
                float after = Mathf.Max(0f, before - values[0] * Cfg.hungerPerPortion);
                return $"Hunger: {before:0} -> <b>{after:0}</b>\nFood in storage: {FoodInStorage} -> <b>{FoodInStorage - values[0]}</b>";
            };

            tab.blockedReason = values =>
            {
                if (values[0] > 0) return null;
                if (Vitals.Hunger(agent) < 1f) return "Not hungry.";
                if (FoodInStorage <= 0) return "There is no food in the storage.";
                return "Choose how many portions to eat.";
            };

            tab.execute = (a, values) =>
            {
                int portions = Mathf.Min(values[0], FoodInStorage);
                if (portions <= 0 || !State.storage.Remove(Cfg.foodItem.id, portions))
                {
                    GameMessages.Show("There was not enough food in the storage.", MessageKind.Warning);
                    return;
                }

                Vitals.Eat(a, portions);
                Debug.Log($"[FoodCourt] {a.DisplayName} ate {portions} portions, hunger now {Vitals.Hunger(a):0}");
                GameMessages.Show($"{a.DisplayName} ate {portions} portions (hunger {Vitals.Hunger(a):0})", MessageKind.Success);
            };

            return new List<CrisisTab> { tab };
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nFood in storage: {FoodInStorage}\nRight-click to eat";
        }
    }
}