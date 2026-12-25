using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>The three volume sliders in the game menu.</summary>
    public class SoundSettingsView : MonoBehaviour
    {
        [Tooltip("Music, effects, ambience")]
        public Slider[] sliders;
        public TextMeshProUGUI[] labels;

        float nextSample;

        void Awake()
        {
            for (int i = 0; i < sliders.Length; i++)
            {
                var channel = (SoundChannel)i;          // copy for the lambda
                sliders[i].onValueChanged.AddListener(value => Change(channel, value));
            }
        }

        void OnEnable()
        {
            for (int i = 0; i < sliders.Length; i++)
            {
                sliders[i].SetValueWithoutNotify(SoundSettings.Get((SoundChannel)i) * 100f);
                ShowNumber(i);
            }
        }

        void OnDisable()
        {
            PlayerPrefs.Save();
        }

        void Change(SoundChannel channel, float value)
        {
            SoundSettings.Set(channel, value / 100f);
            ShowNumber((int)channel);

            // let the player hear how loud the effects are
            if (channel != SoundChannel.Effects || Time.unscaledTime < nextSample) return;
            nextSample = Time.unscaledTime + 0.25f;
            GameAudio.Play(SoundId.HammerHit);
        }

        void ShowNumber(int i)
        {
            UIHelper.SetText(labels[i], Mathf.RoundToInt(sliders[i].value) + "%");
        }
    }
}
