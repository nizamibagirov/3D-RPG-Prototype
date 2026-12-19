using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Where one character stood (the character data itself is in the GameState).</summary>
    [Serializable]
    public class AgentSave
    {
        public string id;
        public Vector3 position;
        public float yaw;
    }

    /// <summary>One item lying on the ground (dropped by a tree, a crafting station...).</summary>
    [Serializable]
    public class DropSave
    {
        public string itemId;
        public int amount;
        public Vector3 position;
    }

    /// <summary>The first fields of every save: enough to list the slots without loading the whole game.</summary>
    public class SaveHeader
    {
        public int version;
        public string savedAt;
        public int day;
        public string phase;
    }

    /// <summary>One save file: the header fields, the whole game state and the things that live in the scene.</summary>
    [Serializable]
    public class SaveData
    {
        public int version;
        public string savedAt;
        public int day;
        public string phase;

        public GameState state;
        public List<AgentSave> agents = new List<AgentSave>();
        public string selectedId;

        // things lying on the ground (old saves have none: the list stays empty)
        public List<DropSave> drops = new List<DropSave>();
    }
}
