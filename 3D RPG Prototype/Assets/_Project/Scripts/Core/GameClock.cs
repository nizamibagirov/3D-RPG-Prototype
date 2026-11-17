using UnityEngine;

namespace _3DRPGPrototype
{
    public class GameClock
    {
        readonly GameState state;

        public GameClock(GameState state)
        {
            this.state = state;
        }

        public float Duration { get; private set; }

        public bool IsTimed => Duration > 0f;
        public float Elapsed => state.phaseElapsed;
        public float Remaining => IsTimed ? Mathf.Max(0f, Duration - Elapsed) : 0f;
        public bool IsFinished => IsTimed && Elapsed >= Duration;

        public void Begin(float duration)
        {
            Duration = duration;
            state.phaseElapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!IsTimed) return;
            state.phaseElapsed += deltaTime;
        }
    }
}
