using System;
using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    [System.Serializable]
    public class PopulationState
    {
        public int civilians;
        public int conscripts;      // drafted but not yet equipped (used in a later)
        public int soldiers;
        public int Total => civilians + conscripts + soldiers;
    }

    /// <summary> Characters save informations (future HP, speciality etc will be added/summary>
    [Serializable]
    public class CharacterSave
    {
        public string id;
        public Inventory inventory;
        public float stamina = 100f;    // 0..100, high is good
        public float hunger = 0f;       // 0..100  high is bad
    }

    public enum BuildingCondition { Intact, Broken}

    /// <summary>Saved condition of one building (addressed by the building id).</summary>
    [Serializable]
    public class BuildingSave
    {
        public string id;
        public BuildingCondition condition;
    }

    /// <summary>One step of a task after generation. Values are resolved and saved here.</summary>
    [Serializable]
    public class ObjectiveProgress
    {
        public ObjectiveType type;
        public string itemId;       // resolved when the task was generated
        public int amount;          // target amount
        public int baseline;        // stock when this step became active
    }

    /// <summary>Runtime progress of one task. Only ids and numbers, so it saves cleanly.</summary>
    [Serializable]
    public class TaskProgress
    {
        public string taskId;
        public List<ObjectiveProgress> objectives = new List<ObjectiveProgress>();
        public int objectiveIndex;      // the active step
        public bool completed;
    }

    /// <summary>The whole saveable game state. ONE shared object: everyone holds a reference to it.</summary>
    [Serializable]
    public class GameState
    {
        public int day = 1;
        public Phase phase = Phase.Morning;
        public float phaseElapsed;          //how much second passed from start of phase
        public PopulationState population = new PopulationState();
        public Inventory storage;            // storage - limit sets from GameManager
        public List<CharacterSave> characters = new List<CharacterSave>();
        public float tonightRaidChance;
        public float prosperity;             // 0..100, village wellbeing

        // tasks
        public int tasksDay;                 // the day the tasks were generated for
        public List<TaskProgress> dailyTasks = new List<TaskProgress>();

        // buildings
        public List<BuildingSave> buildings = new List<BuildingSave>();
        public int buildingsRepaired;    // total repairs so far (repair tasks count the difference)

        // ids of the trees that were already chopped (they stay gone after a load)
        public List<string> choppedTrees = new List<string>();

        public int soldiersTrained;      // total soldiers trained so far (training tasks count the difference)

        // unrest and diplomacy
        public float unrest;            // 0..100, how close the people are to a revolt
        public int deserters;           // conscripts who ran away and wait to be found
        public int desertersReturned;   // counters for tasks (they count the difference)
        public int settlersArrived;

        // night raids
        public int raidEnemies;         // enemies coming tonight (0 = no raid pending)
        public int raidsRepelled;
        public int raidsLost;
        public int soldiersLost;

        public List<GateState> gates = new List<GateState>();

        /// <summary>Soldiers who stand at the gates.</summary>
        public int TotalGarrison
        {
            get
            {
                int sum = 0;
                foreach (GateState gate in gates) sum += gate.garrison;
                return sum;
            }
        }

        /// <summary>Soldiers who are not at a gate (only they can be sent, discharged...).</summary>
        public int FreeSoldiers => Mathf.Max(0, population.soldiers - TotalGarrison);


        // trade
        public int lastMerchantDay;                 // the day of the last caravan visit
        public List<TradeRecord> tradeLedger = new List<TradeRecord>();

        // the bridge
        public BridgeState bridge = new BridgeState();

        // the war and the end of the game
        public GameResult result;           // None while the game is running
        public int resultDay;
        public string resultText;
        public int enemyVillageLosses;      // enemy defenders killed in the earlier assaults
        public int assaultsLaunched;

        // the upgrades of the village
        public int weaponLevel;             // stronger soldiers
        public int wallLevel;               // stronger gates

        /// <summary>How much was traded today under this key.</summary>
        public int TradedToday(string key)
        {
            foreach (TradeRecord r in tradeLedger)
                if (r.key == key && r.day == day) return r.amount;
            return 0;
        }

        public void RecordTrade(string key, int amount)
        {
            if (amount <= 0) return;

            foreach (TradeRecord r in tradeLedger)
            {
                if (r.key != key) continue;

                if (r.day != day) { r.day = day; r.amount = 0; }        // a new day: the old count is forgotten
                r.amount += amount;
                return;
            }

            tradeLedger.Add(new TradeRecord { key = key, day = day, amount = amount });
        }

        public void ChangeUnrest(float delta)
        {
            unrest = Mathf.Clamp(unrest + delta, 0f, 100f);
        }

        /// <summary>Returns the saved data of a character, creates it on first use.</summary>
        public CharacterSave GetCharacter(string id, int slots)
        {
            foreach (var c in characters)
                if (c.id == id) return c;

            var created = new CharacterSave { id = id, inventory = new Inventory(slots) };
            characters.Add(created);
            return created;
        }

        /// <summary>Returns the saved data of a character or null.</summary>
        public CharacterSave FindCharacter(string id)
        {
            foreach (var c in characters)
                if (c.id == id) return c;
            return null;
        }

        /// <summary> Returns characters inventory, creates if it is null</summary>
        public Inventory GetCharacterInventory(string id, int slots)
        {
            return GetCharacter(id, slots).inventory;
        }

        /// <summary>Returns the saved condition of a building, creates an intact one on first use.</summary>
        public BuildingSave GetBuilding(string id)
        {
            foreach (var b in buildings)
                if (b.id == id) return b;

            var created = new BuildingSave { id = id, condition = BuildingCondition.Intact };
            buildings.Add(created);
            return created;
        }

        public int CountBroken()
        {
            int count = 0;
            foreach (var b in buildings)
                if (b.condition == BuildingCondition.Broken) count++;
            return count;
        }
    }
}
