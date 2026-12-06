using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace _3DRPGPrototype
{
    public enum GroupSource { Crowd, Deserters }

    /// <summary>
    /// Shows a group of figures around this object: the crowd of angry civilians or the hiding deserters.
    /// It only reads the numbers from the game state, so it changes nothing in the game.
    /// </summary>
    public class GroupVisual : MonoBehaviour
    {
        [SerializeField] GroupSource source = GroupSource.Crowd;
        [Tooltip("Optional model (no NavMeshAgent or colliders). When empty, a simple capsule is used")]
        [SerializeField] GameObject prefab;
        [SerializeField] Color color = new Color(0.8f, 0.3f, 0.3f);
        [SerializeField] Vector3 capsuleScale = new Vector3(0.7f, 0.9f, 0.7f);
        [SerializeField, Min(0.5f)] float radius = 4f;
        [Tooltip("One figure stands for this many people")]
        [SerializeField, Min(1)] int peoplePerFigure = 5;
        [SerializeField, Min(1)] int maxFigures = 30;

        readonly List<GameObject> figures = new List<GameObject>();
        UnrestManager unrest;

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            if (unrest == null) unrest = gm.GetComponent<UnrestManager>();

            int count = source == GroupSource.Crowd
                ? (unrest != null ? unrest.Crowd : 0)
                : gm.State.deserters;

            int wanted = count <= 0 ? 0 : Mathf.Min(maxFigures, Mathf.CeilToInt((float)count / peoplePerFigure));

            while (figures.Count < wanted) figures.Add(Spawn());

            while (figures.Count > wanted)
            {
                Destroy(figures[figures.Count - 1]);
                figures.RemoveAt(figures.Count - 1);
            }
        }

        void OnDestroy()
        {
            foreach (GameObject figure in figures)
            {
                if (figure != null) Destroy(figure);
            }
            figures.Clear();
        }

        GameObject Spawn()
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 position = transform.position + new Vector3(offset.x, 0f, offset.y);

            // stand on the ground (the NavMesh) when it is nearby
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                position = hit.position;

            GameObject figure;

            if (prefab != null)
            {
                figure = Instantiate(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
            else
            {
                figure = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(figure.GetComponent<Collider>());               // figures must not block clicks
                figure.transform.localScale = capsuleScale;
                figure.transform.position = position + Vector3.up * capsuleScale.y;   // a capsule is 2 units tall

                Renderer r = figure.GetComponent<Renderer>();
                if (r != null) r.material.color = color;
            }

            figure.name = $"{source} figure";
            return figure;
        }
    }
}
