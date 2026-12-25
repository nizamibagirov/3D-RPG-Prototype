using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Plays the animations of a playable character (Worker, Engineer, Diplomat).
    /// It only watches the CharacterAgent above it: how fast he moves and what job he is doing. It never changes the game.
    /// It sits on the model, together with the Animation component.
    /// </summary>
    [RequireComponent(typeof(Animation))]
    public class CharacterActions : MonoBehaviour
    {
        const float Fade = 0.2f;

        [Header("Moving")]
        [Tooltip("Speed (metres per second) at which the feet of the Walk animation do not slide")]
        [SerializeField, Min(0.1f)] float walkSpeed = 2.1f;
        [Tooltip("The same for the Run animation")]
        [SerializeField, Min(0.1f)] float runSpeed = 4.3f;
        [Tooltip("Faster than this he runs")]
        [SerializeField, Min(0.1f)] float runFrom = 3f;

        [Header("Standing")]
        [Tooltip("With less stamina than this he stands tired")]
        [SerializeField, Range(0f, 100f)] float tiredBelow = 25f;
        [Tooltip("After a job that took at least this many seconds he is happy for a moment")]
        [SerializeField, Min(0f)] float cheerAfter = 4f;

        [Header("Cutting a tree")]
        [Tooltip("The axe reaches this far: the model steps this close to the tree")]
        [SerializeField, Min(0.5f)] float axeReach = 1.25f;
        [SerializeField, Min(0.1f)] float stepSpeed = 2.1f;

        Animation anim;
        CharacterAgent agent;
        Vector3 basePosition;       // the place of the model under the character

        Vector3 lastPosition;
        float speed;

        IJob lastJob;
        float jobSeconds;
        string once;                // an animation that is played one time
        float onceLeft;

        /// <summary>How far the model stands from the character object (only while he cuts a tree).</summary>
        public Vector3 Offset { get; private set; }

        /// <summary>The animation that is played now, and how far it is (a loop goes on: 1.5 = the middle of the second time).</summary>
        public string Current { get; private set; }
        public float CurrentTime
        {
            get
            {
                AnimationState state = Current != null ? anim[Current] : null;
                return state != null ? state.normalizedTime : 0f;
            }
        }

        void Awake()
        {
            anim = GetComponent<Animation>();
            agent = GetComponentInParent<CharacterAgent>();
            basePosition = transform.localPosition;
        }

        void OnEnable()
        {
            if (agent != null) lastPosition = agent.transform.position;
            Offset = Vector3.zero;
            speed = 0f;
            once = null;
            lastJob = null;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (agent == null || dt <= 0f) return;

            Measure(dt);
            IJob job = Working ? agent.CurrentJob : null;
            WatchJob(job, dt);

            bool stepping = Approach(job, dt);
            Choose(job, stepping, dt);
        }

        // ---------- What he is doing ----------

        static Phase CurrentPhase
        {
            get
            {
                GameManager game = GameManager.Instance;
                return game != null && game.State != null ? game.State.phase : Phase.Day;
            }
        }

        /// <summary>Jobs stand still in the morning and at night, and so does the work animation.</summary>
        bool Working => agent.State == AgentState.Working && CurrentPhase == Phase.Day;

        void Measure(float dt)
        {
            Vector3 step = agent.transform.position - lastPosition;
            lastPosition = agent.transform.position;
            step.y = 0f;

            // a loaded game puts him somewhere else at once: that is not running
            float now = step.magnitude / dt;
            speed = now > 20f ? 0f : Mathf.Lerp(speed, now, 1f - Mathf.Exp(-12f * dt));
        }

        void WatchJob(IJob job, float dt)
        {
            if (job == lastJob)
            {
                if (job != null) jobSeconds += dt;
                return;
            }

            if (lastJob != null && lastJob.IsDone && job == null && jobSeconds >= cheerAfter && lastJob.Kind != JobKind.None)
                PlayOnce("Cheer");

            lastJob = job;
            jobSeconds = 0f;
            if (job != null && job.Kind == JobKind.Carry && job.Name.StartsWith("Collecting")) PlayOnce("PickUp");
        }

        /// <summary>The animation of a job, or null when the job has none (for example opening a window).</summary>
        static string ClipFor(IJob job)
        {
            string name = job.Name ?? "";

            switch (job.Kind)
            {
                case JobKind.Gather: return name.Contains("Mining") ? "Mine" : "Chop";
                case JobKind.Repair: return name.StartsWith("Waiting") ? "Wait" : "Hammer";
                case JobKind.Craft: return "Craft";
                case JobKind.Talk: return "Talk";
                case JobKind.Train: return "Train";
                case JobKind.Carry: return name.StartsWith("Collecting") ? null : "Place";
            }

            // the orders of the crisis windows: "Food court: Eat", "Rest court: Sleep", "War room: Final assault"
            if (name.EndsWith(": Eat")) return "Eat";
            if (name.EndsWith(": Nap") || name.EndsWith(": Sleep")) return "Rest";
            return name.Contains(": ") ? "Order" : null;
        }

        // ---------- Standing next to the tree ----------

        /// <summary>
        /// The character stops where the NavMesh ends, and that is too far for an axe.
        /// So the model alone takes the last steps. True while it is stepping.
        /// </summary>
        bool Approach(IJob job, float dt)
        {
            Vector3 wanted = Offset;                        // after the work he stays where he stands

            if (job != null && agent.Target is ChoppableTree)
            {
                Vector3 way = agent.Target.transform.position - agent.transform.position;
                way.y = 0f;
                wanted = way.normalized * Mathf.Clamp(way.magnitude - axeReach, 0f, 3f);
            }
            else if (job != null || agent.State != AgentState.Idle)
            {
                wanted = Vector3.zero;
            }

            float pace = job != null ? stepSpeed : 4f;
            Offset = Vector3.MoveTowards(Offset, wanted, pace * dt);

            transform.localPosition = basePosition;
            transform.position += Offset;
            return job != null && (Offset - wanted).sqrMagnitude > 0.01f;
        }

        // ---------- Choosing the animation ----------

        void Choose(IJob job, bool stepping, float dt)
        {
            if (speed > 0.25f)
            {
                once = null;
                if (speed > runFrom) Play("Run", Mathf.Clamp(speed / runSpeed, 0.7f, 1.6f));
                else Play("Walk", Mathf.Clamp(speed / walkSpeed, 0.6f, 1.6f));
                return;
            }

            if (stepping)
            {
                once = null;
                Play("Walk", stepSpeed / walkSpeed);
                return;
            }

            if (once != null)
            {
                onceLeft -= dt;
                if (onceLeft > 0f) return;
                once = null;
            }

            string clip = job != null ? ClipFor(job) : null;
            if (clip != null && anim[clip] != null)
            {
                Play(clip, 1f);
                return;
            }

            if (CurrentPhase == Phase.Night) Play("Rest", 1f);
            else if (IsTired) Play("Tired", 1f);
            else Play("Idle", 1f);
        }

        bool IsTired => VitalsManager.Instance != null && VitalsManager.Instance.Stamina(agent) < tiredBelow;

        void Play(string clip, float clipSpeed)
        {
            AnimationState state = anim[clip];
            if (state == null) return;

            state.speed = clipSpeed;
            anim.CrossFade(clip, Fade);
            Current = clip;
        }

        void PlayOnce(string clip)
        {
            AnimationState state = anim[clip];
            if (state == null) return;

            state.time = 0f;
            state.speed = 1f;
            anim.CrossFade(clip, 0.1f);
            Current = clip;
            once = clip;
            onceLeft = Mathf.Max(0.1f, state.length - Fade);
        }
    }
}
