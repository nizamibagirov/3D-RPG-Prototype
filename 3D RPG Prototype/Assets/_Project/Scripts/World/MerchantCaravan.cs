using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The merchant caravan. Every few days it comes into the village through the entry point, stops at the stops
    /// (and trades there), and leaves through the exit point in the evening. It both buys and sells.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class MerchantCaravan : TradeStation
    {
        enum Mode { Away, ToStop, Waiting, Leaving }

        [Header("Route (empty objects on the NavMesh; the gates can be used")]
        [SerializeField] Transform entry;
        [SerializeField] Transform exit;
        [SerializeField] List<Transform> stops = new List<Transform>();

        [Header("Visits")]
        [SerializeField, Min(1)] int visitEveryDays = 3;
        [Tooltip("How long the merchant waits at every stop, as a share of the day")]
        [SerializeField, Range(0.02f, 0.5f)] float stopDayFraction = 0.15f;
        [SerializeField, Min(0.5f)] float arriveDistance = 1.5f;
        [Tooltip("A leg of the road that takes longer than this share of the day is cut short (a stuck merchant")]
        [SerializeField, Range(0.05f, 0.5f)] float legTimeoutDayFraction = 0.15f;

        NavMeshAgent nav;
        Renderer[] renderers;
        Collider[] colliders;

        Mode mode = Mode.Away;
        int stopIndex;
        float waitLeft;
        float legTimer;

        float LegTimeout => Cfg.dayDuration * legTimeoutDayFraction;

        void Reset()
        {
            displayName = "Merchant";
            interactDistance = 3f;
            stationId = "merchant";
        }

        void Awake()
        {
            nav = GetComponent<NavMeshAgent>();
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        void Start()
        {
            if (entry == null || exit == null || stops.Count == 0)
                Debug.LogWarning("MerchantCaravan: Entry, Exit and at least one Stop must be assigned, the merchant will not come.");

            SetPresent(false);
            GameEvents.OnPhaseChanged += OnPhaseChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
        }

        // ---------- Schedule ----------
        void OnPhaseChanged(Phase phase)
        {
            switch (phase)
            {
                case Phase.Day:
                    TryArrive();
                    break;

                case Phase.Evening:
                    if (mode != Mode.Away && mode != Mode.Leaving) BeginLeaving();
                    break;

                default:
                    // the night and the morning: nobody stays in the village
                    if (mode != Mode.Away) Depart();
                    break;
            }
        }

        void TryArrive()
        {
            if (entry == null || exit == null || stops.Count == 0) return;
            if (State.day - State.lastMerchantDay < visitEveryDays) return;

            State.lastMerchantDay = State.day;

            transform.position = entry.position;
            SetPresent(true);
            nav.Warp(entry.position);

            stopIndex = 0;
            GoTo(stops[0], Mode.ToStop);

            Debug.Log($"[Merchant] Arrived on day {State.day}");
            GameMessages.Show($"A merchant caravan entered the village through {entry.name}", MessageKind.Info);
        }

        // ---------- Movement ----------
        void GoTo(Transform point, Mode newMode)
        {
            mode = newMode;
            legTimer = 0f;

            if (NavMesh.SamplePosition(point.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                nav.SetDestination(hit.position);
            else
                Debug.LogWarning($"MerchantCaravan: '{point.name}' is not near the NavMesh.");
        }

        bool Reached(Transform point)
        {
            if (nav.pathPending) return false;

            Vector3 d = point.position - transform.position;
            d.y = 0f;
            return d.magnitude <= arriveDistance;
        }

        void Update()
        {
            if (mode == Mode.Away) return;

            switch (mode)
            {
                case Mode.ToStop:
                    legTimer += Time.deltaTime;
                    if (Reached(stops[stopIndex]) || legTimer > LegTimeout) StartWaiting();
                    break;

                case Mode.Waiting:
                    waitLeft -= Time.deltaTime;
                    if (waitLeft <= 0f) NextStop();
                    break;

                case Mode.Leaving:
                    legTimer += Time.deltaTime;
                    if (Reached(exit) || legTimer > LegTimeout) Depart();
                    break;
            }
        }

        void StartWaiting()
        {
            nav.ResetPath();
            mode = Mode.Waiting;
            waitLeft = Cfg.dayDuration * stopDayFraction;

            Debug.Log($"[Merchant] Stopped at {stops[stopIndex].name}");
            GameMessages.Show($"The merchant stopped at {stops[stopIndex].name}. Right-click him to trade", MessageKind.Info);
        }

        void NextStop()
        {
            stopIndex++;

            if (stopIndex >= stops.Count) BeginLeaving();
            else GoTo(stops[stopIndex], Mode.ToStop);
        }

        void BeginLeaving()
        {
            GoTo(exit, Mode.Leaving);
            GameMessages.Show($"The merchant is leaving through {exit.name}", MessageKind.Info);
        }

        void Depart()
        {
            mode = Mode.Away;
            if (nav.isOnNavMesh) nav.ResetPath();
            SetPresent(false);

            Debug.Log("[Merchant] Left the village");
        }

        /// <summary>Shows or hides the merchant. The object itself stays active so that Update keeps running.</summary>
        void SetPresent(bool present)
        {
            foreach (Renderer r in renderers) r.enabled = present;
            foreach (Collider c in colliders) c.enabled = present;
            nav.enabled = present;
        }

        // ---------- Trade ----------
        protected override bool CanTradeNow()
        {
            return mode == Mode.Waiting;
        }

        protected override string UnavailableReason()
        {
            if (mode != Mode.Waiting) return "The merchant is on the road. Wait until he stops.";
            return base.UnavailableReason();
        }

        protected override string WindowHeader()
        {
            return $"{base.WindowHeader()}    The merchant leaves this stop in <b>{Mathf.Max(0f, waitLeft):0}</b> s";
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            if (mode == Mode.Waiting)
                return $"<b>{displayName}</b>\nLeaves this stop in {Mathf.Max(0f, waitLeft):0} s\nRight-click to trade";

            return $"<b>{displayName}</b>\nOn the road";
        }
    }
}
