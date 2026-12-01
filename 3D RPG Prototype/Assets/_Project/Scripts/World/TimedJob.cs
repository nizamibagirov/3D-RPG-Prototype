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
        public JobKind Kind { get; }
        public bool IsDone { get; private set; }
        public float Progress => duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;

        public TimedJob(string name, float duration, Action<CharacterAgent> onComplete, JobKind kind = JobKind.None)
        {
            Name = name;
            this.duration = duration;
            this.onComplete = onComplete;
            Kind = kind;
        }

        public void Begin(CharacterAgent agent)
        {
            this.agent = agent;
            elapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (IsDone) return;

            // the speed depends on the character and on the kind of job (specialty bonus)
            elapsed += deltaTime * agent.SpeedFor(Kind);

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
