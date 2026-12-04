using System;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Repeats one unit of work N times. Every unit takes secondsPerUnit (divided by the character's speed
    /// for this kind of job). When a unit is finished, completeUnit is called; it returns false when the
    /// work cannot continue (no materials left, for example).
    /// </summary>
    public class BatchJob : IJob
    {
        readonly string title;
        readonly float secondsPerUnit;
        readonly int total;
        readonly Func<CharacterAgent, bool> completeUnit;

        CharacterAgent agent;
        int done;
        float unitElapsed;
        bool finished;

        public string Name => $"{title} ({done}/{total})";
        public JobKind Kind { get; }
        public bool IsDone { get; private set; }

        /// <summary>Progress of the whole batch (0..1), including the unit in progress.</summary>
        public float Progress => total > 0
            ? Mathf.Clamp01((done + Mathf.Clamp01(unitElapsed / secondsPerUnit)) / total)
            : 1f;

        public BatchJob(string title, JobKind kind, float secondsPerUnit, int total, Func<CharacterAgent, bool> completeUnit)
        {
            this.title = title;
            Kind = kind;
            this.secondsPerUnit = Mathf.Max(0.01f, secondsPerUnit);
            this.total = Mathf.Max(1, total);
            this.completeUnit = completeUnit;
        }

        public void Begin(CharacterAgent agent)
        {
            this.agent = agent;
            done = 0;
            unitElapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (IsDone) return;

            unitElapsed += deltaTime * agent.SpeedFor(Kind);

            // a fast time scale can finish more than one unit in one frame
            while (!IsDone && unitElapsed >= secondsPerUnit)
            {
                unitElapsed -= secondsPerUnit;

                if (!completeUnit(agent))
                {
                    Finish();
                    return;
                }

                done++;
                if (done >= total) Finish();
            }
        }

        /// <summary>The character was interrupted. Finished units are kept, the rest is simply not made.</summary>
        public void Cancel()
        {
            Finish();
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            IsDone = true;

            if (done >= total)
                GameMessages.Show($"{title} complete", MessageKind.Success);
            else
                GameMessages.Show($"{title} stopped: {done}/{total} finished", MessageKind.Warning);
        }
    }
}
