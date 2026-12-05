using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Where the deserters hide. Talk to them to bring them back (a returned deserter is a conscript again).</summary>
    public class DeserterCamp : TalkStation
    {
        [Tooltip("Optional: shown only while deserters are waiting here")]
        [SerializeField] GameObject visual;

        [Header("Appeal to duty")]
        [SerializeField, Range(0f, 1f)] float dutyChance = 0.4f;

        [Header("Offer food")]
        [SerializeField] ItemData foodItem;
        [SerializeField, Min(1)] int foodAmount = 15;
        [SerializeField, Range(0f, 1f)] float foodChance = 0.8f;

        [Header("Threaten")]
        [SerializeField, Range(0f, 1f)] float threatChance = 0.55f;
        [SerializeField] float threatSuccessUnrest = 4f;        // even a successful threat angers the people
        [SerializeField] float threatFailUnrest = 6f;

        GameState State => GameManager.Instance.State;

        void Reset()
        {
            displayName = "Deserters' camp";
            interactDistance = 3.5f;
        }

        private void Update()
        {
            if (visual != null && GameManager.Instance != null && GameManager.Instance.State != null)
                visual.SetActive(State.deserters > 0);
        }

        protected override string UnavailableReason()
        {
            return State.deserters > 0 ? null : "Nobody is hiding here";
        }

        protected override List<TalkChoice> BuildChoices(CharacterAgent agent)
        {
            var choices = new List<TalkChoice>
            {
                new TalkChoice
                {
                    label = "Appeal to duty",
                    speech = "\"The village needs every one of us. Come back.\"",
                    baseChance = dutyChance,
                    seconds = 6f,
                    onSuccess = a => ReturnOne("he remembered his duty"),
                    onFailure = a => GameMessages.Show("The deserter turned away", MessageKind.Warning)
                }
            };

            if (foodItem != null)
            {
                choices.Add(new TalkChoice
                {
                    label = $"Offer {foodItem.displayName}",
                    speech = "\"There is a warm meal waiting for you.\"",
                    baseChance = foodChance,
                    seconds = 6f,
                    cost = new[] { new ItemAmount { item = foodItem, amount = foodAmount } },
                    onSuccess = a => ReturnOne("he took the offer"),
                    onFailure = a => GameMessages.Show("He ate the food and still refused", MessageKind.Warning)
                });
            }

            choices.Add(new TalkChoice
            {
                label = "Threaten",
                speech = "\"Return now, or face the consequences.\"",
                baseChance = threatChance,
                seconds = 5f,
                onSuccess = a =>
                {
                    State.ChangeUnrest(threatSuccessUnrest);
                    ReturnOne("he was afraid");
                },
                onFailure = a =>
                {
                    State.ChangeUnrest(threatFailUnrest);
                    GameMessages.Show($"The threat failed, unrest +{threatFailUnrest:0.#}", MessageKind.Warning);
                }
            });

            return choices;
        }

        void ReturnOne(string how)
        {
            if (State.deserters <= 0) return;           // someone else brought the last one back

            State.deserters--;
            State.population.conscripts++;
            State.desertersReturned++;

            GameMessages.Show($"A deserter returned ({how})", MessageKind.Success);
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            if (State.deserters <= 0) return $"<b>{displayName}</b>\nNobody is hiding here";

            return $"<b>{displayName}</b>\nDeserters hiding: {State.deserters}\nRight-click to talk";
        }
    }
}