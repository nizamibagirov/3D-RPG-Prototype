using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Finds the buildings, applies daily wear and tracks the housing capacity.</summary>
    [RequireComponent(typeof(GameManager))]
    public class BuildingManager : MonoBehaviour
    {
        GameManager game;
        RepairableBuilding[] buildings = new RepairableBuilding[0];
        int lastHomeless;

        /// <summary>Total housing of all intact houses.</summary>
        public int HousingCapacity
        {
            get
            {
                int total = 0;
                foreach (RepairableBuilding b in buildings)
                    if (b != null && !b.IsBroken) total += b.HousingCapacity;
                return total;
            }
        }

        public int HouseCount
        {
            get
            {
                int count = 0;
                foreach (RepairableBuilding b in buildings)
                    if (b != null && b.HousingCapacity > 0) count++;
                return count;
            }
        }

        public int BrokenCount => game != null && game.State != null ? game.State.CountBroken() : 0;

        /// <summary>How many people have no housing right now (0 when there are no houses at all).</summary>
        public int Homeless => game != null && game.State != null ? CurrentHomeless() : 0;

        /// <summary>Free places in the houses (0 when there are no houses or nobody can be added).</summary>
        public int FreeHousing => game != null && game.State != null && HouseCount > 0
            ? Mathf.Max(0, HousingCapacity - game.State.population.Total)
            : 0;

        void Start()
        {
            game = GetComponent<GameManager>();
            if (game.State == null)
            {
                Debug.LogError("BuildingManager: GameState is missing.");
                enabled = false;
                return;
            }

            // buildings are placed in the scene for now (spawned ones will register themselves later)
            buildings = FindObjectsByType<RepairableBuilding>(FindObjectsSortMode.None);

            lastHomeless = CurrentHomeless();

            GameEvents.OnDayChanged += OnDayChanged;
            GameEvents.OnBuildingsChanged += ReportHousing;
        }

        void OnDestroy()
        {
            GameEvents.OnDayChanged -= OnDayChanged;
            GameEvents.OnBuildingsChanged -= ReportHousing;
        }

        void OnDayChanged(int day)
        {
            ApplyWear();
        }

        // ---------- Wear and breaking ----------

        void ApplyWear()
        {
            float chance = game.Config.dailyWearChance;
            bool anyBroke = false;

            foreach (RepairableBuilding b in buildings)
            {
                if (b == null || !b.CanBreak || b.IsBroken) continue;
                if (Random.value >= chance) continue;

                b.SetBroken(true);
                GameMessages.Show($"{b.displayName} has broken down", MessageKind.Warning);
                anyBroke = true;
            }

            if (anyBroke) GameEvents.RaiseBuildingsChanged();
        }

        /// <summary>Debug: breaks one random intact building. Returns false when there is none.</summary>
        public bool BreakRandom()
        {
            var candidates = new List<RepairableBuilding>();
            foreach (RepairableBuilding b in buildings)
            {
                if (b != null && b.CanBreak && !b.IsBroken) candidates.Add(b);
            }
            if (candidates.Count == 0) return false;

            RepairableBuilding picked = candidates[Random.Range(0, candidates.Count)];
            picked.SetBroken(true);

            GameMessages.Show($"{picked.displayName} has broken down", MessageKind.Warning);
            GameEvents.RaiseBuildingsChanged();
            return true;
        }

        // ---------- Housing ----------

        int CurrentHomeless()
        {
            if (HouseCount == 0) return 0;
            return Mathf.Max(0, game.State.population.Total - HousingCapacity);
        }

        void ReportHousing()
        {
            if (HouseCount == 0) return;

            int homeless = CurrentHomeless();

            if (homeless > 0)
                GameMessages.Show($"{homeless} people have no housing (capacity {HousingCapacity})", MessageKind.Warning);
            else if (lastHomeless > 0)
                GameMessages.Show("Everyone is housed again", MessageKind.Success);

            lastHomeless = homeless;
        }
    }
}
