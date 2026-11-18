using System;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary> A task that "takes N seconds, and calls onComplete when finished"</summary>
    public class TimedJob:IJob
    {
        readonly float duration;
        readonly Action<CharacterAgent> onComplete;

        float elapsed;
        CharacterAgent agent;

        public string Name { get; }
        public bool IsDone { get; private set; }
        public float Progress => duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;

        public TimedJob(string name, float duration, Action<CharacterAgent> onComplete)
        {
            Name = name;
            this.duration = duration;
            this.onComplete = onComplete;
        }

        public void Begin(CharacterAgent agent)
        {
            this.agent = agent;
            elapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (IsDone) return;

            // workSpeed: later will be modified
            elapsed += deltaTime * agent.workSpeed;

            if (elapsed >= duration)
            {
                IsDone = true;
                onComplete?.Invoke(agent);
            }
        }

        public void Cancel()
        {
            // If work is left unfinished, progress is lost. This is a design decision; it can be changed later.
        }
    }
}
