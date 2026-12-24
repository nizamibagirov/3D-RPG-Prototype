using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Plays the right animation of a village character model: "Walk" while it moves, its own first animation while it stands.
    /// It watches how the object really moves, so it works with a NavMeshAgent, with other scripts and with figures that never move.
    /// It is added to the models automatically (see CharacterModelImporter).
    /// </summary>
    [RequireComponent(typeof(Animation))]
    public class CharacterMotion : MonoBehaviour
    {
        const string WalkClip = "Walk";
        const float FadeSeconds = 0.2f;

        [Tooltip("Speed (metres per second) at which the feet of the Walk animation do not slide")]
        public float naturalWalkSpeed = 1.7f;
        [Tooltip("Slower than this counts as standing")]
        [SerializeField, Min(0.01f)] float minSpeed = 0.2f;

        Animation anim;
        string idleClip;
        Vector3 lastPosition;
        float speed;
        float actionEnds;

        void Awake()
        {
            anim = GetComponent<Animation>();
            idleClip = anim.clip != null ? anim.clip.name : null;
        }

        void OnEnable()
        {
            lastPosition = transform.position;
            speed = 0f;
            actionEnds = 0f;

            if (idleClip == null) return;

            // a random start, so that a crowd does not move like one person
            anim.Play(idleClip);
            AnimationState state = anim[idleClip];
            state.time = Random.value * state.length;
        }

        void Update()
        {
            if (idleClip == null || Time.deltaTime <= 0f) return;

            Vector3 step = transform.position - lastPosition;
            lastPosition = transform.position;
            step.y = 0f;
            speed = Mathf.Lerp(speed, step.magnitude / Time.deltaTime, 10f * Time.deltaTime);

            if (Time.time < actionEnds) return;

            AnimationState walk = anim[WalkClip];
            if (walk != null && speed > minSpeed)
            {
                walk.speed = Mathf.Clamp(speed / naturalWalkSpeed, 0.6f, 2.2f);
                anim.CrossFade(WalkClip, FadeSeconds);
            }
            else
            {
                anim.CrossFade(idleClip, FadeSeconds);
            }
        }

        /// <summary>Plays an animation once (for example "Attack") and then returns to standing or walking.</summary>
        public void PlayOnce(string clipName)
        {
            AnimationState state = anim[clipName];
            if (state == null) return;

            state.time = 0f;
            anim.CrossFade(clipName, 0.08f);
            actionEnds = Time.time + Mathf.Max(0f, state.length - FadeSeconds);
        }
    }
}
