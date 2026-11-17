using UnityEngine;

namespace _3DRPGPrototype
{
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] BalanceConfig config;

        public BalanceConfig Config => config;
        public GameState State { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (config == null)
            {
                Debug.LogError("Config is null!");
                return;
            }

            State = new GameState();
            State.population.civilians = config.startCivilians;
            State.population.soldiers = config.startSoldiers;
            State.tonightRaidChance = config.baseRaidChance;
        }
    }
}
