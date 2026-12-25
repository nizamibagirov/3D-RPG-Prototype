using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The three volumes that the player chooses in the menu. They are remembered between games.</summary>
    public static class SoundSettings
    {
        static readonly float[] Defaults = { 0.6f, 0.75f, 0.7f };       // music, effects, ambience
        static readonly float[] values = { -1f, -1f, -1f };

        static string Key(SoundChannel channel) => "volume_" + channel;

        public static float Get(SoundChannel channel)
        {
            int i = (int)channel;
            if (values[i] < 0f) values[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(Key(channel), Defaults[i]));
            return values[i];
        }

        public static void Set(SoundChannel channel, float volume)
        {
            values[(int)channel] = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(Key(channel), values[(int)channel]);
        }

        /// <summary>The ear hears small volumes louder than the number says, so the slider is squared.</summary>
        public static float Gain(SoundChannel channel)
        {
            float v = Get(channel);
            return v * v;
        }
    }
}
