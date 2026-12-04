using UnityEngine;
using _3DRPGPrototype;

/// <summary>Temporary test buttons: add items straight into the storage.</summary>
public class DebugCheats : MonoBehaviour
{
    GameManager game;
    BuildingManager buildings;

    void Awake()
    {
        game = GetComponent<GameManager>();
        buildings = GetComponent<BuildingManager>();
    }

    void OnGUI()
    {
        if (game == null || game.State == null || game.Items == null) return;

        GUILayout.BeginArea(new Rect(Screen.width - 420, 370, 260, 330), GUI.skin.box);
        GUILayout.Label("Cheats: add to storage");

        foreach (ItemData item in game.Items.All)
        {
            if (item == null) continue;

            GUILayout.BeginHorizontal();

            if (GUILayout.Button($"+2 {item.displayName}"))
                game.State.storage.Add(item, 2);

            if (GUILayout.Button("+20", GUILayout.Width(50)))
                game.State.storage.Add(item, 20);

            GUILayout.EndHorizontal();
        }

        if (buildings != null && GUILayout.Button("Break random building"))
            buildings.BreakRandom();

        GUILayout.EndArea();
    }
}