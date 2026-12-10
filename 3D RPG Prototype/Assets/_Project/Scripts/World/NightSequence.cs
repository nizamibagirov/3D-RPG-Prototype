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

        GameManager game;
        DayCycleManager cycle;
        SunController sun;

        NightReport report;
        Step step;
        float time;                 // real seconds since the animation started
        bool reportShown;
        Vector2 scroll;

        GUIStyle titleStyle;
        GUIStyle richStyle;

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
            scroll = Vector2.zero;

            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();

            if (cameraFollow != null) cameraFollow.SetAerial(true);
            if (sun != null) sun.SetHourOverride(StartHour);

            Debug.Log("[NightSequence] Begin");
        }

        void Update()
        {
            if (step != Step.Running) return;

            time += Time.unscaledDeltaTime;
            if (sun != null) sun.SetHourOverride(Hour);

            // the battle happens in the middle of the night: stop and show the report
            if (report != null && report.raid && !reportShown && Progress >= Cfg.raidMomentInNight)
            {
                step = Step.Report;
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
        }

        /// <summary>The phase was changed from outside (the debug button): stop the animation.</summary>
        void OnPhaseChanged(Phase phase)
        {
            if (phase != Phase.Night && step != Step.Idle) EndPresentation();
        }

        // ---------- UI ----------

        void OnGUI()
        {
            if (step == Step.Idle) return;

            GUI.depth = -10;                    // above the other IMGUI panels

            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
                titleStyle.normal.textColor = Color.white;
                richStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            }

            // cinematic bars
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.88f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, BarHeight), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, Screen.height - BarHeight, Screen.width, BarHeight), Texture2D.whiteTexture);
            GUI.color = old;

            GUI.Label(new Rect(0f, 0f, Screen.width, BarHeight), $"Night   {FormatHour(Hour)}", titleStyle);

            if (step == Step.Running)
            {
                var skip = new Rect((Screen.width - 180f) * 0.5f, Screen.height - BarHeight + 18f, 180f, 34f);
                if (GUI.Button(skip, "Skip the night")) Skip();
            }
            else
            {
                DrawReport();
            }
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

        void DrawReport()
        {
            const float width = 640f;
            float height = Mathf.Min(Screen.height - 2f * BarHeight - 30f, 480f);
            var rect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

            GUILayout.BeginArea(rect, GUI.skin.box);

            GUILayout.Label("<b>Night raid report</b>", richStyle);

            string commander = string.IsNullOrEmpty(report.commanderName)
                ? "<color=#FFAA55>none (the soldiers fought at reduced strength)</color>"
                : report.commanderName;
            GUILayout.Label($"Raiders: <b>{report.enemies}</b>    Commander: {commander}", richStyle);

            string result = report.breached
                ? "<color=#FF6666><b>The raid broke through!</b></color>"
                : "<color=#7CFC7C><b>The raid was repelled.</b></color>";
            GUILayout.Label($"{result}    Soldiers lost: <b>{report.soldiersLost}</b>    Raiders killed: <b>{report.raidersKilled}</b>", richStyle);

            GUILayout.Space(6);

            scroll = GUILayout.BeginScrollView(scroll);
            foreach (NightReport.Line line in report.lines)
                GUILayout.Label($"<color={ColorOf(line.kind)}>- {line.text}</color>", richStyle);
            GUILayout.EndScrollView();

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Continue"))
            {
                reportShown = true;
                step = Step.Running;
            }

            GUILayout.EndArea();
        }
    }
}
