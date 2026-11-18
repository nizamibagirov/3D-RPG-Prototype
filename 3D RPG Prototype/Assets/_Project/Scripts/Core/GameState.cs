using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    [System.Serializable]
    public class PopulationState
    {
        public int civilians;
        public int soldiers;
        public int Total => civilians + soldiers;
    }

    /// <summary> Characters save informations (future HP, speciality etc will be added/summary>
    [Serializable]
    public class CharacterSave
    {
        public string id;
        public Inventory inventory;
    }

    [System.Serializable]
    public class GameState
    {
        public int day = 1;
        public Phase phase = Phase.Morning;
        public float phaseElapsed;          //how much second passed from start of phase
        public PopulationState population = new PopulationState();
        public Inventory storage = new Inventory();     // storage - limit sets from GameManager
        public List<CharacterSave> characters = new List<CharacterSave>();
        public float tonightRaidChance;

        /// <summary> Returns characters inventory, creates if it is null</summary>
        public Inventory GetCharacterInventory(string id, int slots)
        {
            foreach (var c in characters)
                if (c.id == id) return c.inventory;

            var created = new CharacterSave { id = id, inventory = new Inventory(slots) };
            characters.Add(created);
            return created.inventory;
        }
    }
}
