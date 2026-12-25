using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// A sound that belongs to a place: the river, the fire of the blacksmith, the sheep.
    /// It becomes louder when the character comes closer.
    /// </summary>
    public class AmbientSound : MonoBehaviour
    {
        public enum When { Always, WorkingDay, Unrest }

        [SerializeField] SoundId sound = SoundId.Fire;
        [SerializeField, Range(0f, 1f)] float volume = 1f;
        [Tooltip("It cannot be heard from farther than this")]
        [SerializeField, Min(2f)] float distance = 25f;
        [SerializeField] When when = When.Always;
        [Tooltip("0 = an endless sound. More = a short sound that comes from time to time (seconds)")]
        [SerializeField, Min(0f)] float every;
        [Tooltip("A long place, for example a river: the points in the world. Empty = only this object")]
        [SerializeField] Vector3[] path = new Vector3[0];

        AudioSource source;
        float bankVolume;
        float level;
        float next;

        public void Setup(SoundId id, float loudness, float hearDistance, When time, float everySeconds, Vector3[] points)
        {
            sound = id;
            volume = loudness;
            distance = hearDistance;
            when = time;
            every = everySeconds;
            path = points ?? new Vector3[0];
        }

        void Start()
        {
            GameAudio audio = GameAudio.Instance;
            SoundBank.Entry entry = audio != null && audio.Bank != null ? audio.Bank.Find(sound) : null;
            if (entry == null)
            {
                enabled = false;
                return;
            }

            bankVolume = entry.volume;
            next = Time.time + Random.Range(0.3f, 1f) * every;
            if (every > 0f) return;

            source = audio.NewVoice("Ambient_" + sound, true);
            source.clip = SoundBank.Pick(entry);
            source.loop = true;
            source.volume = 0f;
            source.minDistance = Mathf.Min(6f, distance * 0.25f);
            source.maxDistance = distance;
        }

        void Update()
        {
            float wanted = Wanted();

            if (every > 0f)
            {
                if (Time.time < next) return;
                next = Time.time + every * Random.Range(0.5f, 1.5f);
                Vector2 around = Random.insideUnitCircle * 6f;
                if (wanted > 0f) GameAudio.PlayAt(sound, transform.position + new Vector3(around.x, 0f, around.y), volume);
                return;
            }

            if (source == null) return;

            level = Mathf.MoveTowards(level, wanted, Time.unscaledDeltaTime / 1.5f);
            Transform ears = GameAudio.Instance != null ? GameAudio.Instance.Ears : null;
            if (ears != null) source.transform.position = Place(ears.position);

            // a sound that nobody can hear takes no work
            bool near = ears != null && (source.transform.position - ears.position).magnitude < distance;
            if (level <= 0f || !near)
            {
                if (source.isPlaying) source.Pause();
                return;
            }

            source.volume = level * volume * bankVolume * SoundSettings.Gain(SoundChannel.Ambience);
            if (source.isPlaying) return;
            source.UnPause();
            if (!source.isPlaying) source.Play();
        }

        float Wanted()
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.State == null) return 1f;

            switch (when)
            {
                case When.WorkingDay:
                    return game.State.phase == Phase.Day ? 1f : 0f;

                case When.Unrest:
                    UnrestManager unrest = game.GetComponent<UnrestManager>();
                    int crowd = unrest != null ? unrest.Crowd : 0;
                    bool light = game.State.phase == Phase.Day || game.State.phase == Phase.Morning;
                    return crowd > 0 && light ? Mathf.Clamp(crowd / 25f, 0.35f, 1f) : 0f;

                default:
                    return 1f;
            }
        }

        /// <summary>The point of the place that is closest to the ears.</summary>
        Vector3 Place(Vector3 ears)
        {
            if (path == null || path.Length < 2) return transform.position;

            Vector3 best = path[0];
            float bestDistance = float.MaxValue;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector3 along = path[i + 1] - path[i];
                float k = Mathf.Clamp01(Vector3.Dot(ears - path[i], along) / Mathf.Max(0.001f, along.sqrMagnitude));
                Vector3 point = path[i] + along * k;
                float d = (point - ears).sqrMagnitude;
                if (d < bestDistance) { best = point; bestDistance = d; }
            }
            return best;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.7f, 1f);
            Gizmos.DrawWireSphere(transform.position, distance);
            for (int i = 0; path != null && i + 1 < path.Length; i++) Gizmos.DrawLine(path[i], path[i + 1]);
        }
    }
}
