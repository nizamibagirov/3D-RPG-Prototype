using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The sounds of a character model. Every sound is tied to a moment of an animation:
    /// the axe sounds exactly when it touches the tree. GameAudio adds this component by itself.
    /// </summary>
    [RequireComponent(typeof(CharacterActions))]
    public class CharacterSounds : MonoBehaviour
    {
        struct Cue
        {
            public float moment;        // 0..1 of the animation
            public SoundId sound;
            public float volume;

            public Cue(float moment, SoundId sound, float volume = 1f)
            {
                this.moment = moment;
                this.sound = sound;
                this.volume = volume;
            }
        }

        static readonly Dictionary<string, Cue[]> Cues = new Dictionary<string, Cue[]>
        {
            { "Walk", new[] { new Cue(0.27f, SoundId.Footstep, 0.7f), new Cue(0.77f, SoundId.Footstep, 0.7f) } },
            { "Run", new[] { new Cue(0.27f, SoundId.Footstep), new Cue(0.77f, SoundId.Footstep) } },
            { "Chop", new[] { new Cue(0.45f, SoundId.Swing), new Cue(0.55f, SoundId.AxeHit) } },
            { "Mine", new[] { new Cue(0.42f, SoundId.Swing), new Cue(0.52f, SoundId.PickHit) } },
            { "Hammer", new[] { new Cue(0.31f, SoundId.HammerHit), new Cue(0.81f, SoundId.HammerHit) } },
            { "Craft", new[] { new Cue(0.12f, SoundId.AnvilHit), new Cue(0.32f, SoundId.AnvilHit), new Cue(0.52f, SoundId.AnvilHit) } },
            { "Train", new[] { new Cue(0.14f, SoundId.Swing), new Cue(0.44f, SoundId.Swing), new Cue(0.64f, SoundId.Talk) } },
            { "Talk", new[] { new Cue(0.04f, SoundId.Talk), new Cue(0.36f, SoundId.Talk), new Cue(0.68f, SoundId.Talk) } },
            { "Order", new[] { new Cue(0.06f, SoundId.Talk), new Cue(0.56f, SoundId.Talk) } },
            { "PickUp", new[] { new Cue(0.40f, SoundId.PickUp) } },
            { "Place", new[] { new Cue(0.22f, SoundId.PickUp), new Cue(0.66f, SoundId.PutDown) } },
            { "Eat", new[] { new Cue(0.22f, SoundId.Eat), new Cue(0.72f, SoundId.Eat) } }
        };

        CharacterActions actions;
        CharacterAgent agent;
        float voice = 1f;

        string clip;
        float before;

        void Awake()
        {
            actions = GetComponent<CharacterActions>();
            agent = GetComponentInParent<CharacterAgent>();

            string id = agent != null && agent.CharacterId != null ? agent.CharacterId.ToLowerInvariant() : "";
            if (id.Contains("engineer")) voice = 0.86f;         // an old man
            if (id.Contains("diplomat")) voice = 1.12f;
        }

        void LateUpdate()
        {
            string now = actions.Current;
            float time = actions.CurrentTime;

            // a new animation, or the same one from the beginning
            if (now != clip || time < before)
            {
                clip = now;
                before = time;
            }

            if (clip != null && Cues.TryGetValue(clip, out Cue[] cues))
            {
                foreach (Cue cue in cues)
                {
                    // the moment was passed since the last frame (the time of a loop only grows: 1.55, 2.55...)
                    if (Mathf.Floor(time - cue.moment) > Mathf.Floor(before - cue.moment)) Make(cue);
                }
            }

            before = time;
        }

        void Make(Cue cue)
        {
            SoundId sound = cue.sound;

            // only the blacksmith has an anvil
            if (sound == SoundId.AnvilHit && agent != null && agent.Target != null
                && !agent.Target.name.ToLowerInvariant().Contains("smith")) sound = SoundId.HammerHit;

            GameAudio.PlayAt(sound, transform.position + Vector3.up, cue.volume, sound == SoundId.Talk ? voice : 1f);
        }
    }
}
