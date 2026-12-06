using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>A gold mine: one shift takes a part of the day and pays gold into the village storage.</summary>
    public class Mine : Interactable
    {
        [Tooltip("Length of one shift as a share of the day, for a character with speed 1 (0.5 = half of the day)")]
        [SerializeField, Range(0.05f, 1f)] float dayFraction = 0.5f;
        [SerializeField, Min(1)] int goldPerShift = 60;

        private void Reset()
        {
            displayName = "Gold mine";
            interactDistance = 3f;
        }

        float ShiftSeconds => GameManager.Instance.Config.dayDuration * dayFraction;

        public override IJob CreateJob(CharacterAgent agent)
        {
            GameManager game = GameManager.Instance;

            if (game.Config.goldItem == null)
            {
                Debug.LogError("Mine: Gold Item is not set in the BalanceConfig.");
                return null;
            }

            if (game.State.phase != Phase.Day)
            {
                GameMessages.Show("The mine can only be worked during the day", MessageKind.Warning);
                return null;
            }

            // a shift must fit into what is left of the day (a faster character needs less time)
            float needed = ShiftSeconds / Mathf.Max(0.01f, agent.SpeedFor(JobKind.Gather));
            DayCycleManager cycle = game.GetComponent<DayCycleManager>();

            if (cycle != null && cycle.Clock != null && cycle.Clock.Remaining < needed)
            {
                GameMessages.Show($"Not enough daylight left for a shift ({needed:0} s needed, {cycle.Clock.Remaining:0} s left)",
                                  MessageKind.Warning);
                return null;
            }

            // note: if the character is stopped in the middle, the shift is lost (see TimedJob.Cancel)
            return new TimedJob("Mining gold", ShiftSeconds, Finish, JobKind.Gather);
        }

        void Finish(CharacterAgent agent)
        {
            GameManager game = GameManager.Instance;

            int leftover = game.State.storage.Add(game.Config.goldItem, goldPerShift);
            int stored = goldPerShift - leftover;

            Debug.Log($"[Mine] {agent.DisplayName} mined {stored} gold");
            GameMessages.Show($"{agent.DisplayName} finished the shift: +{stored} gold", MessageKind.Success);

            if (leftover > 0)
                GameMessages.Show($"The storage is full: {leftover} gold was lost", MessageKind.Warning);
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            float speed = viewer != null ? Mathf.Max(0.01f, viewer.SpeedFor(JobKind.Gather)) : 1f;

            return $"<b>{displayName}</b>\nOne shift: {goldPerShift} gold\n" +
                   $"Shift time: {ShiftSeconds / speed:0} s (the day is {GameManager.Instance.Config.dayDuration:0} s)\n" +
                   "Right-click to start work";
        }
    }
}
