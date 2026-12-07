using UnityEngine;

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

        const float Width = 580f;

        bool isOpen;
        CharacterAgent chosen;
        GUIStyle richStyle;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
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
            else isOpen = false;
        }

        void Open()
        {
            chosen = null;
            isOpen = true;

            // the other windows belong to the day
            if (CrisisWindow.Instance != null) CrisisWindow.Instance.Close();
            if (OrderWindow.Instance != null) OrderWindow.Instance.Close();
            if (TransferWindow.Instance != null) TransferWindow.Instance.Close();
        }

        void Finish(CharacterAgent commander)
        {
            NightManager night = GameManager.Instance.GetComponent<NightManager>();

            isOpen = false;
            if (night != null) night.ConfirmNight(commander);
        }

        void OnGUI()
        {
            if (!isOpen) return;

            VitalsManager vitals = VitalsManager.Instance;
            CharacterRoster roster = CharacterRoster.Instance;
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (vitals == null || roster == null || state == null) return;

            BalanceConfig cfg = GameManager.Instance.Config;

            if (richStyle == null)
                richStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

            float height = 300f + roster.Agents.Count * 34f + state.gates.Count * 20f;
            var rect = new Rect((Screen.width - Width) * 0.5f, (Screen.height - height) * 0.5f, Width, height);

            GUILayout.BeginArea(rect, GUI.skin.box);

            GUILayout.Label("<b>Night falls</b>", richStyle);
            GUILayout.Label($"A commander keeps the soldiers at full strength if the village is attacked. " +
                            $"Without a commander they fight at <b>{cfg.noCommanderPowerMultiplier:P0}</b> strength. " +
                            "The commander pays with stamina and hunger.", richStyle);
            GUILayout.Space(4);

            GUILayout.Label($"Raid chance tonight: <b>{state.tonightRaidChance:P0}</b>    " +
                            $"Soldiers at the gates: <b>{state.TotalGarrison}</b>", richStyle);

            if (GateManager.Instance != null)
            {
                foreach (GateState gate in state.gates)
                {
                    float points = GateManager.Instance.DefensePoints(gate);
                    GUILayout.Label($"  {gate.name}: {gate.garrison} soldiers, defense {points:0} " +
                                    $"(enemy -{GateManager.Instance.ReductionFor(points):P0})", richStyle);
                }
            }

            GUILayout.Space(8);

            // only fit characters can be chosen; clicking the chosen one again removes the choice
            bool anyoneFit = false;

            foreach (CharacterAgent agent in roster.Agents)
            {
                if (agent == null) continue;

                string issue = vitals.CommandIssue(agent);
                if (issue == null) anyoneFit = true;

                GUILayout.BeginHorizontal();

                GUI.enabled = issue == null;
                bool wasChosen = chosen == agent;
                bool on = GUILayout.Toggle(wasChosen, agent.DisplayName, "Button", GUILayout.Width(120));
                if (on != wasChosen) chosen = on ? agent : null;
                GUI.enabled = true;

                string status = vitals.Describe(agent);
                if (issue != null) status += $"   <color=#ff6666>{issue}</color>";
                GUILayout.Label(status, richStyle);

                GUILayout.EndHorizontal();
            }

            if (!anyoneFit)
            {
                GUILayout.Space(4);
                GUILayout.Label("<color=#ffcc55>Nobody is fit to command tonight.</color>", richStyle);
            }

            GUILayout.Space(6);
            if (chosen != null)
            {
                GUILayout.Label($"{chosen.DisplayName} will lose {cfg.commanderStaminaCost:0} stamina and get {cfg.commanderHungerGain:0} hungrier.", richStyle);
            }
            else
            {
                GUILayout.Label("<color=#ffcc55>No commander chosen.</color>", richStyle);
            }

            GUILayout.FlexibleSpace();

            GUI.enabled = chosen != null;
            if (GUILayout.Button("Confirm the commander")) Finish(chosen);
            GUI.enabled = true;

            if (GUILayout.Button("Spend the night without a commander")) Finish(null);

            GUILayout.EndArea();
        }
    }
}