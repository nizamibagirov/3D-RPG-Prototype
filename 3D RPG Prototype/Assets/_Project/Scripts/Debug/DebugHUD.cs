using UnityEngine;
using _3DRPGPrototype;

public class DebugHUD : MonoBehaviour
{
    GameManager game;
    DayCycleManager cycle;

    private void Awake()
    {
        game = GetComponent<GameManager>();
        cycle = GetComponent<DayCycleManager>();
    }

    private void OnGUI()
    {
        if (game == null || game.State == null ||
            cycle == null || cycle.Clock == null)
            return;

        GUILayout.BeginArea(new Rect(10, 10, 320, 300), GUI.skin.box);

        // Day and Phase
        GUILayout.Label($"Day: {game.State.day} | Phase: {game.State.phase}");

        // Remaining time
        GUILayout.Label($"Remaining: {cycle.Clock.Remaining:0}s");

        // Population info
        GUILayout.Label($"People: {game.State.population.civilians} + {game.State.population.soldiers} = {game.State.population.Total}");

        // Next phase button
        if (GUILayout.Button("Next Phase"))
            cycle.NextPhase();

        // Game speed buttons
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("1x"))
            Time.timeScale = 1f;

        if (GUILayout.Button("5x"))
            Time.timeScale = 5f;

        if (GUILayout.Button("20x"))
            Time.timeScale = 20f;

        GUILayout.EndHorizontal();

        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
