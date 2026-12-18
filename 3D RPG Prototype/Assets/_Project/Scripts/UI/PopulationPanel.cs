using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Logic of the population panel (the look is in the PopulationPanel prefab).</summary>
    public class PopulationPanel : MonoBehaviour
    {
        [SerializeField] PopulationPanelView panelPrefab;

        GameManager game;
        PopulationManager population;
        EconomyManager economy;
        PopulationPanelView view;

        readonly StringBuilder text = new StringBuilder();
        float nextRefresh;

        private void Awake()
        {
            game = GetComponent<GameManager>();
            population = GetComponent<PopulationManager>();
            economy = GetComponent<EconomyManager>();
        }

        private void Start()
        {
            if (panelPrefab == null || HudRoot.Instance == null)
            {
                Debug.LogError("PopulationPanel: the panel prefab is not assigned or there is no HudRoot in the scene.");
                enabled = false;
                return;
            }

            view = HudRoot.Instance.AddPanel(panelPrefab, HudSide.Left, 1);
            view.slider.wholeNumbers = true;
            view.slider.onValueChanged.AddListener(OnSliderChanged);
        }

        void OnSliderChanged(float value)
        {
            if (game == null || game.State == null || population == null) return;

            int target = Mathf.RoundToInt(value);
            if (target != game.State.population.conscripts) population.SetConscripts(target);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.2f;

            if (game == null || game.State == null || population == null || economy == null) return;

            PopulationState pop = game.State.population;

            view.header.text = $"<b>Population: {pop.Total}</b>\n" +
                               $"Civilians {pop.civilians} | Conscripts {pop.conscripts} | Soldiers {pop.soldiers}";

            // the slider works only in the morning
            bool morning = population.CanChangeConscripts;
            view.caption.text = morning ? "Conscripts (change it now, it is morning)"
                                        : "Conscripts (can only be changed in the morning)";

            view.slider.interactable = morning;
            view.slider.maxValue = Mathf.Max(1, population.MaxConscripts);
            view.slider.SetValueWithoutNotify(pop.conscripts);      // the game moved it, not the player

            text.Clear();
            ItemData food = game.Config.foodItem;
            int need = economy.DailyFoodNeed;

            if (food != null)
                text.AppendLine($"Daily {food.displayName}: need {need}, in storage {game.State.storage.CountOf(food.id)}");

            text.AppendLine($"Expected production (x{economy.ProductionMultiplier:0.##}):");

            int producedFood = 0;
            foreach (ItemAmount entry in economy.PreviewProduction())
            {
                text.AppendLine($"   {entry.item.displayName} +{entry.amount}");
                if (food != null && entry.item == food) producedFood = entry.amount;
            }

            if (food != null)
            {
                int net = producedFood - need;
                string color = net >= 0 ? "#99ff99" : "#ff8866";
                text.AppendLine($"Net {food.displayName} per day: <color={color}>{(net >= 0 ? "+" : "")}{net}</color>");
            }

            view.production.text = text.ToString().TrimEnd();
        }
    }
}
