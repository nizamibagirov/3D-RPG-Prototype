using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _3DRPGPrototype
{
    /// <summary>Holds the playable characters and tracks which one is selected.</summary>
    public class CharacterRoster : MonoBehaviour
    {
        public static CharacterRoster Instance { get; private set; }

        [SerializeField] List<CharacterAgent> agents = new List<CharacterAgent>();

        public IReadOnlyList<CharacterAgent> Agents => agents;
        public CharacterAgent Selected { get; private set; }

        /// <summary>Raised after the selected character changed.</summary>
        public event Action<CharacterAgent> SelectionChanged;

        InputAction[] hotkeys;

        private void Awake()
        {
            Instance = this;

            // keys 1..9 select the character at that position in the list
            hotkeys = new InputAction[Mathf.Min(agents.Count, 9)];
            for (int i = 0; i< hotkeys.Length; i++)
            {
                int index = i;      // copy, so the lambda captures the right value
                hotkeys[i] = new InputAction("Select" + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
                hotkeys[i].performed += _ => SelectByIndex(index);
            }
        }

        void OnEnable()
        {
            foreach (var action in hotkeys) action.Enable();
        }

        void OnDisable()
        {
            foreach (var action in hotkeys) action.Disable();
        }

        void OnDestroy()
        {
            foreach (var action in hotkeys) action.Dispose();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            CheckDuplicateIds();
            if (agents.Count > 0) Select(agents[0]);
        }

        public void SelectByIndex(int index)
        {
            if (index >= 0 && index < agents.Count) Select(agents[index]);
        }

        public void Select(CharacterAgent agent)
        {
            if (agent == null || agent == Selected) return;

            Selected = agent;

            // an open inventory window belongs to the previous character
            if (TransferWindow.Instance != null) TransferWindow.Instance.Close();

            SelectionChanged?.Invoke(agent);
        }

        void CheckDuplicateIds()
        {
            var seen = new HashSet<string>();
            foreach (var agent in agents)
            {
                if (agent != null && !seen.Add(agent.CharacterId))
                    Debug.LogError($"CharacterRoster: duplicate character id '{agent.CharacterId}'. " +
                                    "Characters with the same id would share one inventory.");
            }
        }
    }
}
