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

        const float RepathInterval = 0.25f;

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

        // Commands from outside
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
            repathTimer = RepathInterval;

            SetDestinationNear(interactable.transform.position);
            State = AgentState.MovingToTarget;
        }

        // ----------- Every frame -----------
        private void Update()
        {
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
                        repathTimer -= Time.deltaTime;
                        if (repathTimer <= 0f)
                        {
                            // the target may have moved (another character), refresh the pat
                            repathTimer = RepathInterval;
                            SetDestinationNear(target.transform.position);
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
            // the target's center can be outside the NavMesh, so use the nearest walkable point
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                nav.SetDestination(hit.position);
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
