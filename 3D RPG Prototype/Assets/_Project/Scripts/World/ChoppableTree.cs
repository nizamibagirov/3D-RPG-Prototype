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
        string treeId;  // made from the position: trees never move, so it is the same after every load

        void Reset()
        {
            displayName = "Wood";
        }

        private void Awake()
        {
            Vector3 p = transform.position;
            treeId = $"tree_{Mathf.RoundToInt(p.x * 10f)}_{Mathf.RoundToInt(p.z * 10f)}";
        }

        private void Start()
        {
            // a tree chopped before the save does not come back
            GameManager game = GameManager.Instance;
            if (game != null && game.State != null && game.State.choppedTrees.Contains(treeId))
            {
                chopped = true;
                Destroy(gameObject);
            }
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

                GameManager game = GameManager.Instance;
                if (game != null && game.State != null && !game.State.choppedTrees.Contains(treeId))
                    game.State.choppedTrees.Add(treeId);

                Vector3 center = transform.position;
                GameAudio.PlayAt(SoundId.TreeFall, center);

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
