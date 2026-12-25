using UnityEngine;
using UnityEngine.AI;

namespace _3DRPGPrototype
{

    public enum AgentState { Idle, Moving, MovingToTarget, Working }

    [RequireComponent(typeof(NavMeshAgent))]
    public class CharacterAgent : MonoBehaviour
    {
        [Header("Identity")]
        [Tooltip("Unique save key. Two characters must never share the same id.")]
        [SerializeField] string characterId = "worker";
        [SerializeField] string displayName = "Worker";
        [Tooltip("Gives speed bonuses for some kinds of jobs. The numbers are in BalanceConfig")]
        [SerializeField] Specialty specialty = Specialty.None;

        [Header("Base work speed (1 = normal). The specialty multiplier is applied on top of it.")]
        public float workSpeed = 1f;

        Vector3 lastTargetPosition;                       // where the target was when the path was made
        NavMeshPath pathBuffer;

        NavMeshAgent nav;
        Interactable target;
        IJob job;
        float repathTimer;

        public string CharacterId => characterId;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? characterId : displayName;
        public Specialty CharacterSpecialty => specialty;
        public Inventory Inventory { get; private set; }

        public AgentState State { get; private set; } = AgentState.Idle;
        public IJob CurrentJob => job;
        public Interactable Target => target;             // what he goes to or works on (can be null)

        private void Awake()
        {
            nav = GetComponent<NavMeshAgent>();

            var gm = GameManager.Instance;
            if (gm == null || gm.State == null)
            {
                Debug.LogError("CharacterAgent: GameManager isnt ready");
                return;
            }

            Inventory = gm.State.GetCharacterInventory(characterId, gm.Config.characterInventorySlots);
        }

        /// <summary>Work speed for a kind of job: base speed times the specialty multiplier from the config.</summary>
        public float SpeedFor(JobKind kind)
        {
            var gm = GameManager.Instance;
            float multiplier = gm != null && gm.Config != null ? gm.Config.SpeedMultiplier(specialty, kind) : 1f;
            return workSpeed * multiplier;
        }

        /// <summary>Material cost multiplier for a kind of job (for example an engineer repairs cheaper).</summary>
        public float CostFor(JobKind kind)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.Config != null ? gm.Config.CostMultiplier(specialty, kind) : 1f;
        }

        /// <summary>Success chance bonus for a kind of job (for example a diplomat persuades better).</summary>
        public float ChanceBonusFor(JobKind kind)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.Config != null ? gm.Config.ChanceBonus(specialty, kind) : 0f;
        }

        /// <summary>Trade price bonus for a kind of job (for example a diplomat trades at better prices).</summary>
        public float PriceBonusFor(JobKind kind)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.Config != null ? gm.Config.TradePriceBonus(specialty, kind) : 0f;
        }

        /// <summary>Daily trade limit bonus for a kind of job.</summary>
        public float LimitBonusFor(JobKind kind)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.Config != null ? gm.Config.TradeLimitBonus(specialty, kind) : 0f;
        }

        // Commands from outside

        /// <summary>Puts the character at a place at once (used when a game is loaded).</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            CancelCurrent();

            if (nav != null && nav.enabled) nav.Warp(position);
            else transform.position = position;

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            State = AgentState.Idle;
        }

        public void MoveTo(Vector3 point)
        {
            CancelCurrent();

            if(NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                nav.SetDestination(hit.position);
                State = AgentState.Moving;
            }
        }

        public void Interact(Interactable interactable)
        {
            CancelCurrent();
            target = interactable;
            lastTargetPosition = interactable.transform.position;

            SetDestinationNear(lastTargetPosition);
            State = AgentState.MovingToTarget;
        }

        static bool IsDay
        {
            get
            {
                GameManager gm = GameManager.Instance;
                return gm != null && gm.State != null && gm.State.phase == Phase.Day;
            }
        }

        // ----------- Every frame -----------
        private void Update()
        {
            // the time stands still in the morning and at night, so nobody walks or works then
            bool frozen = !IsDay;
            if (nav.isOnNavMesh && nav.isStopped != frozen) nav.isStopped = frozen;
            if (frozen) return;

            switch (State)
            {
                case AgentState.Moving:
                    if (HasArrived()) State = AgentState.Idle;
                    break;

                case AgentState.MovingToTarget:
                    if (target == null)
                    {
                        // target was destroyed (for example chopped by someone else)
                        StopMoving();
                        State = AgentState.Idle;
                    }
                    else if (FlatDistanceTo(target.transform.position) <= target.interactDistance)
                    {
                        StartJob();
                    }
                    else
                    {
                        // buildings never move: a new path is needed only when the target has moved (another character)
                        if ((target.transform.position - lastTargetPosition).sqrMagnitude > 0.25f)
                        {
                            lastTargetPosition = target.transform.position;
                            SetDestinationNear(lastTargetPosition);
                        }
                        else if (HasArrived())
                        {
                            // reached the end of the path but still too far: give up
                            StopMoving();
                            target = null;
                            State = AgentState.Idle;
                        }
                    }
                    break;

                case AgentState.Working:

                    // the target may be destroyed by someone else (for example the tree was already chopped)
                    if (target == null)
                    {
                        job.Cancel();
                        job = null;
                        State = AgentState.Idle;
                        break;
                    }

                    job.Tick(Time.deltaTime);
                    if(job.IsDone)
                    {
                        job = null;
                        target = null;
                        State = AgentState.Idle;
                    }
                    break;
            }
        }

        // ----------- Helpers -----------

        void StartJob()
        {
            StopMoving();
            FaceTarget();

            job = target.CreateJob(this);
            if (job == null)
            {
                // the target had no job for this character
                target = null;
                State = AgentState.Idle;
                return;
            }

            job.Begin(this);
            State = AgentState.Working;
        }

        void CancelCurrent()
        {
            job?.Cancel();
            job = null;
            target = null;
            StopMoving();
            State = AgentState.Idle;
        }

        void SetDestinationNear(Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 5f, NavMesh.AllAreas)) return;

            // 1) the closest NavMesh point to the target, if the agent can really walk there
            if (IsReachable(hit.position))
            {
                nav.SetDestination(hit.position);
                return;
            }

            // 2) it is an unreachable island (a roof, a fenced corner): look around the target for a point we can reach
            float[] radii = { 2f, 3.5f, 5f };
            foreach (float radius in radii)
            {
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI * 2f / 12f;
                    Vector3 probe = position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;

                    if (NavMesh.SamplePosition(probe, out NavMeshHit ring, 1.5f, NavMesh.AllAreas) && IsReachable(ring.position))
                    {
                        nav.SetDestination(ring.position);
                        return;
                    }
                }
            }

            // 3) nothing reachable was found: go as close as possible
            nav.SetDestination(hit.position);
        }

        bool IsReachable(Vector3 point)
        {
            if (pathBuffer == null) pathBuffer = new NavMeshPath();

            return nav.CalculatePath(point, pathBuffer) && pathBuffer.status == NavMeshPathStatus.PathComplete;
        }

        void StopMoving()
        {
            if (nav.isOnNavMesh) nav.ResetPath();
        }

        bool HasArrived()
        {
            return !nav.pathPending && nav.remainingDistance <= nav.stoppingDistance + 0.05f;
        }

        float FlatDistanceTo(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;                                   // ignore height
            return d.magnitude;
        }

        void FaceTarget()
        {
            Vector3 d = target.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
