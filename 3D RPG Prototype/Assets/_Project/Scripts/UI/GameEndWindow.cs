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

        const float Width = 560f;

        GUIStyle titleStyle;
        GUIStyle richStyle;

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

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnGUI()
        {
            if (!IsOpen) return;

            GameState state = GameManager.Instance.State;
            bool victory = state.result == GameResult.Victory;

            GUI.depth = -20;                        // above everything else

            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 36, alignment = TextAnchor.MiddleCenter, richText = true };
                richStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            }

            // dim the whole screen
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;

            const float height = 520f;
            var rect = new Rect((Screen.width - Width) * 0.5f, (Screen.height - height) * 0.5f, Width, height);

            GUILayout.BeginArea(rect, GUI.skin.box);

            string title = victory ? "<color=#7CFC7C><b>VICTORY</b></color>" : "<color=#FF6666><b>DEFEAT</b></color>";
            GUILayout.Label(title, titleStyle);
            GUILayout.Space(6);

            GUILayout.Label(state.resultText, richStyle);
            GUILayout.Space(10);

            GUILayout.Label("<b>The story of the village</b>", richStyle);
            GUILayout.Label($"Days survived: <b>{state.resultDay}</b>", richStyle);
            GUILayout.Label($"People now: <b>{state.population.Total}</b> (soldiers {state.population.soldiers})", richStyle);
            GUILayout.Label($"Raids repelled: <b>{state.raidsRepelled}</b>    lost: <b>{state.raidsLost}</b>", richStyle);
            GUILayout.Label($"Soldiers trained: <b>{state.soldiersTrained}</b>    lost: <b>{state.soldiersLost}</b>", richStyle);
            GUILayout.Label($"Settlers welcomed: <b>{state.settlersArrived}</b>    Buildings repaired: <b>{state.buildingsRepaired}</b>", richStyle);
            GUILayout.Label($"Bridge: <b>{(state.bridge.built ? "rebuilt" : "broken")}</b>    " +
                            $"Assaults: <b>{state.assaultsLaunched}</b>    Enemy killed: <b>{state.enemyVillageLosses}</b>", richStyle);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Play again", GUILayout.Height(34)))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }

            if (GUILayout.Button("Quit", GUILayout.Height(34)))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }

            GUILayout.EndArea();
        }
    }
}
