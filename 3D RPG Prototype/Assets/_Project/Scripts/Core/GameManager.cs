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

            State = CreateNewState();
        }

        GameState CreateNewState()
        {
            var state = new GameState();

            state.population.civilians = config.startCivilians;
            state.population.soldiers = config.startSoldiers;
            state.tonightRaidChance = config.baseRaidChance;
            state.prosperity = config.startProsperity;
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
