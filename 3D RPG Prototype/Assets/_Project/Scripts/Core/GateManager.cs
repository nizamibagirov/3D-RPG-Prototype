using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The rules of the gates: garrison, deployed items, defense points. The data lives in GameState.gates.</summary>
    [RequireComponent(typeof(GameManager))]
    public class GateManager : MonoBehaviour
    {
        public static GateManager Instance { get; private set; }

        GameManager game;

        GameState State => game.State;
        BalanceConfig Cfg => game.Config;

        private void Awake()
        {
            Instance = this;
            game = GetComponent<GameManager>();
            GameEvents.OnDayChanged += OnDayChanged;
        }

        void OnDestroy()
        {
            GameEvents.OnDayChanged -= OnDayChanged;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            // soldiers died or deserted somewhere: the garrisons can not be bigger than the army
            if (State != null && State.TotalGarrison > State.population.soldiers) TrimToSoldiers();
        }

        /// <summary>Called by every Gate object when the scene starts. Finds or creates its saved data.</summary>
        public GateState Register(string id, string displayName)
        {
            foreach (GateState gate in State.gates)
            {
                if (gate.id != id) continue;
                gate.name = displayName;
                return gate;
            }

            var created = new GateState { id = id, name = displayName };
            State.gates.Add(created);
            State.gates.Sort((a, b) => string.CompareOrdinal(a.id, b.id));     // always the same order
            return created;
        }

        // ---------- Defense ----------

        public DefenseItem FindDefense(string itemId)
        {
            if (Cfg.defenseItems == null) return null;

            foreach (DefenseItem def in Cfg.defenseItems)
            {
                if (def.item != null && def.item.id == itemId) return def;
            }
            return null;
        }

        public float DefensePoints(GateState gate)
        {
            float sum = WallPoints;         // the walls protect every gate
            foreach (DeployedItem d in gate.deployed)
            {
                DefenseItem def = FindDefense(d.itemId);
                if (def != null) sum += d.count * def.defensePoints;
            }
            return sum;
        }

        /// <summary>Defense points of the walls (the same for every gate).</summary>
        public float WallPoints => WarRules.WallPoints(Cfg, State);

        /// <summary>Enemy power reduction (0..max) for a number of defense points. Saturating curve.</summary>
        public float ReductionFor(float points)
        {
            if (points <= 0f) return 0f;
            return Cfg.maxEnemyPowerReduction * points / (points + Cfg.defenseHalfPoints);
        }

        public float EnemyReduction(GateState gate) => ReductionFor(DefensePoints(gate));

        public void Deploy(GateState gate, ItemData item, int amount)
        {
            if (item == null || amount <= 0) return;

            foreach (DeployedItem d in gate.deployed)
            {
                if (d.itemId != item.id) continue;
                d.count += amount;
                return;
            }

            gate.deployed.Add(new DeployedItem { itemId = item.id, count = amount });
        }

        /// <summary>The deployed items wear out a little every day, so the gates always need new supplies.</summary>
        void OnDayChanged(int day)
        {
            if (Cfg.dailyDefenseWear <= 0f) return;

            foreach (GateState gate in State.gates)
            {
                if (gate.deployed.Count == 0) continue;

                for (int i = gate.deployed.Count - 1; i >= 0; i--)
                {
                    gate.deployed[i].count *= 1f - Cfg.dailyDefenseWear;
                    if (gate.deployed[i].count < 0.05f) gate.deployed.RemoveAt(i);
                }

                float points = DefensePoints(gate);
                GameMessages.Show($"{gate.name}: the defense wore down to {points:0} points (enemy -{ReductionFor(points):P0})");
            }
        }

        /// <summary>After a raid at the gate the deployed items wear out much more.</summary>
        public void WearAfterRaid(GateState gate)
        {
            for (int i = gate.deployed.Count - 1; i >= 0; i--)
            {
                DeployedItem d = gate.deployed[i];
                DefenseItem def = FindDefense(d.itemId);
                float wear = def != null ? def.wearPerRaid : 0f;

                d.count *= 1f - wear;
                if (d.count < 0.05f) gate.deployed.RemoveAt(i);
            }
        }

        public string DeployedText(GateState gate)
        {
            if (gate.deployed.Count == 0) return "nothing";

            var parts = new List<string>();
            foreach (DeployedItem d in gate.deployed)
            {
                DefenseItem def = FindDefense(d.itemId);
                string itemName = def != null && def.item != null ? def.item.displayName : d.itemId;
                parts.Add($"{itemName} x{d.count:0.#}");
            }
            return string.Join(", ", parts);
        }

        // ---------- Garrison ----------

        /// <summary>Sets the garrison of a gate (never more than the soldiers who are not at the other gates).</summary>
        public void SetGarrison(GateState gate, int value)
        {
            int others = State.TotalGarrison - gate.garrison;
            gate.garrison = Mathf.Clamp(value, 0, Mathf.Max(0, State.population.soldiers - others));
        }

        public void TrimToSoldiers()
        {
            for (int i = State.gates.Count - 1; i >= 0 && State.TotalGarrison > State.population.soldiers; i--)
            {
                GateState gate = State.gates[i];
                int excess = State.TotalGarrison - State.population.soldiers;
                gate.garrison = Mathf.Max(0, gate.garrison - excess);
            }
        }
    }
}
