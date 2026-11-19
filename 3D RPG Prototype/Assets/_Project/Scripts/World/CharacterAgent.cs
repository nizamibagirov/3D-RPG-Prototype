using Mono.Cecil;
using UnityEngine;
using UnityEngine.AI;

namespace _3DRPGPrototype
{

    public enum AgentState { Idle, Moving, MovingToTarget, Working }

    [RequireComponent(typeof(NavMeshAgent))]
    public class CharacterAgent : MonoBehaviour
    {
        [Header("ID")]
        [SerializeField] string characterId = "hero";

        [Header("Work Speed (1 = Normal, works from different speciality - lower speed")]
        public float workSpeed = 1f;

        [Header("Inventory")]
        public Inventory Inventory { get; private set; }

        NavMeshAgent nav;
        Interactable target;
        IJob job;

        public AgentState State { get; private set; } = AgentState.Idle;
        public IJob CurrentJob => job;

        public string CharacterId => characterId;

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

        // Orders from different scripts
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

            if (NavMesh.SamplePosition(interactable.transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                nav.SetDestination(hit.position);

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
                        StopMoving();
                        State = AgentState.Idle;
                    }
                    else if (FlatDistanceTo(target.transform.position) <= target.interactDistance)
                    {
                        StartJob();
                    }
                    break;

                case AgentState.Working:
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

        // ----------- Inside helper methods -----------

        void StartJob()
        {
            StopMoving();
            FaceTarget();

            job = target.CreateJob(this);
            if (job == null)
            {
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
            d.y = 0f;       //Ignore height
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
