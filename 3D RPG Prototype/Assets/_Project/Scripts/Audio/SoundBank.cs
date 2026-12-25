using System;
using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The list of all sounds. To change a sound, put another file into its Clips list in the Inspector.
    /// Several clips = a random one is played every time, so repeated work does not sound like a machine.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundBank", menuName = "Village/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [HideInInspector] public string name;       // only the title of the row in the Inspector
            public SoundId id;
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("0.1 = every time up to 10% higher or lower")]
            [Range(0f, 0.3f)] public float pitchChange;
        }

        public List<Entry> sounds = new List<Entry>();

        Dictionary<SoundId, Entry> byId;

        void OnEnable()
        {
            byId = null;
        }

        void OnValidate()
        {
            byId = null;
        }

        /// <summary>The entry of a sound, or null when it is missing or has no clip.</summary>
        public Entry Find(SoundId id)
        {
            if (byId == null)
            {
                byId = new Dictionary<SoundId, Entry>();
                foreach (Entry e in sounds) if (e != null) byId[e.id] = e;
            }

            return byId.TryGetValue(id, out Entry entry) && entry.clips != null && entry.clips.Length > 0 ? entry : null;
        }

        public static AudioClip Pick(Entry entry)
        {
            return entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
        }
    }
}
