using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The night presentation: aerial camera, accelerated clock (21:00 -> 06:00), the sun rises.
    /// Nothing else is on the screen: only the button that skips the night.
    /// When it ends the morning starts, and the MorningWindow tells what happened.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class NightSequence : MonoBehaviour
    {
        public static NightSequence Instance { get; private set; }

        /// <summary>True during the whole night animation (the clicks in the world are ignored).</summary>
        public static bool Blocking => Instance != null && Instance.step != Step.Idle;

        enum Step { Idle, Running }

        const float StartHour = 21f;
        const float EndHour = 30f;          // 6:00 of the next morning

        [SerializeField] CameraFollow cameraFollow;
        [SerializeField] NightSequenceView viewPrefab;

        GameManager game;
        DayCycleManager cycle;
        SunController sun;
        NightSequenceView view;

        Step step;
        float time;                 // real seconds since the animation started

        BalanceConfig Cfg => game.Config;
        float Duration => Mathf.Max(2f, Cfg.nightSequenceSeconds);
        float Progress => Mathf.Clamp01(time / Duration);
        float Hour => Mathf.Lerp(StartHour, EndHour, Progress);

        private void Awake()
        {
            Instance = this;
            BuildingLabel.HideAll = false;
        }

        private void Start()
        {
            game = GetComponent<GameManager>();
            cycle = GetComponent<DayCycleManager>();
            sun = GetComponent<SunController>();

            if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow>();

            if (viewPrefab != null && HudRoot.Instance != null && HudRoot.Instance.modalContainer != null)
            {
                view = Instantiate(viewPrefab, HudRoot.Instance.modalContainer);
                view.skipButton.onClick.AddListener(Skip);
                view.gameObject.SetActive(false);
            }
            else
            {
                Debug.LogError("NightSequence: the view prefab is not assigned or the HudRoot has no Modal Container.");
            }

            GameEvents.OnPhaseChanged += OnPhaseChanged;
        }

        private void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            BuildingLabel.HideAll = false;
            if (Instance == this) Instance = null;
        }

        /// <summary>Called by the NightManager when the night is confirmed.</summary>
        public void Begin()
        {
            step = Step.Running;
            time = 0f;

            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();
            if (TransferWindow.Instance != null) TransferWindow.Instance.Close();

            HideScreen(true);

            if (cameraFollow != null) cameraFollow.SetAerial(true);
            if (sun != null) sun.SetHourOverride(StartHour);

            if (view != null)
            {
                view.gameObject.SetActive(true);
                view.transform.SetAsLastSibling();
            }

            Debug.Log("[NightSequence] Begin");
        }

        void Update()
        {
            if (step != Step.Running) return;

            time += Time.unscaledDeltaTime;
            if (sun != null) sun.SetHourOverride(Hour);

            if (time >= Duration) Finish();
        }

        void Skip()
        {
            if (step == Step.Running) Finish();
        }

        void Finish()
        {
            EndPresentation();
            cycle.NextPhase();          // Night -> next day, Morning (the MorningWindow opens)
        }

        void EndPresentation()
        {
            step = Step.Idle;
            if (sun != null) sun.ClearHourOverride();
            if (cameraFollow != null) cameraFollow.SetAerial(false);
            if (view != null) view.gameObject.SetActive(false);
            HideScreen(false);
        }

        /// <summary>The phase was changed from outside (the debug button): stop the animation.</summary>
        void OnPhaseChanged(Phase phase)
        {
            if (phase != Phase.Night && step != Step.Idle) EndPresentation();
        }

        /// <summary>No panels, no texts above the characters and no names above the buildings.</summary>
        static void HideScreen(bool hidden)
        {
            if (HudRoot.Instance != null) HudRoot.Instance.SetHidden(hidden);
            BuildingLabel.HideAll = hidden;
        }
    }
}
