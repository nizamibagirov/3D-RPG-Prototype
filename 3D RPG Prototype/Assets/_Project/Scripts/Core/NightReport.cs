using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>What happened during one night. Filled by the NightManager, shown by the NightSequence and the MorningWindow.</summary
    public class NightReport
    {
        public struct Line
        {
            public string text;
            public MessageKind kind;
        }

        public bool raid;                   // was there a raid at all
        public int enemies;
        public string commanderName;        // null = no comander  
        public bool breached;
        public int soldiersLost;
        public int raidersKilled;

        public readonly List<Line> lines = new List<Line>();

        /// <summary>Receives the messages that the systems send during the raid (see GameMessages.Interceptor).</summary>
        public void Capture(string text, MessageKind kind)
        {
            lines.Add(new Line { text = text, kind = kind });
        }
    }
}
