using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The game screen: storage and day at the top, population on the left, tasks on the right, characters at the bottom.
    /// The look is in the GameHud prefab. It replaces DebugHUD, TaskHUD, PopulationPanel and CharacterSelectBar.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        [Serializable]
        public class PortraitEntry
        {
            [Tooltip("The display name of the character")]
            public string character;
            public Sprite picture;
        }

        [Header("Top bar")]
        [Tooltip("The ids of the items on the left side of the day, all the others go to the right side")]
        public string[] leftItems = { "gold", "food", "wood", "iron" };
        public RectTransform chipsLeft;
        public RectTransform chipsRight;
        public HudChip chipTemplate;

        [Header("Day")]
        public Image dayRing;
        public Image phaseIcon;
        public Sprite morningIcon, dayIcon, eveningIcon, nightIcon;
        public TextMeshProUGUI dayLabel;
        public TextMeshProUGUI timeLabel;
        public Button nextPhase;
        public Button[] speedButtons;
        public float[] speeds = { 1f, 5f, 20f };
        public Sprite speedNormal, speedChosen;

        [Header("Population")]
        public TextMeshProUGUI totalLabel;
        public LayoutElement[] parts;                   // civilians, conscripts, soldiers
        public TextMeshProUGUI[] partLabels;
        public TextMeshProUGUI conscriptsLabel;
        public Slider conscripts;
        public TextMeshProUGUI conscriptsHint;
        public TextMeshProUGUI housingLabel;
        public TextMeshProUGUI foodNeedLabel;
        public TextMeshProUGUI productionTitle;
        public RectTransform production;
        public HudChip productionTemplate;
        public TextMeshProUGUI netFoodLabel;

        [Header("Tasks and village")]
        public RectTransform taskList;
        public HudTaskRow taskTemplate;
        public TextMeshProUGUI prosperityLabel;
        public RectTransform prosperityFill;
        public TextMeshProUGUI unrestLabel;
        public RectTransform unrestFill;
        public TextMeshProUGUI raidTitle;
        public TextMeshProUGUI raidLabel;
        public TextMeshProUGUI soldiersLabel;
        public TextMeshProUGUI wagesLabel;
        public GameObject desertersRow;
        public TextMeshProUGUI desertersLabel;

        [Header("Characters")]
        public RectTransform portraitList;
        public HudPortrait portraitTemplate;
        public List<PortraitEntry> portraits = new List<PortraitEntry>();
        public Sprite cardNormal, cardSelected;

        static readonly Color Ink = new Color32(0x3A, 0x26, 0x14, 255);
        static readonly Color Muted = new Color32(0x7D, 0x64, 0x46, 255);
        static readonly Color Good = new Color32(0x3F, 0x73, 0x27, 255);
        static readonly Color Bad = new Color32(0xAB, 0x2F, 0x24, 255);
        static readonly Color Cream = new Color32(0xF4, 0xE9, 0xCC, 255);
        static readonly Color CardLight = new Color32(0x8F, 0xB3, 0xDB, 255);
        static readonly Color CardDark = new Color32(0x7B, 0x6A, 0x50, 255);

        GameManager game;
        DayCycleManager cycle;
        PopulationManager population;
        EconomyManager economy;
        MilitaryManager military;
        BuildingManager buildings;
        CharacterRoster roster;

        readonly Dictionary<ItemData, HudChip> chips = new Dictionary<ItemData, HudChip>();
        readonly List<HudChip> productionChips = new List<HudChip>();
        readonly List<HudTaskRow> taskRows = new List<HudTaskRow>();
        readonly List<HudPortrait> cards = new List<HudPortrait>();
        float nextRefresh;

        void Start()
        {
            game = GameManager.Instance;
            if (game == null)
            {
                Debug.LogError("GameHud: there is no GameManager in the scene.");
                enabled = false;
                return;
            }

            cycle = game.GetComponent<DayCycleManager>();
            population = game.GetComponent<PopulationManager>();
            economy = game.GetComponent<EconomyManager>();
            military = game.GetComponent<MilitaryManager>();
            buildings = game.GetComponent<BuildingManager>();

            chipTemplate.gameObject.SetActive(false);
            productionTemplate.gameObject.SetActive(false);
            taskTemplate.gameObject.SetActive(false);
            portraitTemplate.gameObject.SetActive(false);

            BuildChips();
            BuildPortraits();

            conscripts.wholeNumbers = true;
            conscripts.onValueChanged.AddListener(OnConscriptsChanged);

            nextPhase.onClick.AddListener(() => { if (cycle != null) cycle.NextPhase(); });
            for (int i = 0; i < speedButtons.Length && i < speeds.Length; i++)
            {
                float speed = speeds[i];                    // copy for the lambda
                speedButtons[i].onClick.AddListener(() => Time.timeScale = speed);
            }
        }

        void OnDestroy()
        {
            if (roster != null) roster.SelectionChanged -= OnSelectionChanged;
            Time.timeScale = 1f;
        }

        void Update()
        {
            // the screen is refreshed a few times per second, not every frame
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.2f;

            if (game.State == null) return;

            ShowStorage();
            ShowDay();
            ShowPopulation();
            ShowTasks();
            ShowVillage();
            ShowCharacters();
        }

        // ---------- Top bar ----------

        void BuildChips()
        {
            var left = new List<ItemData>();
            foreach (string id in leftItems)
            {
                ItemData item = game.Items.Get(id);
                if (item != null) left.Add(item);
            }

            foreach (ItemData item in left) AddChip(item, chipsLeft);
            foreach (ItemData item in game.Items.All)
                if (item != null && !left.Contains(item)) AddChip(item, chipsRight);
        }

        void AddChip(ItemData item, RectTransform parent)
        {
            if (chips.ContainsKey(item)) return;

            HudChip chip = Instantiate(chipTemplate, parent);
            chip.name = "Chip_" + item.id;
            chip.gameObject.SetActive(true);
            chip.SetItem(item);
            chips.Add(item, chip);
        }

        void ShowStorage()
        {
            foreach (KeyValuePair<ItemData, HudChip> pair in chips)
            {
                int count = game.State.storage.CountOf(pair.Key.id);
                UIHelper.SetText(pair.Value.label, count < 10000 ? count.ToString() : (count / 1000) + "k");
            }
        }

        void ShowDay()
        {
            GameState s = game.State;
            UIHelper.SetText(dayLabel, "Day " + s.day);

            GameClock clock = cycle != null ? cycle.Clock : null;
            bool timed = clock != null && clock.IsTimed;
            UIHelper.SetText(timeLabel, timed ? Mathf.CeilToInt(clock.Remaining) + " s left" : s.phase.ToString());
            dayRing.fillAmount = timed ? clock.Remaining / clock.Duration : 1f;

            Sprite icon = s.phase == Phase.Morning ? morningIcon
                        : s.phase == Phase.Day ? dayIcon
                        : s.phase == Phase.Evening ? eveningIcon
                        : nightIcon;
            if (phaseIcon.sprite != icon) phaseIcon.sprite = icon;

            for (int i = 0; i < speedButtons.Length && i < speeds.Length; i++)
            {
                bool chosen = Mathf.Approximately(Time.timeScale, speeds[i]);
                Sprite look = chosen ? speedChosen : speedNormal;
                if (speedButtons[i].image.sprite != look) speedButtons[i].image.sprite = look;
                UIHelper.LabelOf(speedButtons[i]).color = chosen ? Ink : Cream;
            }
        }

        // ---------- Population ----------

        void OnConscriptsChanged(float value)
        {
            if (game.State == null || population == null) return;

            int target = Mathf.RoundToInt(value);
            if (target != game.State.population.conscripts) population.SetConscripts(target);
        }

        void ShowPopulation()
        {
            PopulationState pop = game.State.population;
            int total = Mathf.Max(1, pop.Total);
            UIHelper.SetText(totalLabel, pop.Total.ToString());

            int[] counts = { pop.civilians, pop.conscripts, pop.soldiers };
            for (int i = 0; i < parts.Length && i < counts.Length; i++)
            {
                UIHelper.SetActive(parts[i].gameObject, counts[i] > 0);
                if (!Mathf.Approximately(parts[i].flexibleWidth, counts[i])) parts[i].flexibleWidth = counts[i];
                // a very small part has no room for its number
                UIHelper.SetText(partLabels[i], counts[i] >= total * 0.08f ? counts[i].ToString() : "");
            }

            if (population != null)
            {
                // the slider works only in the morning
                bool morning = population.CanChangeConscripts;
                UIHelper.SetText(conscriptsLabel, pop.conscripts.ToString());
                UIHelper.SetText(conscriptsHint, morning ? "It is morning: you can change it now" : "Can only be changed in the morning");
                conscriptsHint.color = morning ? Good : Muted;

                conscripts.interactable = morning;
                conscripts.maxValue = Mathf.Max(1, population.MaxConscripts);
                conscripts.SetValueWithoutNotify(pop.conscripts);       // the game moved it, not the player
            }

            bool hasHouses = buildings != null && buildings.HouseCount > 0;
            UIHelper.SetActive(housingLabel.transform.parent.gameObject, hasHouses);
            if (hasHouses)
            {
                int places = buildings.HousingCapacity;
                UIHelper.SetText(housingLabel, pop.Total + " / " + places);
                housingLabel.color = pop.Total > places ? Bad : Ink;
            }

            if (economy != null) ShowFood();
        }

        void ShowFood()
        {
            ItemData food = game.Config.foodItem;
            int need = economy.DailyFoodNeed;
            UIHelper.SetText(foodNeedLabel, need.ToString());
            UIHelper.SetText(productionTitle, $"Expected production (x{economy.ProductionMultiplier:0.##})");

            int producedFood = 0;
            int used = 0;
            foreach (ItemAmount entry in economy.PreviewProduction())
            {
                if (entry.item == null) continue;
                if (entry.item == food) producedFood = entry.amount;

                if (used == productionChips.Count) productionChips.Add(Instantiate(productionTemplate, production));
                HudChip chip = productionChips[used++];
                UIHelper.SetActive(chip.gameObject, true);
                chip.SetItem(entry.item);
                UIHelper.SetText(chip.label, "+" + entry.amount);
            }
            for (int i = used; i < productionChips.Count; i++) UIHelper.SetActive(productionChips[i].gameObject, false);

            int net = producedFood - need;
            UIHelper.SetText(netFoodLabel, (net > 0 ? "+" : "") + net);
            netFoodLabel.color = net >= 0 ? Good : Bad;
        }

        // ---------- Tasks and village ----------

        void ShowTasks()
        {
            GameState state = game.State;
            if (game.Tasks == null) return;

            int used = 0;
            foreach (TaskProgress progress in state.dailyTasks)
            {
                if (used == taskRows.Count) taskRows.Add(Instantiate(taskTemplate, taskList));
                HudTaskRow row = taskRows[used++];
                UIHelper.SetActive(row.gameObject, true);

                TaskData data = game.Tasks.Get(progress.taskId);
                UIHelper.SetText(row.title, Nice(data != null ? data.title : progress.taskId));
                row.title.color = progress.completed ? Muted : Ink;
                UIHelper.SetActive(row.check, progress.completed);

                bool active = !progress.completed && progress.objectiveIndex < progress.objectives.Count;
                UIHelper.SetActive(row.details, active);
                if (!active) continue;

                ObjectiveProgress step = progress.objectives[progress.objectiveIndex];
                int current = TaskEvaluator.GetProgress(state, step);

                string hint = Nice(TaskEvaluator.Describe(step, game.Items));
                if (progress.objectives.Count > 1) hint = $"{progress.objectiveIndex + 1}/{progress.objectives.Count}: {hint}";
                if (data != null && data.recommendedSpecialty != Specialty.None) hint += $" ({data.recommendedSpecialty})";

                UIHelper.SetText(row.hint, hint);
                UIHelper.SetText(row.count, current + "/" + step.amount);
                SetFill(row.fill, step.amount > 0 ? (float)current / step.amount : 1f);
            }
            for (int i = used; i < taskRows.Count; i++) UIHelper.SetActive(taskRows[i].gameObject, false);
        }

        void ShowVillage()
        {
            GameState s = game.State;

            UIHelper.SetText(prosperityLabel, Mathf.RoundToInt(s.prosperity).ToString());
            SetFill(prosperityFill, s.prosperity / 100f);
            UIHelper.SetText(unrestLabel, Mathf.RoundToInt(s.unrest).ToString());
            SetFill(unrestFill, s.unrest / 100f);

            bool raid = s.raidEnemies > 0;
            UIHelper.SetText(raidTitle, raid ? "RAID! Enemies / soldiers" : "Raid chance tonight");
            UIHelper.SetText(raidLabel, raid ? s.raidEnemies + " / " + s.population.soldiers : Mathf.RoundToInt(s.tonightRaidChance * 100f) + "%");
            raidTitle.color = raid ? Bad : Ink;
            raidLabel.color = raid || s.tonightRaidChance >= 0.3f ? Bad : Ink;

            UIHelper.SetText(soldiersLabel, s.TotalGarrison + " / " + s.FreeSoldiers);

            if (military != null)
            {
                UIHelper.SetText(wagesLabel, military.DailyWage + " gold/day");
                wagesLabel.color = military.Gold < military.DailyWage ? Bad : Ink;
            }

            UIHelper.SetActive(desertersRow, s.deserters > 0);
            UIHelper.SetText(desertersLabel, s.deserters.ToString());
        }

        // ---------- Characters ----------

        void BuildPortraits()
        {
            roster = CharacterRoster.Instance;
            if (roster == null) return;

            for (int i = 0; i < roster.Agents.Count; i++)
            {
                CharacterAgent agent = roster.Agents[i];
                HudPortrait card = Instantiate(portraitTemplate, portraitList);
                cards.Add(card);                            // the index is the same as in the roster
                if (agent == null) continue;

                card.name = "Card_" + agent.DisplayName;
                card.gameObject.SetActive(true);

                int index = i;                              // copy for the lambda
                card.button.onClick.AddListener(() => roster.SelectByIndex(index));
                card.number.text = (i + 1).ToString();
                card.title.text = agent.DisplayName;

                PortraitEntry entry = portraits.Find(p => p.character == agent.DisplayName);
                bool hasPicture = entry != null && entry.picture != null;
                card.picture.enabled = hasPicture;
                if (hasPicture) card.picture.sprite = entry.picture;
                card.initial.text = hasPicture ? "" : agent.DisplayName.Substring(0, 1).ToUpperInvariant();
            }

            roster.SelectionChanged += OnSelectionChanged;
            OnSelectionChanged(roster.Selected);            // sync with the current selection
        }

        void OnSelectionChanged(CharacterAgent selected)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                bool chosen = roster.Agents[i] != null && roster.Agents[i] == selected;
                HudPortrait card = cards[i];
                card.frame.sprite = chosen ? cardSelected : cardNormal;
                card.background.color = chosen ? CardLight : CardDark;
                card.title.color = chosen ? Ink : Cream;
                card.status.color = chosen ? Muted : new Color(Cream.r, Cream.g, Cream.b, 0.8f);
            }
        }

        void ShowCharacters()
        {
            if (roster == null) return;

            for (int i = 0; i < cards.Count; i++)
            {
                CharacterAgent agent = roster.Agents[i];
                if (agent == null) continue;

                HudPortrait card = cards[i];
                IJob job = agent.CurrentJob;

                UIHelper.SetText(card.status, job != null ? Nice(job.Name)
                                            : agent.State == AgentState.Idle ? "Idle" : "Walking");
                UIHelper.SetActive(card.jobBar, job != null);
                if (job != null) SetFill(card.jobFill, job.Progress);

                VitalsManager vitals = VitalsManager.Instance;
                if (vitals == null) continue;
                SetFill(card.staminaFill, vitals.Stamina(agent) / VitalsManager.Max);
                SetFill(card.foodFill, 1f - vitals.Hunger(agent) / VitalsManager.Max);
            }
        }

        // ---------- Helpers ----------

        static void SetFill(RectTransform fill, float value)
        {
            value = Mathf.Clamp01(value);
            UIHelper.SetActive(fill.gameObject, value > 0.001f);
            if (!Mathf.Approximately(fill.anchorMax.x, value)) fill.anchorMax = new Vector2(value, 1f);
        }

        /// <summary>Assets without a written name show their file name (Item_Sword): remove the first part.</summary>
        static string Nice(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : text.Replace("Item_", "").Replace("Task_", "");
        }
    }
}
