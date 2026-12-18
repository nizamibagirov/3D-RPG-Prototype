using UnityEngine;
using UnityEngine.SceneManagement;

namespace _3DRPGPrototype
{
    /// <summary>The victory or defeat screen with the statistics of the game.</summary>
    public class GameEndWindow : MonoBehaviour
    {
        public static GameEndWindow Instance { get; private set; }

        /// <summary>True when the game is over (the clicks in the world are ignored).</summary>
        public static bool PointerOver => Instance != null && Instance.IsOpen;

        [SerializeField] GameEndWindowView windowPrefab;

        GameEndWindowView view;

        bool IsOpen
        {
            get
            {
                GameManager gm = GameManager.Instance;
                return gm != null && gm.State != null && gm.State.result != GameResult.None;
            }
        }

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            if (windowPrefab == null || HudRoot.Instance == null || HudRoot.Instance.modalContainer == null)
            {
                Debug.LogError("GameEndWindow: the window prefab is not assigned or the HudRoot has no Modal Container.");
                enabled = false;
                return;
            }

            view = Instantiate(windowPrefab, HudRoot.Instance.modalContainer);
            view.playAgainButton.onClick.AddListener(PlayAgain);
            view.quitButton.onClick.AddListener(Quit);
            view.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (view == null) return;

            bool open = IsOpen;
            if (open && !view.gameObject.activeSelf)
            {
                Fill(GameManager.Instance.State);
                view.gameObject.SetActive(true);
                view.transform.SetAsLastSibling();
            }
            else if (!open && view.gameObject.activeSelf)
            {
                view.gameObject.SetActive(false);
            }
        }

        void Fill(GameState state)
        {
            bool victory = state.result == GameResult.Victory;

            view.title.text = victory ? "<color=#7CFC7C><b>VICTORY</b></color>" : "<color=#FF6666><b>DEFEAT</b></color>";
            view.resultText.text = state.resultText;

            view.stats.text =
                "<b>The story of the village</b>\n" +
                $"Days survived: <b>{state.resultDay}</b>\n" +
                $"People now: <b>{state.population.Total}</b> (soldiers {state.population.soldiers})\n" +
                $"Raids repelled: <b>{state.raidsRepelled}</b>    lost: <b>{state.raidsLost}</b>\n" +
                $"Soldiers trained: <b>{state.soldiersTrained}</b>    lost: <b>{state.soldiersLost}</b>\n" +
                $"Settlers welcomed: <b>{state.settlersArrived}</b>    Buildings repaired: <b>{state.buildingsRepaired}</b>\n" +
                $"Bridge: <b>{(state.bridge.built ? "rebuilt" : "broken")}</b>    " +
                $"Assaults: <b>{state.assaultsLaunched}</b>    Enemy killed: <b>{state.enemyVillageLosses}</b>";
        }

        void PlayAgain()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
