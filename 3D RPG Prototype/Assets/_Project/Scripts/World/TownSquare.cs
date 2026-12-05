using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The place to calm the people: a speech (free) or a food distribution (costs food).</summary>
    public class TownSquare : TalkStation
    {
        [Header("Speech")]
        [SerializeField, Range(0f, 1f)] float speechChance = 0.5f;
        [SerializeField] float speechRelief = 10f;          // unrest removed on success
        [SerializeField] float speechFailUnrest = 3f;       // unrest added on failure

        [Header("Gift")]
        [SerializeField] ItemData giftItem;
        [SerializeField, Min(1)] int giftAmount = 40;
        [SerializeField, Range(0f, 1f)] float giftChance = 0.9f;
        [SerializeField] float giftRelief = 20f;

        GameState State => GameManager.Instance.State;

        void Reset()
        {
            displayName = "Town square";
            interactDistance = 3.5f;
        }

        protected override List<TalkChoice> BuildChoices(CharacterAgent agent)
        {
            var choices = new List<TalkChoice>
            {
                new TalkChoice
                {
                    label = "Give a speech",
                    speech = "\"Friends, the hard days pass if we stand together.\"",
                    baseChance = speechChance,
                    seconds = 6f,
                    onSuccess = a => Relieve(speechRelief, "The speech calmed the people"),
                    onFailure = a =>
                    {
                        State.ChangeUnrest(speechFailUnrest);
                        GameMessages.Show($"The crowd is not convinced, unrest +{speechFailUnrest:0.#}", MessageKind.Warning);
                    }
                }
            };

            if (giftItem != null)
            {
                choices.Add(new TalkChoice
                {
                    label = $"Distribute {giftItem.displayName}",
                    speech = "\"A full table makes a calmer street.\"",
                    baseChance = giftChance,
                    seconds = 8f,
                    cost = new[] { new ItemAmount { item = giftItem, amount = giftAmount } },
                    onSuccess = a => Relieve(giftRelief, "The people are grateful"),
                    onFailure = a => GameMessages.Show("The crowd took the gift but is still angry", MessageKind.Warning)
                });
            }

            return choices;
        }

        void Relieve(float amount, string text)
        {
            State.ChangeUnrest(-amount);
            GameMessages.Show($"{text}: unrest -{amount:0.#}", MessageKind.Success);
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nUnrest: {State.unrest:0.#} / 100\nRight-click to talk to the people";
        }
    }
}
