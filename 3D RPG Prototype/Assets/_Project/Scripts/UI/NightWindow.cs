using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Opens when the night begins. The player may choose one fit character as the commander of the night watch,
    /// or spend the night without a commander (the soldiers fight with a penalty if there is a raid).
    /// While it is open it blocks the clicks in the world (the night waits for the decision).
    /// </summary>
    public class NightWindow : MonoBehaviour
    {
        public static NightWindow Instance { get; private set; }

        /// <summary>True while the window is open (the whole screen is blocked).</summary>
        public static bool PointerOver => Instance != null && Instance.isOpen;

        [SerializeField] NightWindowView windowPrefab;

        static readonly Color SelectedColor = new Color(0.29f, 0.44f, 0.71f, 1f);

        NightWindowView view;
        Color baseColor = new Color(0.20f, 0.22f, 0.28f, 1f);

        readonly List<CharacterAgent> commanders = new List<CharacterAgent>();
        readonly List<Button> commanderButtons = new List<Button>();
        readonly StringBuilder text = new StringBuilder();

        bool isOpen;
        CharacterAgent chosen;
        float nextRefresh;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            if (windowPrefab == null || HudRoot.Instance == null || HudRoot.Instance.modalContainer == null)
            {
                Debug.LogError("NightWindow: the window prefab is not assigned or the HudRoot has no Modal Container.");
                enabled = false;
                return;
            }

            view = Instantiate(windowPrefab, HudRoot.Instance.modalContainer);

            if (view.commanderButtonPrefab != null) baseColor = view.commanderButtonPrefab.colors.normalColor;

            view.confirmButton.onClick.AddListener(() => { if (chosen != null) Finish(chosen); });
            view.noCommanderButton.onClick.AddListener(() => Finish(null));
            view.gameObject.SetActive(false);

            GameEvents.OnPhaseChanged += OnPhaseChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            if (Instance == this) Instance = null;
        }

        void OnPhaseChanged(Phase phase)
        {
            if (phase == Phase.Night) Open();
            else Hide();
        }

        void Open()
        {
            if (view == null) return;

            chosen = null;
            isOpen = true;

            // the other windows belong to the day
            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();
            if (TransferWindow.Instance != null) TransferWindow.Instance.Close();

            BuildCommanderButtons();

            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();
            Refresh();
        }

        void Hide()
        {
            isOpen = false;
            if (view != null) view.gameObject.SetActive(false);
        }

        void Finish(CharacterAgent commander)
        {
            NightManager night = GameManager.Instance.GetComponent<NightManager>();

            Hide();
            if (night != null) night.ConfirmNight(commander);
        }

        void BuildCommanderButtons()
        {
            UIHelper.Clear(view.commandersContainer);
            commanders.Clear();
            commanderButtons.Clear();

            CharacterRoster roster = CharacterRoster.Instance;
            if (roster == null) return;

            foreach (CharacterAgent agent in roster.Agents)
            {
                if (agent == null) continue;

                CharacterAgent character = agent;       // copy for the lambda
                Button button = Instantiate(view.commanderButtonPrefab, view.commandersContainer);
                button.onClick.AddListener(() =>
                {
                    // clicking the chosen one again removes the choice
                    chosen = chosen == character ? null : character;
                    Refresh();
                });

                commanders.Add(character);
                commanderButtons.Add(button);
            }
        }

        void Update()
        {
            if (!isOpen || Time.unscaledTime < nextRefresh) return;

            nextRefresh = Time.unscaledTime + 0.2f;
            Refresh();
        }

        void Refresh()
        {
            VitalsManager vitals = VitalsManager.Instance;
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (!isOpen || vitals == null || state == null) return;

            BalanceConfig cfg = GameManager.Instance.Config;

            UIHelper.SetText(view.intro,
                "A commander keeps the soldiers at full strength if the village is attacked. " +
                $"Without a commander they fight at <b>{cfg.noCommanderPowerMultiplier:P0}</b> strength. " +
                "The commander pays with stamina and hunger.");

            // raid chance and the gates
            text.Clear();
            if (WarRules.BigRaidTonight(cfg, state))
                text.AppendLine($"<color=#ff6666><b>BIG RAID TONIGHT: about {WarRules.ExpectedRaiders(cfg, state):0} raiders</b></color>");

            text.AppendLine($"Raid chance tonight: <b>{state.tonightRaidChance:P0}</b>    " +
                            $"Soldiers at the gates: <b>{state.TotalGarrison}</b>");

            if (GateManager.Instance != null)
            {
                foreach (GateState gate in state.gates)
                {
                    float points = GateManager.Instance.DefensePoints(gate);
                    text.AppendLine($"  {gate.name}: {gate.garrison} soldiers, defense {points:0} " +
                                    $"(enemy -{GateManager.Instance.ReductionFor(points):P0})");
                }
            }

            UIHelper.SetText(view.status, text.ToString().TrimEnd());

            // the characters: only fit ones can be chosen
            bool anyoneFit = false;

            for (int i = 0; i < commanders.Count; i++)
            {
                CharacterAgent agent = commanders[i];
                string issue = vitals.CommandIssue(agent);
                if (issue == null) anyoneFit = true;
                if (issue != null && chosen == agent) chosen = null;     // got tired in the meantime

                string label = $"{agent.DisplayName}    {vitals.Describe(agent)}";
                if (issue != null) label += $"    <color=#ff6666>{issue}</color>";

                UIHelper.SetText(UIHelper.LabelOf(commanderButtons[i]), label);
                commanderButtons[i].interactable = issue == null;
                UIHelper.SetNormalColor(commanderButtons[i], chosen == agent ? SelectedColor : baseColor);
            }

            // the summary
            text.Clear();
            if (!anyoneFit) text.AppendLine("<color=#ffcc55>Nobody is fit to command tonight.</color>");

            if (chosen != null)
                text.Append($"{chosen.DisplayName} will lose {cfg.commanderStaminaCost:0} stamina and get {cfg.commanderHungerGain:0} hungrier.");
            else
                text.Append("<color=#ffcc55>No commander chosen.</color>");

            UIHelper.SetText(view.summary, text.ToString());
            view.confirmButton.interactable = chosen != null;
        }
    }
}