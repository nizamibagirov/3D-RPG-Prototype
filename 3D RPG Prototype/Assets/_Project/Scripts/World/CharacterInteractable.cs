
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary> Makes a character right-slickable by other characters (opens both inventories.</summary>
    [RequireComponent(typeof(CharacterAgent))]
    public class CharacterInteractable:Interactable
    {
        CharacterAgent self;

        private void Awake()
        {
            self = GetComponent<CharacterAgent>();
        }

        void Reset()
        {
            displayName = "Character";
            interactDistance = 2.5f;
        }

        public override IJob CreateJob(CharacterAgent agent)
        {
            if (agent == self) return null;         // cannot trade with yourself

            // instant job: open both inventories as soon as the characters are close enough
            return new TimedJob("Trade", 0f, a =>
                TransferWindow.Instance.Open(a, self.DisplayName, self.Inventory, a.DisplayName, a.Inventory,
                                            counterpart: transform, maxDistance: interactDistance + 1f));
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            VitalsManager vitals = VitalsManager.Instance;
            if (vitals == null) return self.DisplayName;

            return $"<b>{self.DisplayName}</b>\n{vitals.Describe(self)}";
        }
    }
}
