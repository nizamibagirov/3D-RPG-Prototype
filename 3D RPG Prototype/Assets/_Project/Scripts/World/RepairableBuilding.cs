using _3DRPGPrototype;
using System.Text;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>A building that can be broken and repaired. A house also adds housing capacity while intact.</summary>
    public class RepairableBuilding : Interactable
    {
        [Header("Identity")]
        [Tooltip("Unique save key. Two buildings must never share the same id")]
        [SerializeField] string buildingId = "house_1";

        [Header("Effects")]
        [Tooltip("How many people live here while the building is intact (0 = not a house")]
        [SerializeField] int housingCapacity = 0;
        [Tooltip("When false, the building never breaks by itself (wear")]
        [SerializeField] bool canBreak = true;

        [Header("Repair")]
        [SerializeField] float repairDuration = 20f;
        [Tooltip("Materials taken from the inventory of the character who repairs")]
        [SerializeField] ItemAmount[] repairCost;

        [Header("Look")]
        [Tooltip("Optional: shown while the building is intact. When both models are set, the color tint is not used")]
        [SerializeField] GameObject intactModel;
        [Tooltip("Optional: shown while the building is broken")]
        [SerializeField] GameObject brokenModel;
        [Tooltip("Fallback when there are no models: this renderer is tinted with the broken color")]
        [SerializeField] Renderer visual;
        [SerializeField] Color brokenColor = new Color(0.25f, 0.2f, 0.2f);

        Color intactColor = Color.white;

        public string BuildingId => buildingId;
        public int HousingCapacity => housingCapacity;
        public bool CanBreak => canBreak;

        public bool IsBroken
        {
            get
            {
                BuildingSave save = Save;
                return save != null && save.condition == BuildingCondition.Broken;
            }
        }

        // looked up by id every time, so it stays valid after the state is replaced (loading)
        BuildingSave Save
        {
            get
            {
                GameManager gm = GameManager.Instance;
                return gm != null && gm.State != null ? gm.State.GetBuilding(buildingId) : null;
            }
        }

        void Reset()
        {
            displayName = "House";
            interactDistance = 3.5f;
        }

        private void Awake()
        {
            // the tint is only needed when there are no models to swap
            if (!HasModels)
            {
                if (visual == null) visual = GetComponentInChildren<Renderer>();
                if (visual != null) intactColor = visual.material.color;
            }

            ApplyVisual();
        }

        /// <summary>Breaks or restores the building (the caller raises GameEvents.OnBuildingsChanged).</summary>
        public void SetBroken(bool broken)
        {
            BuildingSave save = Save;
            if (save == null) return;

            save.condition = broken ? BuildingCondition.Broken : BuildingCondition.Intact;
            ApplyVisual();
        }

        bool HasModels => intactModel != null && brokenModel != null;

        void ApplyVisual()
        {
            bool broken = IsBroken;

            if (HasModels)
            {
                intactModel.SetActive(!broken);
                brokenModel.SetActive(broken);
                return;
            }

            if (visual != null) visual.material.color = broken ? brokenColor : intactColor;
        }

        // ---------- Repair ----------

        public override IJob CreateJob(CharacterAgent agent)
        {
            if (!IsBroken)
            {
                GameMessages.Show($"{displayName} does not need repairs");
                return null;
            }

            if (!HasMaterials(agent, out string missing))
            {
                GameMessages.Show($"{agent.DisplayName}: missing {missing}", MessageKind.Warning);
                return null;
            }

            // materials are taken when the repair is finished (so cancelling loses nothing)
            return new TimedJob($"Repairing {displayName}", repairDuration, CompleteRepair, JobKind.Repair);
        }

        void CompleteRepair(CharacterAgent agent)
        {
            if (!IsBroken) return;      // someone else repaired it first

            // the materials may have been moved away while working
            if (!HasMaterials(agent, out string missing))
            {
                GameMessages.Show($"{agent.DisplayName}: repair failed, missing {missing}", MessageKind.Warning);
                return;
            }

            foreach (ItemAmount entry in repairCost)
            {
                if (entry.item != null)
                    agent.Inventory.Remove(entry.item.id, NeededAmount(entry, agent));
            }

            SetBroken(false);
            GameManager.Instance.State.buildingsRepaired++;

            GameMessages.Show($"{displayName} repaired", MessageKind.Success);
            GameEvents.RaiseBuildingsChanged();
        }

        /// <summary>Material amount for this character (a specialty can lower it, at least 1).</summary>
        int NeededAmount(ItemAmount entry, CharacterAgent agent)
        {
            return Mathf.Max(1, Mathf.RoundToInt(entry.amount * agent.CostFor(JobKind.Repair)));
        }

        bool HasMaterials(CharacterAgent agent, out string missing)
        {
            var sb = new StringBuilder();
            bool enough = true;

            foreach (ItemAmount entry in repairCost)
            {
                if (entry.item == null) continue;

                int need = NeededAmount(entry, agent);
                int have = agent.Inventory.CountOf(entry.item.id);
                if (have >= need) continue;

                enough = false;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append($"{need - have} {entry.item.displayName}");
            }

            missing = sb.ToString();
            return enough;
        }

        // ---------- Hover ----------
        public override string GetHoverText(CharacterAgent viewer)
        {
            var sb = new StringBuilder();

            if (!IsBroken)
            {
                sb.Append($"<b>{displayName}</b>");
                if (housingCapacity > 0) sb.Append($"\nHouses {housingCapacity} people");
                sb.Append("\nIn good condition");
                return sb.ToString();
            }

            sb.Append($"<b>{displayName}</b> <color=#ff6666>(broken)</color>");
            if (housingCapacity > 0) sb.Append($"\nHouses {housingCapacity} people once repaired");

            sb.Append("\nRepair cost:");
            foreach (ItemAmount entry in repairCost)
            {
                if (entry.item == null) continue;

                if (viewer == null)
                {
                    sb.Append($"\n  {entry.item.displayName}: {entry.amount}");
                    continue;
                }

                int need = NeededAmount(entry, viewer);
                int have = viewer.Inventory.CountOf(entry.item.id);
                string color = have >= need ? "#88ff88" : "#ff6666";
                sb.Append($"\n  <color={color}>{entry.item.displayName}: {have}/{need}</color>");
            }

            if (viewer != null)
            {
                float seconds = repairDuration / Mathf.Max(0.01f, viewer.SpeedFor(JobKind.Repair));
                sb.Append($"\nTime: {seconds:0.#} s");
                sb.Append("\nRight-click to repair");
            }
            else
            {
                sb.Append("\nSelect a character to repair");
            }

            return sb.ToString();
        }
    }
}
