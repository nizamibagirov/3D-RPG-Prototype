using UnityEngine;

namespace _3DRPGPrototype
{
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] BalanceConfig config;
        [SerializeField] ItemDatabase itemDatabase;

        public BalanceConfig Config => config;
        public ItemDatabase Items => itemDatabase;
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

            State = new GameState();
            State.population.civilians = config.startCivilians;
            State.population.soldiers = config.startSoldiers;
            State.tonightRaidChance = config.baseRaidChance;
            State.storage = new Inventory(config.storageSlots);

            if(config.startingStorage != null)
            {
                foreach (var entry in config.startingStorage)
                    if (entry.item != null) State.storage.Add(entry.item, entry.amount);
            }
        }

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
