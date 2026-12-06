using UnityEngine;
using _3DRPGPrototype;

/// <summary>Temporary test buttons: add items straight into the storage.</summary>
/// <summary>Temporary test buttons: add items straight into the storage, break buildings, change the unrest.</summary>
/// <summary>Temporary test buttons: add items straight into the storage, break buildings, change the unrest, raids.</summary>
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

        GUILayout.BeginArea(new Rect(Screen.width - 420, 370, 260, 470), GUI.skin.box);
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

        GUILayout.EndArea();
    }
}