using UnityEngine;
using _3DRPGPrototype;

/// <summary>Temporary test buttons: add items straight into the storage.</summary>
public class DebugCheats : MonoBehaviour
{
    GameManager game;

    void Awake()
    {
        game = GetComponent<GameManager>();
    }

    void OnGUI()
    {
        if (game == null || game.State == null || game.Items == null) return;

        GUILayout.BeginArea(new Rect(Screen.width - 420, 360, 200, 190), GUI.skin.box);
        GUILayout.Label("Cheats: add to storage");

        foreach (ItemData item in game.Items.All)
        {
            if (GUILayout.Button($"+10 {item.displayName}"))
                game.State.storage.Add(item, 10);
        }

        GUILayout.EndArea();
    }
}