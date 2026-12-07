using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Stamina and hunger of the playable characters (the data lives in GameState.characters).</summary>
    [RequireComponent(typeof(GameManager))]
    public class VitalsManager : MonoBehaviour
    {
        public const float Max = 100f;

        public static VitalsManager Instance { get; private set; }

        GameManager game;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        private void Awake()
        {
            Instance = this;
            game = GetComponent<GameManager>();
        }

        private void Start()
        {
            GameEvents.OnDayChanged += OnDayChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnDayChanged -= OnDayChanged;
            if (Instance == this) Instance = null;
        }

        /// <summary>A new day: everybody is a little hungrier and more tired.</summary>
        void OnDayChanged(int day)
        {
            if (CharacterRoster.Instance == null) return;

            foreach (CharacterAgent agent in CharacterRoster.Instance.Agents)
            {
                CharacterSave save = Save(agent);
                if (save == null) continue;

                save.hunger = Mathf.Min(Max, save.hunger + Cfg.hungerPerDay);
                save.stamina = Mathf.Max(0f, save.stamina - Cfg.staminaLossPerDay);
            }
        }

        CharacterSave Save(CharacterAgent agent)
        {
            return agent == null ? null : State.FindCharacter(agent.CharacterId);
        }

        public float Stamina(CharacterAgent agent)
        {
            CharacterSave save = Save(agent);
            return save != null ? save.stamina : 0f;
        }

        public float Hunger(CharacterAgent agent)
        {
            CharacterSave save = Save(agent);
            return save != null ? save.hunger : 0f;
        }

        public void Eat(CharacterAgent agent, int portions)
        {
            CharacterSave save = Save(agent);
            if (save == null || portions <= 0) return;

            save.hunger = Mathf.Max(0f, save.hunger - portions * Cfg.hungerPerPortion);
        }

        public void Rest(CharacterAgent agent, float amount)
        {
            CharacterSave save = Save(agent);
            if (save == null) return;

            save.stamina = Mathf.Min(Max, save.stamina + amount);
        }

        // ---------- The night commander ----------
        /// <summary>Why this character cannot command the night (null = can).</summary>
        public string CommandIssue(CharacterAgent agent)
        {
            CharacterSave save = Save(agent);
            if (save == null) return "no data";

            if (save.stamina < Cfg.commanderMinStamina)
                return $"too tired (stamina {save.stamina:0} < {Cfg.commanderMinStamina:0})";

            if (save.hunger > Cfg.commanderMaxHunger)
                return $"too hungry (hunger {save.hunger:0} > {Cfg.commanderMaxHunger:0})";

            return null;
        }

        public bool AnyoneCanCommand()
        {
            if (CharacterRoster.Instance == null) return false;

            foreach (CharacterAgent agent in CharacterRoster.Instance.Agents)
                if (agent != null && CommandIssue(agent) == null) return true;

            return false;
        }

        /// <summary>The commander pays with stamina and hunger.</summary>
        public void PayCommand(CharacterAgent agent)
        {
            CharacterSave save = Save(agent);
            if (save == null) return;

            save.stamina = Mathf.Max(0f, save.stamina - Cfg.commanderStaminaCost);
            save.hunger = Mathf.Min(Max, save.hunger + Cfg.commanderHungerGain);
        }

        /// <summary>One line of rich text for windows and tooltips.</summary>
        public string Describe(CharacterAgent agent)
        {
            CharacterSave save = Save(agent);
            if (save == null) return "";

            return $"Stamina <b>{save.stamina:0}</b>/{Max:0}   Hunger <b>{save.hunger:0}</b>/{Max:0}";
        }
    }
}
