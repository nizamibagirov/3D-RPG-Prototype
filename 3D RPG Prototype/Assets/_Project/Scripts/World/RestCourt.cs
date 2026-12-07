using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>The rest court: a character rests and gets his stamina back. A short nap or a long sleep.</summary>
    public class RestCourt : CrisisStation
    {
        [Header("Nap")]
        [SerializeField, Min(1f)] float napSeconds = 4f;
        [SerializeField, Min(1f)] float napRestore = 25f;

        [Header("Sleep")]
        [SerializeField, Min(1f)] float sleepSeconds = 10f;
        [SerializeField, Min(1f)] float sleepRestore = 60f;

        VitalsManager Vitals => VitalsManager.Instance;

        void Reset()
        {
            displayName = "Rest court";
            interactDistance = 3.5f;
        }

        protected override string UnavailableReason()
        {
            return Vitals == null ? "VitalsManager is missing on the Game object" : null;
        }

        protected override string WindowHeader()
        {
            CharacterAgent who = CharacterRoster.Instance != null ? CharacterRoster.Instance.Selected : null;
            return who != null ? $"{who.DisplayName}: {Vitals.Describe(who)}" : "";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            return new List<CrisisTab>
            {
                MakeTab(agent, "Nap", "A short rest.", napSeconds, napRestore),
                MakeTab(agent, "Sleep", "A long sleep: slower, but much stronger.", sleepSeconds, sleepRestore)
            };
        }

        CrisisTab MakeTab(CharacterAgent agent, string title, string intro, float seconds, float restore)
        {
            var tab = new CrisisTab
            {
                title = title,
                intro = intro,
                kind = JobKind.None,
                seconds = seconds
            };

            tab.preview = values =>
            {
                float before = Vitals.Stamina(agent);
                float after = Mathf.Min(VitalsManager.Max, before + restore);
                return $"Stamina: {before:0} -> <b>{after:0}</b>";
            };

            tab.blockedReason = values =>
                Vitals.Stamina(agent) >= VitalsManager.Max - 0.5f ? "Already fully rested." : null;

            tab.execute = (a, values) =>
            {
                Vitals.Rest(a, restore);
                Debug.Log($"[RestCourt] {a.DisplayName} rested, stamina now {Vitals.Stamina(a):0}");
                GameMessages.Show($"{a.DisplayName} rested (stamina {Vitals.Stamina(a):0})", MessageKind.Success);
            };

            return tab;
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            return $"<b>{displayName}</b>\nRight-click to rest";
        }
    }
}