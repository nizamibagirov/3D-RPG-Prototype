using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The morning: what happened at night, how the village is doing, and the decisions of the day.
    /// It opens once every morning and cannot be closed: the only way out is "Start the day".
    /// The number of conscripts is chosen here and nowhere else.
    /// </summary>
    public class MorningWindow : MonoBehaviour
    {
        public static MorningWindow Instance { get; private set; }

        /// <summary>True while the window is open (the clicks in the world are ignored).</summary>
        public static bool PointerOver => Instance != null && Instance.isOpen;

        [SerializeField] MorningPanelView panelPrefab;

        // inks that can be read on parchment
        const string GoodInk = "#3F7327";
        const string WarnInk = "#95520F";
        const string BadInk = "#AB2F24";
        static readonly Color Ink = new Color32(0x3A, 0x26, 0x14, 255);
        static readonly Color Good = new Color32(0x3F, 0x73, 0x27, 255);
        static readonly Color Bad = new Color32(0xAB, 0x2F, 0x24, 255);

        MorningPanelView view;
        GameManager game;
        PopulationManager population;
        EconomyManager economy;
        MilitaryManager military;
        BuildingManager buildings;
        UnrestManager unrest;
        NightManager night;

        bool isOpen;
        float nextRefresh;
        readonly List<HudChip> productionChips = new List<HudChip>();
        readonly StringBuilder text = new StringBuilder();

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            game = GameManager.Instance;
            if (panelPrefab == null || game == null || HudRoot.Instance == null || HudRoot.Instance.modalContainer == null)
            {
                Debug.LogError("MorningWindow: the panel prefab is not assigned or the HudRoot has no Modal Container. " +
                               "Run Tools > Village > UI > Put New Day And Night Into The Game.");
                enabled = false;
                return;
            }

            population = game.GetComponent<PopulationManager>();
            economy = game.GetComponent<EconomyManager>();
            military = game.GetComponent<MilitaryManager>();
            buildings = game.GetComponent<BuildingManager>();
            unrest = game.GetComponent<UnrestManager>();
            night = game.GetComponent<NightManager>();

            view = Instantiate(panelPrefab, HudRoot.Instance.modalContainer);
            view.productionTemplate.gameObject.SetActive(false);
            view.conscripts.wholeNumbers = true;
            view.conscripts.onValueChanged.AddListener(OnConscriptsChanged);
            view.startButton.onClick.AddListener(OnStartDay);
            view.gameObject.SetActive(false);

            GameEvents.OnPhaseChanged += OnPhaseChanged;

            // the first morning of the game may already have started
            if (game.State != null && game.State.phase == Phase.Morning) Open();
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            if (Instance == this) Instance = null;
        }

        void OnPhaseChanged(Phase phase)
        {
            if (phase == Phase.Morning) Open();
            else Close();
        }

        void Open()
        {
            if (view == null || isOpen) return;
            isOpen = true;

            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();
            if (TransferWindow.Instance != null) TransferWindow.Instance.Close();

            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();
            ShowNight();
            Refresh();
        }

        void Close()
        {
            isOpen = false;
            if (view != null) view.gameObject.SetActive(false);
        }

        void OnStartDay()
        {
            if (!isOpen) return;

            DayCycleManager cycle = game.GetComponent<DayCycleManager>();
            if (cycle != null && game.State.phase == Phase.Morning) cycle.NextPhase();     // the phase event closes the window
        }

        void OnConscriptsChanged(float value)
        {
            if (!isOpen || population == null) return;

            int target = Mathf.RoundToInt(value);
            if (target == game.State.population.conscripts) return;

            population.SetConscripts(target);
            Refresh();          // the numbers follow the hand
        }

        void Update()
        {
            if (!isOpen || Time.unscaledTime < nextRefresh) return;

            Refresh();
        }

        void Refresh()
        {
            nextRefresh = Time.unscaledTime + 0.2f;
            if (game.State == null) return;

            UIHelper.SetText(view.title, $"Day {game.State.day} - Morning");
            ShowVillage();
            ShowTasks();
            ShowPeople();
            ShowFood();
        }

        // ---------- What happened at night ----------

        void ShowNight()
        {
            NightReport last = night != null ? night.LastReport : null;
            bool known = last != null && game.State.day > 1;
            UIHelper.SetActive(view.nightGroup, known);
            if (!known) return;

            UIHelper.SetActive(view.nightReport, last.raid && last.lines.Count > 0);
            if (!last.raid)
            {
                UIHelper.SetText(view.nightResult, $"<color={GoodInk}>A quiet night. Nobody attacked.</color>");
                return;
            }

            string result = last.breached
                ? $"<color={BadInk}>{last.enemies} raiders broke through!</color>"
                : $"<color={GoodInk}>{last.enemies} raiders were repelled.</color>";
            UIHelper.SetText(view.nightResult, $"{result}\nSoldiers lost: {last.soldiersLost}    Raiders killed: {last.raidersKilled}");

            text.Clear();
            text.AppendLine("Commander: " + (string.IsNullOrEmpty(last.commanderName) ? "none" : last.commanderName));
            foreach (NightReport.Line line in last.lines)
            {
                if (line.kind == MessageKind.Info) text.AppendLine(line.text);
                else text.AppendLine($"<color={(line.kind == MessageKind.Success ? GoodInk : WarnInk)}>{line.text}</color>");
            }
            UIHelper.SetText(view.nightLines, text.ToString().TrimEnd());

            Canvas.ForceUpdateCanvases();
            view.nightScroll.verticalNormalizedPosition = 1f;       // start from the first line
        }

        // ---------- The village ----------

        void ShowVillage()
        {
            GameState s = game.State;

            UIHelper.SetText(view.prosperity, $"{s.prosperity:0} / 100");

            int crowd = unrest != null ? unrest.Crowd : 0;
            UIHelper.SetText(view.unrest, crowd > 0 ? $"{s.unrest:0} / 100, crowd {crowd}" : $"{s.unrest:0} / 100");
            view.unrest.color = crowd > 0 ? Bad : Ink;

            UIHelper.SetText(view.raidChance, RaidText(s));
            view.raidChance.color = s.tonightRaidChance >= 0.3f ? Bad : Ink;

            UIHelper.SetText(view.soldiers, s.TotalGarrison + " / " + s.FreeSoldiers);

            if (military != null)
            {
                UIHelper.SetText(view.gold, military.Gold + " / " + military.DailyWage);
                view.gold.color = military.Gold < military.DailyWage ? Bad : Ink;
            }

            UIHelper.SetActive(view.desertersRow, s.deserters > 0);
            UIHelper.SetText(view.deserters, s.deserters.ToString());

            int broken = buildings != null ? buildings.BrokenCount : 0;
            UIHelper.SetActive(view.brokenRow, broken > 0);
            UIHelper.SetText(view.broken, broken.ToString());

            BridgeBuilding bridge = BridgeBuilding.Instance;
            UIHelper.SetActive(view.bridgeRow, bridge != null);
            if (bridge != null)
            {
                UIHelper.SetText(view.bridge, s.bridge.built ? "rebuilt" : $"{s.bridge.stage} / {bridge.StageCount} stages");
                view.bridge.color = s.bridge.built ? Good : Ink;
            }

            bool enemyKnown = WarManager.Instance != null;       // the scouts watch the enemy from the first day
            UIHelper.SetActive(view.enemyRow, enemyKnown);
            if (enemyKnown) UIHelper.SetText(view.enemy, $"{WarManager.Instance.EnemyDefenders}, level {WarManager.Instance.EnemyLevel}");
        }

        /// <summary>"35%, ~20 raiders" or "BIG RAID, ~60 raiders".</summary>
        string RaidText(GameState s)
        {
            if (s.tonightRaidChance <= 0f) return "0%";

            string chance = WarRules.BigRaidTonight(game.Config, s)
                ? "BIG RAID"
                : Mathf.RoundToInt(s.tonightRaidChance * 100f) + "%";
            return $"{chance}, ~{WarRules.ExpectedRaiders(game.Config, s):0} men";
        }

        void ShowTasks()
        {
            text.Clear();
            foreach (TaskProgress progress in game.State.dailyTasks)
            {
                TaskData data = game.Tasks != null ? game.Tasks.Get(progress.taskId) : null;
                string title = data != null ? data.title : progress.taskId;
                text.AppendLine("- " + title.Replace("Task_", ""));
            }
            UIHelper.SetText(view.tasks, text.Length > 0 ? text.ToString().TrimEnd() : "No tasks today");
        }

        // ---------- The decisions ----------

        void ShowPeople()
        {
            PopulationState pop = game.State.population;
            UIHelper.SetText(view.total, pop.Total.ToString());
            GameHud.ShowParts(pop, view.parts, view.partLabels);

            UIHelper.SetText(view.conscriptsLabel, pop.conscripts.ToString());
            if (population != null)
            {
                view.conscripts.interactable = population.CanChangeConscripts && population.MaxConscripts > 0;
                float max = Mathf.Max(1, population.MaxConscripts);
                if (!Mathf.Approximately(view.conscripts.maxValue, max)) SetMaxQuietly(max);
                view.conscripts.SetValueWithoutNotify(pop.conscripts);      // the game moved it, not the player
            }

            bool hasHouses = buildings != null && buildings.HouseCount > 0;
            UIHelper.SetActive(view.housingRow, hasHouses);
            if (hasHouses)
            {
                int places = buildings.HousingCapacity;
                UIHelper.SetText(view.housing, pop.Total + " / " + places);
                view.housing.color = pop.Total > places ? Bad : Ink;
            }
        }

        /// <summary>A smaller maximum moves the slider and would change the conscripts by itself.</summary>
        void SetMaxQuietly(float max)
        {
            bool open = isOpen;
            isOpen = false;                     // OnConscriptsChanged ignores the change
            view.conscripts.maxValue = max;
            isOpen = open;
        }

        void ShowFood()
        {
            ItemData food = game.Config.foodItem;
            if (economy == null || food == null) return;

            int need = economy.DailyFoodNeed;
            UIHelper.SetText(view.foodNeed, need.ToString());

            int stored = game.State.storage.CountOf(food.id);
            float days = need > 0 ? (float)stored / need : 99f;
            UIHelper.SetText(view.foodStored, need > 0 ? $"{stored} ({days:0.#} days)" : stored.ToString());
            view.foodStored.color = days < 2f ? Bad : Ink;

            UIHelper.SetText(view.productionTitle, $"Expected production (x{economy.ProductionMultiplier:0.##})");

            int producedFood = 0;
            int used = 0;
            foreach (ItemAmount entry in economy.PreviewProduction())
            {
                if (entry.item == null) continue;
                if (entry.item == food) producedFood = entry.amount;

                if (used == productionChips.Count) productionChips.Add(Instantiate(view.productionTemplate, view.production));
                HudChip chip = productionChips[used++];
                UIHelper.SetActive(chip.gameObject, true);
                chip.SetItem(entry.item);
                UIHelper.SetText(chip.label, "+" + entry.amount);
            }
            for (int i = used; i < productionChips.Count; i++) UIHelper.SetActive(productionChips[i].gameObject, false);

            int net = producedFood - need;
            UIHelper.SetText(view.netFood, (net > 0 ? "+" : "") + net);
            view.netFood.color = net >= 0 ? Good : Bad;
        }
    }
}
