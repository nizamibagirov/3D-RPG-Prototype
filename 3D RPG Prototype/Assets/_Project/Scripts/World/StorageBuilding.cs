using UnityEngine;

namespace _3DRPGPrototype
{
    public class StorageBuilding:Interactable
    {
        [SerializeField] float deployDuration = 2f;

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
                a.Inventory.MoveAllTo(gm.State.storage, gm.Items);
            });
        }
    }
}
