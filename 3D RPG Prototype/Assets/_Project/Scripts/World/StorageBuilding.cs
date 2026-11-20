using UnityEngine;

namespace _3DRPGPrototype
{
    public class StorageBuilding:Interactable
    {
        [SerializeField] float deployDuration = 0f;

        void Reset()
        {
            displayName = "Storage";
            interactDistance = 3.5f;
        }

        public override IJob CreateJob(CharacterAgent agent)
        {
            return new TimedJob("Deploying to storage", deployDuration, a =>
            {
                var gm = GameManager.Instance;
                TransferWindow.Instance.Open(a, "Storage", gm.State.storage, a.DisplayName, a.Inventory,
                                             counterpart: transform, maxDistance: interactDistance + 1f);
            });
        }
    }
}
