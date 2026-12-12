using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>One stage of the bridge reconstruction.</summary>
    [System.Serializable]
    public class BridgeStage
    {
        public string name = "Stage";
        [Tooltip("The work as a share of a day for a crew of normal speed (0.25 = a quarter of the day)")]
        [Range(0.02f, 2f)] public float dayShare = 0.25f;
        [Tooltip("Materials taken from the village STORAGE when the stage starts")]
        public ItemAmount[] cost;
        [Tooltip("Shown when this stage is finished (can be empty)")]
        public GameObject visual;
    }

    /// <summary>
    /// The broken bridge. Rebuilding it takes several stages. Every stage needs a full crew (3 characters):
    /// each character who interacts joins the crew and waits (1/3, 2/3, 3/3); when the crew is complete the work begins.
    /// The materials come from the storage, an engineer in the crew makes them cheaper.
    /// </summary>
    public class BridgeBuilding : Interactable
    {
        public static BridgeBuilding Instance { get; private set; }

        [SerializeField, Range(2, 5)] int requiredWorkers = 3;
        [SerializeField] List<BridgeStage> stages = new List<BridgeStage>();

        [Header("Look")]
        [Tooltip("The broken parts: hidden whent he bridge is complete")]
        [SerializeField] GameObject[] hideWhenBuilt;
        [Tooltip("Shown only when the bridge is complete (a finished deck, a gate...")]
        [SerializeField] GameObject[] showWhenBuilt;

        readonly List<CharacterAgent> crew = new List<CharacterAgent>();

        GameState State => GameManager.Instance.State;
        BalanceConfig Cfg => GameManager.Instance.Config;
        BridgeState Bridge => State.bridge;

        public int StageCount => stages.Count;
        public int RequiredWorkers => requiredWorkers;
        public int CrewCount => crew.Count;
        public bool Built => Bridge.built;

        BridgeStage CurrentStage => Bridge.stage < stages.Count ? stages[Bridge.stage] : null;
        public string CurrentStageName => CurrentStage != null ? CurrentStage.name : "";

        /// <summary>True while the full crew is working (the work is paid and the crew is complete).</summary>
        public bool IsWorking => !Built && crew.Count >= requiredWorkers && Bridge.paid;

        float RequiredWork
        {
            get
            {
                BridgeStage s = CurrentStage;
                return s == null ? 1f : Cfg.dayDuration * s.dayShare * requiredWorkers;
            }
        }

        public float StageProgress01 => Built ? 1f : Mathf.Clamp01(Bridge.progress / RequiredWork);

        void Reset()
        {
            displayName = "Bridge";
            interactDistance = 4f;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            ApplyVisual();
        }

        // ---------- The crew ----------
        public bool IsInCrew(CharacterAgent agent) => crew.Contains(agent);

        public void Join(CharacterAgent agent)
        {
            if (crew.Contains(agent) || crew.Count >= requiredWorkers) return;

            crew.Add(agent);
            Debug.Log($"[Bridge] {agent.DisplayName} joined the crew ({crew.Count}/{requiredWorkers})");
            GameMessages.Show($"{agent.DisplayName} joined the bridge crew ({crew.Count}/{requiredWorkers})", MessageKind.Info);

            if (crew.Count >= requiredWorkers)
                GameMessages.Show("The crew is complete! The work begins.", MessageKind.Success);
        }

        public void Leave(CharacterAgent agent, bool announce)
        {
            if (!crew.Remove(agent)) return;

            if (announce)
                GameMessages.Show($"{agent.DisplayName} left the bridge crew ({crew.Count}/{requiredWorkers})", MessageKind.Warning);
        }

        void ReleaseCrew(string message)
        {
            crew.Clear();       // the jobs notice it and finish
            if (message != null) GameMessages.Show(message, MessageKind.Warning);
        }

        // ---------- The work ----------
        public void AddWork(float amount)
        {
            if (IsWorking) Bridge.progress += amount;
        }

        void Update()
        {
            if (State == null || Built || crew.Count == 0) return;

            // the work is done in the daylight only (the progress is kept)
            if (State.phase != Phase.Day)
            {
                ReleaseCrew("The work on the bridge stops for the night. The progress is kept.");
                return;
            }

            if (crew.Count < requiredWorkers) return;

            // the crew is complete: pay the materials once per stage
            if (!Bridge.paid && !TryPay())
            {
                ReleaseCrew("The crew was dismissed: the storage does not have the materials.");
                return;
            }

            if (Bridge.progress >= RequiredWork) CompleteStage();
        }

        /// <summary>The lowest cost multiplier in the crew (an engineer makes the materials cheaper).</summary>
        float CrewCostMultiplier()
        {
            float multiplier = 1f;
            foreach (CharacterAgent a in crew) multiplier = Mathf.Min(multiplier, a.CostFor(JobKind.Repair));
            return multiplier;
        }

        static int Amount(ItemAmount entry, float multiplier)
        {
            return Mathf.Max(1, Mathf.RoundToInt(entry.amount * multiplier));
        }

        bool HasMaterials(float multiplier, out string missing)
        {
            var sb = new StringBuilder();
            bool enough = true;

            BridgeStage stage = CurrentStage;
            if (stage != null && stage.cost != null)
            {
                foreach (ItemAmount entry in stage.cost)
                {
                    if (entry.item == null) continue;

                    int need = Amount(entry, multiplier);
                    int have = State.storage.CountOf(entry.item.id);
                    if (have >= need) continue;

                    enough = false;
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append($"{need - have} {entry.item.displayName}");
                }
            }

            missing = sb.ToString();
            return enough;
        }

        bool TryPay()
        {
            float multiplier = CrewCostMultiplier();

            if (!HasMaterials(multiplier, out string missing))
            {
                GameMessages.Show($"Bridge: the storage is missing {missing}", MessageKind.Warning);
                return false;
            }

            BridgeStage stage = CurrentStage;
            if (stage != null && stage.cost != null)
            {
                foreach (ItemAmount entry in stage.cost)
                {
                    if (entry.item != null) State.storage.Remove(entry.item.id, Amount(entry, multiplier));
                }
            }

            Bridge.paid = true;
            Debug.Log($"[Bridge] Stage '{CurrentStageName}' paid (cost multiplier {multiplier:0.##})");
            return true;
        }

        void CompleteStage()
        {
            string finished = CurrentStageName;

            Bridge.stage++;
            Bridge.progress = 0f;
            Bridge.paid = false;
            ReleaseCrew(null);

            if (Bridge.stage >= stages.Count)
            {
                Bridge.built = true;
                Debug.Log("[Bridge] Rebuilt!");
                GameMessages.Show("The bridge is rebuilt! The way to the enemy village is open.", MessageKind.Success);
            }
            else
            {
                Debug.Log($"[Bridge] Stage '{finished}' finished");
                GameMessages.Show($"Bridge: {finished} finished ({Bridge.stage}/{stages.Count}). Next: {CurrentStageName}", MessageKind.Success);
            }

            ApplyVisual();
        }

        void ApplyVisual()
        {
            int done = Built ? stages.Count : Bridge.stage;

            for (int i = 0; i < stages.Count; i++)
            {
                if (stages[i].visual != null) stages[i].visual.SetActive(i < done);
            }

            foreach (GameObject go in hideWhenBuilt)
                if (go != null) go.SetActive(!Built);

            foreach (GameObject go in showWhenBuilt)
                if (go != null) go.SetActive(Built);
        }

        // ---------- Interaction ----------
        public override IJob CreateJob(CharacterAgent agent)
        {
            if (stages.Count == 0)
            {
                Debug.LogError("BridgeBuilding: there are no stages.");
                return null;
            }

            if (Built)
            {
                GameMessages.Show("The bridge is already rebuilt");
                return null;
            }

            if (State.phase != Phase.Day)
            {
                GameMessages.Show("The bridge can only be built during the day", MessageKind.Warning);
                return null;
            }

            if (crew.Contains(agent))
            {
                GameMessages.Show($"{agent.DisplayName} is already in the crew");
                return null;
            }

            if (crew.Count >= requiredWorkers)
            {
                GameMessages.Show("The crew is already complete and at work");
                return null;
            }

            // do not let anybody wait for a stage that cannot even start
            if (!Bridge.paid)
            {
                float multiplier = Mathf.Min(CrewCostMultiplier(), agent.CostFor(JobKind.Repair));
                if (!HasMaterials(multiplier, out string missing))
                {
                    GameMessages.Show($"The storage is missing {missing} for '{CurrentStageName}'", MessageKind.Warning);
                    return null;
                }
            }

            return new CrewJob(this);
        }

        /// <summary>
        /// A character in the crew. It waits until the crew is complete, then adds its work (speed of its specialty).
        /// It ends when the stage is finished, the crew is dismissed or the character is sent away.
        /// </summary>
        class CrewJob : IJob
        {
            readonly BridgeBuilding site;
            CharacterAgent agent;

            public CrewJob(BridgeBuilding site)
            {
                this.site = site;
            }

            public string Name => site.IsWorking
                ? $"Building the bridge: {site.CurrentStageName}"
                : $"Waiting for the crew ({site.CrewCount}/{site.RequiredWorkers})";

            public JobKind Kind => JobKind.Repair;
            public float Progress => site.StageProgress01;
            public bool IsDone { get; private set; }

            public void Begin(CharacterAgent a)
            {
                agent = a;
                site.Join(a);
            }

            public void Tick(float deltaTime)
            {
                if (IsDone) return;

                if (!site.IsInCrew(agent))
                {
                    IsDone = true;
                    return;
                }

                if (site.IsWorking) site.AddWork(deltaTime * agent.SpeedFor(JobKind.Repair));
            }

            public void Cancel()
            {
                if (!IsDone) site.Leave(agent, true);
                IsDone = true;
            }
        }

        // ---------- Hover ----------
        public override string GetHoverText(CharacterAgent viewer)
        {
            if (Built) return $"<b>{displayName}</b> <color=#88ff88>(rebuilt)</color>\nThe way to the enemy village is open";

            var sb = new StringBuilder();
            sb.Append($"<b>{displayName}</b> <color=#ff6666>(broken)</color>");

            if (stages.Count == 0) return sb.ToString();

            sb.Append($"\nStage {Mathf.Min(Bridge.stage + 1, stages.Count)}/{stages.Count}: {CurrentStageName}");

            if (Bridge.progress > 0f || Bridge.paid) sb.Append($" ({StageProgress01:P0})");

            sb.Append($"\nCrew: <b>{crew.Count}/{requiredWorkers}</b>");
            if (crew.Count > 0)
            {
                var names = new List<string>();
                foreach (CharacterAgent a in crew) names.Add(a.DisplayName);
                sb.Append($" ({string.Join(", ", names)})");
            }

            // the materials (from the storage; paid once per stage)
            BridgeStage stage = CurrentStage;
            float multiplier = CrewCostMultiplier();
            if (viewer != null && !crew.Contains(viewer)) multiplier = Mathf.Min(multiplier, viewer.CostFor(JobKind.Repair));

            if (Bridge.paid)
            {
                sb.Append("\nMaterials: paid");
            }
            else if (stage != null && stage.cost != null && stage.cost.Length > 0)
            {
                sb.Append("\nMaterials (from the storage):");
                foreach (ItemAmount entry in stage.cost)
                {
                    if (entry.item == null) continue;

                    int need = Amount(entry, multiplier);
                    int have = State.storage.CountOf(entry.item.id);
                    string color = have >= need ? "#88ff88" : "#ff6666";
                    sb.Append($"\n  <color={color}>{entry.item.displayName}: {have}/{need}</color>");
                }

                if (multiplier < 1f) sb.Append("\n  <color=#88ff88>An engineer makes the materials cheaper</color>");
            }

            if (stage != null)
            {
                float seconds = Cfg.dayDuration * stage.dayShare;
                sb.Append($"\nWork: {seconds:0} s for a normal crew (faster with an engineer)");
            }

            sb.Append(viewer != null ? "\nRight-click to join the crew" : "\nSelect a character to join the crew");
            return sb.ToString();
        }
    }
}
