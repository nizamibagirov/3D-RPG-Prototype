using System;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Owns the one GameState and the data assets. Runs before other scripts.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] BalanceConfig config;
        [SerializeField] ItemDatabase itemDatabase;
        [SerializeField] TaskDatabase taskDatabase;

        public BalanceConfig Config => config;
        public ItemDatabase Items => itemDatabase;
        public TaskDatabase Tasks => taskDatabase;
        public GameState State { get; private set; }

        /// <summary>True when this game was started from a save file (the scene was reloaded for it).</summary>
        public bool LoadedFromSave { get; private set; }

        /// <summary>The save this game was loaded from (null for a new game).</summary>
        public SaveData LoadedData { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (config == null || itemDatabase == null)
            {
                Debug.LogError("Game Manager: Config and Item Database not specified!");
                return;
            }

            // a pending load replaces the new game: every other system reads the state in its own Awake/Start,
            // so they all start from the loaded numbers
            if (SaveSystem.TryTakePending(out SaveData loaded))
            {
                State = loaded.state;
                LoadedFromSave = true;
                LoadedData = loaded;

                if (State.storage == null) State.storage = new Inventory(config.storageSlots);

                Debug.Log($"[Save] Loaded game: day {State.day}, {State.phase}");
            }
            else
            {
                State = CreateNewState();
            }
        }

        GameState CreateNewState()
        {
            var state = new GameState();

            state.population.civilians = config.startCivilians;
            state.population.soldiers = config.startSoldiers;
            state.prosperity = config.startProsperity;
            state.tonightRaidChance = WarRules.RaidChance(config, state);
            state.unrest = config.startUnrest;

            state.storage = new Inventory(config.storageSlots);
            if (config.startingStorage != null)
            {
                foreach (ItemAmount entry in config.startingStorage)
                {
                    if (entry.item != null) state.storage.Add(entry.item, entry.amount);
                }
            }

            return state;
        }

        /// <summary>Replaces the whole state (used by loading later).</summary>
        public void SetState(GameState state)
        {
            State = state;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
