using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Temporary IMGUI panel: population, the conscription slider and the daily economy. Replaced in the UI pass.</summary>
    public class PopulationPanel : MonoBehaviour
    {
        GameManager game;
        PopulationManager population;
        EconomyManager economy;

        private void Awake()
        {
            game = GetComponent<GameManager>();
            population = GetComponent<PopulationManager>();
            economy = GetComponent<EconomyManager>();
        }

        void OnGUI()
        {
            if (game == null || game.State == null || population == null || economy == null) return;

            PopulationState pop = game.State.population;

            GUILayout.BeginArea(new Rect(10, 380, 340, 290), GUI.skin.box);

            GUILayout.Label($"Population: {pop.Total}");
            GUILayout.Label($"  Civilians {pop.civilians} | Conscripts {pop.conscripts} | Soldiers {pop.soldiers}");

            // the slider works only in the morning
            bool morning = population.CanChangeConscripts;
            GUILayout.Space(4);
            GUILayout.Label(morning ? "Conscripts (change it now, it is morning):"
                                    : "Conscripts (can only be changed in the morning):");

            GUI.enabled = morning;
            float value = GUILayout.HorizontalSlider(pop.conscripts, 0f, Mathf.Max(1, population.MaxConscripts));
            int target = Mathf.RoundToInt(value);
            if (target != pop.conscripts) population.SetConscripts(target);
            GUI.enabled = true;

            // daily food and production preview
            GUILayout.Space(6);
            ItemData food = game.Config.foodItem;
            int need = economy.DailyFoodNeed;

            if (food != null)
                GUILayout.Label($"Daily {food.displayName}: need {need}, in storage {game.State.storage.CountOf(food.id)}");

            GUILayout.Label($"Expected production (x{economy.ProductionMultiplier:0.##}):");

            int producedFood = 0;
            foreach (ItemAmount entry in economy.PreviewProduction())
            {
                GUILayout.Label($"   {entry.item.displayName} +{entry.amount}");
                if (food != null && entry.item == food) producedFood = entry.amount;
            }

            if (food != null)
            {
                int net = producedFood - need;
                GUILayout.Label($"Net {food.displayName} per day: {(net >= 0 ? "+" : "")}{net}");
            }

            GUILayout.EndArea();
        }
    }
}
