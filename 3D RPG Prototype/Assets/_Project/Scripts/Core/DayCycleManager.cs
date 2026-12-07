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
            EnterPhase(Phase.Morning);
        }

        // Update is called once per frame
        void Update()
        {
            clock.Tick(Time.deltaTime);
            if (clock.IsFinished) NextPhase();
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

                // Morning, Evening and Night are waiting phases (the night ends when the commander is confirmed)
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
