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

        var s = game.State;
        var clock = cycle.Clock;

        GUILayout.BeginArea(new Rect(10, 10, 340, 360), GUI.skin.box);

        // Day and Phase
        GUILayout.Label($"Day: {s.day} | Phase: {s.phase}");

        // Remaining time
        if(clock.IsTimed)
            GUILayout.Label($"Remaining: {cycle.Clock.Remaining:0}s");
        else
            GUILayout.Label("Meeting: Waiting for player skip");

        // Population info
        GUILayout.Label($"People: {s.population.civilians} + {s.population.conscripts} + {s.population.soldiers} = {s.population.Total}");

        // Storage: Only shows items more than 0
        GUILayout.Space(6);
        GUILayout.Label("Storage:");
        foreach (var item in game.Items.All)
        {
            if (item == null) continue;
            int n = s.storage.CountOf(item.id);
            if (n > 0) GUILayout.Label($" {item.displayName}: {n}");
        }

        GUILayout.Space(8);
        // Next phase button
        if (GUILayout.Button("Next Phase")) cycle.NextPhase();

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
