using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Saves and loads the game. A load reloads the scene: the GameManager of the new scene takes the saved state,
    /// and this component puts the characters back to their places.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        GameManager game;
        bool autosaveRequested;

        GameState State => game.State;

        private void Awake()
        {
            Instance = this;
            game = GetComponent<GameManager>();
        }

        private void Start()
        {
            GameEvents.OnPhaseChanged += OnPhaseChanged;

            if (game.LoadedFromSave) StartCoroutine(ApplyLoaded());
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            if (Instance == this) Instance = null;
        }

        // ---------- Autosave ----------
        void OnPhaseChanged(Phase phase)
        {
            // the first morning of a new game is not worth a save (it would replace the last real autosave)
            if (phase == Phase.Morning && State.day > 1) autosaveRequested = true;
        }

        void Update()
        {
            if (!autosaveRequested) return;

            // one frame after the morning event: all the morning systems have finished their work
            autosaveRequested = false;
            if (CanSave(out _)) Save(SaveSystem.AutoSlot, true);
        }

        // ---------- Saving ----------

        /// <summary>The game can be saved at any time except during the night (the raid is already decided).</summary>
        public bool CanSave(out string reason)
        {
            reason = null;

            if (State == null) { reason = "There is no game."; return false; }
            if (State.result != GameResult.None) { reason = "The game is over."; return false; }

            if (State.phase == Phase.Night || NightSequence.Blocking)
            {
                reason = "The game cannot be saved during the night.";
                return false;
            }

            return true;
        }

        public bool Save(string slot, bool silent = false)
        {
            if (!CanSave(out string reason))
            {
                if (!silent) GameMessages.Show(reason, MessageKind.Warning);
                return false;
            }

            var data = new SaveData
            {
                version = SaveSystem.Version,
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                day = State.day,
                phase = State.phase.ToString(),
                state = State
            };

            CharacterRoster roster = CharacterRoster.Instance;
            if (roster != null)
            {
                foreach (CharacterAgent agent in roster.Agents)
                {
                    if (agent == null) continue;

                    data.agents.Add(new AgentSave
                    {
                        id = agent.CharacterId,
                        position = agent.transform.position,
                        yaw = agent.transform.eulerAngles.y
                    });
                }

                if (roster.Selected != null) data.selectedId = roster.Selected.CharacterId;
            }

            foreach (WorldItem drop in WorldItem.All)
            {
                if (drop == null || drop.item == null || drop.amount <= 0) continue;

                data.drops.Add(new DropSave
                {
                    itemId = drop.item.id,
                    amount = drop.amount,
                    position = drop.transform.position
                });
            }

            if (!SaveSystem.Write(slot, data, out string error))
            {
                Debug.LogError($"[Save] Could not write '{slot}': {error}");
                GameMessages.Show($"Saving failed: {error}", MessageKind.Warning);
                return false;
            }

            Debug.Log($"[Save] '{slot}' written: day {data.day}, {data.phase}");
            GameMessages.Show(silent ? $"Autosaved (day {data.day})" : $"Game saved (day {data.day})",
                              silent ? MessageKind.Info : MessageKind.Success);
            return true;
        }

        // ---------- Loading ----------

        /// <summary>Reads the slot and reloads the scene. The new GameManager starts from the saved state.</summary>
        public void Load(string slot)
        {
            SaveData data = SaveSystem.Read(slot, out string error);
            if (data == null)
            {
                Debug.LogWarning($"[Save] Could not load '{slot}': {error}");
                GameMessages.Show($"Loading failed: {error}", MessageKind.Warning);
                return;
            }

            SaveSystem.SetPending(data);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>After a load: puts the characters back to their places and selects the saved one.</summary>
        IEnumerator ApplyLoaded()
        {
            // wait one frame: every Start has run (the roster selects the first character in its Start)
            yield return null;

            SaveData data = game.LoadedData;
            CharacterRoster roster = CharacterRoster.Instance;
            if (data == null || roster == null) yield break;

            foreach (AgentSave saved in data.agents)
            {
                CharacterAgent agent = FindAgent(roster, saved.id);
                if (agent != null) agent.Teleport(saved.position, saved.yaw);
            }

            // the ground: remove everything the scene started with, then put back what was saved
            var existing = new System.Collections.Generic.List<WorldItem>(WorldItem.All);
            foreach (WorldItem old in existing)
                if (old != null) Destroy(old.gameObject);

            foreach (DropSave drop in data.drops)
            {
                ItemData dropItem = game.Items.Get(drop.itemId);
                if (dropItem != null && drop.amount > 0)
                    WorldItem.Spawn(dropItem, drop.amount, drop.position);
            }

            CharacterAgent selected = FindAgent(roster, data.selectedId);
            if (selected != null) roster.Select(selected);

            GameMessages.Show($"Game loaded (day {data.day})", MessageKind.Success);
        }

        static CharacterAgent FindAgent(CharacterRoster roster, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            foreach (CharacterAgent agent in roster.Agents)
                if (agent != null && agent.CharacterId == id) return agent;

            return null;
        }
    }
}