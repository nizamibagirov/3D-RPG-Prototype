using UnityEngine;

namespace _3DRPGPrototype
{
    [RequireComponent(typeof(GameManager))]
    public class DayCycleManager : MonoBehaviour
    {
        GameManager game;
        GameClock clock;

        public GameClock Clock => clock;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            game = GetComponent<GameManager>();
            clock = new GameClock(game.State);

            if (game.LoadedFromSave) Resume();
            else EnterPhase(Phase.Morning);
        }

        /// <summary>
        /// A loaded game continues in the saved phase at the saved time. No phase event is raised:
        /// the systems already start from the loaded state (a raid is never re-rolled, the tasks are not regenerated).
        /// </summary>
        void Resume()
        {
            Phase phase = game.State.phase;
            float elapsed = game.State.phaseElapsed;

            clock.Begin(DurationOf(phase));      // Begin sets the elapsed time to 0
            game.State.phaseElapsed = clock.IsTimed ? Mathf.Min(elapsed, clock.Duration) : 0f;

            Debug.Log($"Phase resumed: {phase}, Day {game.State.day}, {game.State.phaseElapsed:0} s elapsed");
        }

        // Update is called once per frame
        void Update()
        {
            clock.Tick(Time.deltaTime);
            if (clock.IsFinished) NextPhase();

            // the evening has no time of its own: it only settles the day, and the night follows at once
            else if (game.State.phase == Phase.Evening) NextPhase();
        }

        public void NextPhase()
        {
            Phase currentPhase = game.State.phase;
            Phase nextPhase = NextOf(currentPhase);

            if(currentPhase == Phase.Night)
            {
                game.State.day++;
                GameEvents.RaiseDayChanged(game.State.day);
            }

            EnterPhase(nextPhase);
        }

        private void EnterPhase(Phase phase)
        {
            game.State.phase = phase;
            clock.Begin(DurationOf(phase));
            Debug.Log($"Phase: {phase}, Day {game.State.day}");
            GameEvents.RaisePhaseChanged(phase);
        }

        private float DurationOf(Phase phase)
        {
            switch (phase)
            {
                case Phase.Day:
                    return game.Config.dayDuration;

                // Morning and Night wait for the player, the Evening is over at once
                default:
                    return 0f;
            }
        }

        static Phase NextOf(Phase current)
        {
            switch (current)
            {
                case Phase.Morning:
                    return Phase.Day;

                case Phase.Day:
                    return Phase.Evening;

                case Phase.Evening:
                    return Phase.Night;

                case Phase.Night:
                    return Phase.Morning;

                default:
                    throw new System.ArgumentOutOfRangeException();
            }
        }
    }
}
