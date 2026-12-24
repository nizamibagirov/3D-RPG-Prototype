using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// The camels walk behind the merchant exactly on his path, one after the other (they do not swing like a stick
    /// when he turns). It only moves the models: the road, the stops and the trade stay in MerchantCaravan.
    /// </summary>
    public class CaravanTrain : MonoBehaviour
    {
        [Tooltip("The model of the merchant; the camels follow it")]
        public Transform leader;
        [Tooltip("The camels, the first one walks right behind the merchant")]
        public Transform[] camels;
        [Tooltip("How far behind the merchant every camel walks (metres)")]
        public float[] distances;

        [Header("Lead ropes")]
        [Tooltip("The hand of the merchant, then the tail of every camel but the last one")]
        public Transform[] ropeStarts;
        [Tooltip("The heads of the camels")]
        public Transform[] ropeEnds;
        [Tooltip("The rope models (1 metre long)")]
        public Transform[] ropes;

        const float PointStep = 0.15f;       // a new point of the path after this many metres
        const float JumpDistance = 3f;       // a longer step in one frame is a teleport, not walking

        readonly List<Vector3> path = new List<Vector3>();      // the newest point is the first

        void OnEnable()
        {
            path.Clear();
        }

        void LateUpdate()
        {
            if (leader == null || camels == null || distances == null || distances.Length < camels.Length) return;

            Vector3 now = leader.position;

            if (path.Count == 0 || (now - path[0]).sqrMagnitude > JumpDistance * JumpDistance) StartPath(now);
            else if ((now - path[0]).sqrMagnitude > PointStep * PointStep) path.Insert(0, now);

            CutPath();

            for (int i = 0; i < camels.Length; i++)
            {
                if (camels[i] == null) continue;

                Vector3 ahead = PointAt(now, distances[i] - 1f);
                Vector3 behind = PointAt(now, distances[i] + 1f);
                Vector3 direction = ahead - behind;
                direction.y = 0f;

                Quaternion rotation = direction.sqrMagnitude > 0.01f ? Quaternion.LookRotation(direction) : camels[i].rotation;
                camels[i].SetPositionAndRotation(PointAt(now, distances[i]), rotation);
            }

            PlaceRopes();
        }

        /// <summary>The caravan appears at a new place: the camels stand in a straight line behind the merchant.</summary>
        void StartPath(Vector3 now)
        {
            path.Clear();
            Vector3 back = -leader.forward;
            back.y = 0f;
            back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.back;

            float length = Longest();
            for (float d = 0f; d <= length; d += 0.5f) path.Add(now + back * d);
        }

        float Longest()
        {
            float longest = 0f;
            foreach (float d in distances) longest = Mathf.Max(longest, d);
            return longest + 2f;
        }

        /// <summary>Forgets the part of the path that is far behind the last camel.</summary>
        void CutPath()
        {
            float limit = Longest() + 1f;
            float length = 0f;

            for (int i = 1; i < path.Count; i++)
            {
                length += Vector3.Distance(path[i - 1], path[i]);
                if (length <= limit) continue;

                path.RemoveRange(i + 1, path.Count - i - 1);
                return;
            }
        }

        /// <summary>The point of the path this many metres behind the merchant.</summary>
        Vector3 PointAt(Vector3 now, float distance)
        {
            Vector3 from = now;
            float left = Mathf.Max(0f, distance);

            for (int i = 0; i < path.Count; i++)
            {
                float step = Vector3.Distance(from, path[i]);
                if (step >= left && step > 0f) return Vector3.Lerp(from, path[i], left / step);

                left -= step;
                from = path[i];
            }
            return from;
        }

        void PlaceRopes()
        {
            if (ropes == null || ropeStarts == null || ropeEnds == null) return;

            int count = Mathf.Min(ropes.Length, Mathf.Min(ropeStarts.Length, Mathf.Min(ropeEnds.Length, camels.Length)));
            for (int i = 0; i < count; i++)
            {
                if (ropes[i] == null || ropeStarts[i] == null || ropeEnds[i] == null || camels[i] == null) continue;

                Vector3 a = ropeStarts[i].position;
                Vector3 b = ropeEnds[i].position + camels[i].forward * 0.42f + Vector3.down * 0.12f;    // the halter
                Vector3 line = b - a;
                if (line.sqrMagnitude < 0.0001f) continue;

                ropes[i].SetPositionAndRotation(a, Quaternion.LookRotation(line));
                ropes[i].localScale = new Vector3(1f, 1f, line.magnitude);
            }
        }
    }
}
