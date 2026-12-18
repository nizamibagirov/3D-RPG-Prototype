using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The night presentation: aerial camera, accelerated clock (21:00 -> 06:00), the sun rises.
    /// If there was a raid the animation stops in the middle of the night and shows the battle report.
    /// When it ends the morning starts.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class NightSequence : MonoBehaviour
    {
        public static NightSequence Instance { get; private set; }

        /// <summary>True during the whole night animation (the clicks in the world are ignored).</summary>
        public static bool Blocking => Instance != null && Instance.step != Step.Idle;

        enum Step { Idle, Running, Report }

        const float StartHour = 21f;
        const float EndHour = 30f;          // 6:00 of the next morning

        const float BarHeight = 70f;

        [SerializeField] CameraFollow cameraFollow;
        [SerializeField] NightSequenceView viewPrefab;

        GameManager game;
        DayCycleManager cycle;
        SunController sun;
        NightSequenceView view;

        NightReport report;
        Step step;
        float time;                 // real seconds since the animation started
        bool reportShown;

        readonly StringBuilder text = new StringBuilder();

        BalanceConfig Cfg => game.Config;
        float Duration => Mathf.Max(2f, Cfg.nightSequenceSeconds);
        float Progress => Mathf.Clamp01(time / Duration);
        float Hour => Mathf.Lerp(StartHour, EndHour, Progress);

        private void Awake()
        {
            Instance = this;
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
                view.continueButton.onClick.AddListener(OnContinue);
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
            if (Instance == this) Instance = null;
        }

        /// <summary>Called by the NightManager when the night is confirmed.</summary>
        public void Begin(NightReport nightReport)
        {
            report = nightReport;
            step = Step.Running;
            time = 0f;
            reportShown = false;

            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();

            if (cameraFollow != null) cameraFollow.SetAerial(true);
            if (sun != null) sun.SetHourOverride(StartHour);

            if (view != null)
            {
                view.gameObject.SetActive(true);
                view.transform.SetAsLastSibling();
                view.reportPanel.SetActive(false);
                view.skipButton.gameObject.SetActive(true);
                UpdateHourLabel();
            }

            Debug.Log("[NightSequence] Begin");
        }

        void Update()
        {
            if (step != Step.Running) return;

            time += Time.unscaledDeltaTime;
            if (sun != null) sun.SetHourOverride(Hour);
            UpdateHourLabel();

            // the battle happens in the middle of the night: stop and show the report
            if (report != null && report.raid && !reportShown && Progress >= Cfg.raidMomentInNight)
            {
                step = Step.Report;
                ShowReport();
                return;
            }

            if (time >= Duration) Finish();
        }

        void Skip()
        {
            // skipping never hides the battle report
            if (report != null && report.raid && !reportShown)
                time = Mathf.Max(time, Duration * Cfg.raidMomentInNight);
            else
                time = Duration;
        }

        void OnContinue()
        {
            reportShown = true;
            step = Step.Running;

            if (view != null)
            {
                view.reportPanel.SetActive(false);
                view.skipButton.gameObject.SetActive(true);
            }
        }

        void Finish()
        {
            NightReport finished = report;
            EndPresentation();

            if (finished != null && !finished.raid)
                GameMessages.Show("A quiet night passed. The sun rises.", MessageKind.Info);

            cycle.NextPhase();          // Night -> next day, Morning (the MorningWindow opens)
        }

        void EndPresentation()
        {
            step = Step.Idle;
            if (sun != null) sun.ClearHourOverride();
            if (cameraFollow != null) cameraFollow.SetAerial(false);
            if (view != null) view.gameObject.SetActive(false);
        }

        /// <summary>The phase was changed from outside (the debug button): stop the animation.</summary>
        void OnPhaseChanged(Phase phase)
        {
            if (phase != Phase.Night && step != Step.Idle) EndPresentation();
        }

        // ---------- UI ----------

        void UpdateHourLabel()
        {
            if (view != null) UIHelper.SetText(view.hourLabel, $"Night   {FormatHour(Hour)}");
        }

        static string FormatHour(float hour)
        {
            hour %= 24f;
            int h = Mathf.FloorToInt(hour);
            int m = Mathf.FloorToInt((hour - h) * 60f);
            return $"{h:00}:{m:00}";
        }

        static string ColorOf(MessageKind kind)
        {
            switch (kind)
            {
                case MessageKind.Success: return "#7CFC7C";
                case MessageKind.Warning: return "#FFAA55";
                default: return "#FFFFFF";
            }
        }

        void ShowReport()
        {
            // without the view there is nobody to press "Continue"
            if (view == null || report == null)
            {
                OnContinue();
                return;
            }

            string commander = string.IsNullOrEmpty(report.commanderName)
                ? "<color=#FFAA55>none (the soldiers fought at reduced strength)</color>"
                : report.commanderName;
            view.reportSummary.text = $"Raiders: <b>{report.enemies}</b>    Commander: {commander}";

            string result = report.breached
                ? "<color=#FF6666><b>The raid broke through!</b></color>"
                : "<color=#7CFC7C><b>The raid was repelled.</b></color>";
            view.reportResult.text = $"{result}    Soldiers lost: <b>{report.soldiersLost}</b>    Raiders killed: <b>{report.raidersKilled}</b>";

            text.Clear();
            foreach (NightReport.Line line in report.lines)
                text.AppendLine($"<color={ColorOf(line.kind)}>- {line.text}</color>");
            view.reportLines.text = text.ToString().TrimEnd();

            view.skipButton.gameObject.SetActive(false);
            view.reportPanel.SetActive(true);

            Canvas.ForceUpdateCanvases();
            view.reportScroll.verticalNormalizedPosition = 1f;      // start from the first line
        }
    }
}
