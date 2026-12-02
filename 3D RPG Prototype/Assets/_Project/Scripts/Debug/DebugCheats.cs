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

        GUILayout.BeginArea(new Rect(Screen.width - 420, 370, 200, 260), GUI.skin.box);
        GUILayout.Label("Cheats: add to storage");

        foreach (ItemData item in game.Items.All)
        {
            if (GUILayout.Button($"+2 {item.displayName}"))
                game.State.storage.Add(item, 2);
        }

        if (buildings != null && GUILayout.Button("Break random building"))
            buildings.BreakRandom();

        GUILayout.EndArea();
    }
}