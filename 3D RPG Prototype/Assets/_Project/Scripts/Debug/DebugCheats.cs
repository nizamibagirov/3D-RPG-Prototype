using UnityEngine;
using UnityEngine.InputSystem;
using _3DRPGPrototype;

/// <summary>
/// Test buttons: add items to the storage, break buildings, change the unrest, raids, soldiers, gold.
/// The C key opens and closes the panel (it is closed when the game starts).
/// The IMGUI panel exists only in the Editor and in Development Builds; a release build has no cheats.
/// </summary>
public class DebugCheats : MonoBehaviour
{
    GameManager game;
    BuildingManager buildings;

    Vector2 scroll;   // scroll position of the cheats panel
    bool open;        // the C key changes it

    void Awake()
    {
        game = GetComponent<GameManager>();
        buildings = GetComponent<BuildingManager>();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) open = !open;
    }

    void OnGUI()
    {
        if (!open) return;
        if (game == null || game.State == null || game.Items == null) return;

        // the height follows the window, the content scrolls
        GUILayout.BeginArea(new Rect(Screen.width - 420, 370, 260, Mathf.Max(150f, Screen.height - 380f)), GUI.skin.box);
        scroll = GUILayout.BeginScrollView(scroll);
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

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Unrest +20")) game.State.ChangeUnrest(20f);
        if (GUILayout.Button("Unrest -20")) game.State.ChangeUnrest(-20f);
        GUILayout.EndHorizontal();

        if (GUILayout.Button("Make 2 conscripts desert"))
        {
            PopulationState pop = game.State.population;
            int count = Mathf.Min(2, pop.conscripts);
            pop.conscripts -= count;
            game.State.deserters += count;
        }

        // raids: press it in the Evening (the chance is recalculated at the start of the evening), then Next Phase
        if (GUILayout.Button("Raid tonight (100%)"))
            game.State.tonightRaidChance = 1f;

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Soldiers +10")) game.State.population.soldiers += 10;
        if (GUILayout.Button("Soldiers -10"))
            game.State.population.soldiers = Mathf.Max(0, game.State.population.soldiers - 10);
        GUILayout.EndHorizontal();

        if (game.Config.goldItem != null && GUILayout.Button("Remove all gold"))
        {
            int gold = game.State.storage.CountOf(game.Config.goldItem.id);
            if (gold > 0) game.State.storage.Remove(game.Config.goldItem.id, gold);
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
#endif
}