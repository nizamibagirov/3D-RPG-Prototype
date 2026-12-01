using UnityEngine;

namespace _3DRPGPrototype
{
    public class ChoppableTree : Interactable
    {
        [SerializeField] float chopDuration = 10f;

        [Header("Drop item")]
        [SerializeField] ItemData dropItem;
        [SerializeField] int dropCount = 3;
        [SerializeField] int amountPerDrop = 2;
        [SerializeField] float scatterRadius = 1.8f;
        [SerializeField] float dropY = 0.25f;

        bool chopped;   // protects against a second character finishing in the same frame

        void Reset()
        {
            displayName = "Wood";
        }

        public override IJob CreateJob(CharacterAgent agent)
        {
            if (dropItem == null)
            {
                Debug.LogError("ChoppableTree: Drop Item not specified");
                return null;
            }

            return new TimedJob("Collecting wood", chopDuration, a =>
            {
                if (chopped) return;
                chopped = true;

                Vector3 center = transform.position;

                for(int i = 0; i < dropCount; i++)
                {
                    Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(1.2f, scatterRadius);
                    Vector3 pos = new Vector3(center.x + offset.x, dropY, center.z + offset.y);
                    WorldItem.Spawn(dropItem, amountPerDrop, pos);
                }

                Destroy(gameObject);
            }, JobKind.Gather);
        }
    }
}
