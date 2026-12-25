using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>
    /// All sounds of the game. It listens to the game (phases, messages, windows, buttons), so the other scripts
    /// do not have to know about it. A script that needs its own sound calls GameAudio.Play or GameAudio.PlayAt.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        const int WorldVoices = 16;
        const int FlatVoices = 6;
        const float SameSoundGap = 0.06f;       // at x20 speed the same sound must not become a machine gun

        public static GameAudio Instance { get; private set; }

        [SerializeField] SoundBank bank;

        [Header("World")]
        [Tooltip("Effects in the world cannot be heard from farther than this")]
        [SerializeField, Min(5f)] float hearDistance = 40f;
        [Tooltip("Where the ears are between the character (0) and the camera (1)")]
        [SerializeField, Range(0f, 1f)] float earsToCamera = 0.25f;

        [Header("Music")]
        [SerializeField, Min(0.1f)] float musicFadeSeconds = 3f;
        [Tooltip("The melody is played this many times, then it rests")]
        [SerializeField, Min(1)] int musicRepeats = 2;
        [SerializeField, Min(0f)] float musicRestSeconds = 40f;

        /// <summary>A long sound that is always there and only becomes louder or quieter.</summary>
        class Bed
        {
            public SoundId id;
            public SoundChannel channel;
            public AudioSource source;
            public float volume;        // from the bank
            public float level;         // 0..1, moves to the target
        }

        readonly List<AudioSource> world = new List<AudioSource>();
        readonly List<AudioSource> flat = new List<AudioSource>();
        readonly List<Bed> music = new List<Bed>();
        readonly List<Bed> beds = new List<Bed>();
        readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();
        readonly List<RaycastResult> hits = new List<RaycastResult>();

        Transform ears;
        Camera cam;
        SoundId melody;
        float melodyTime;
        int openWindows;
        float messagesAfter;            // the messages are silent until this moment
        bool resultPlayed;

        bool nightRunning;
        float nightTime;
        bool raidPlayed;
        AudioSource raidVoice, battleVoice;

        public SoundBank Bank => bank;

        /// <summary>The place from which the player hears the world (null before the start).</summary>
        public Transform Ears => ears;

        // ---------- For the other scripts ----------

        /// <summary>A sound without a place (interface, events).</summary>
        public static AudioSource Play(SoundId id, float volume = 1f)
        {
            return Instance != null ? Instance.PlayInternal(id, null, volume, 1f) : null;
        }

        /// <summary>A sound in the world: it is quieter from far away.</summary>
        public static AudioSource PlayAt(SoundId id, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            return Instance != null ? Instance.PlayInternal(id, position, volume, pitch) : null;
        }

        AudioSource PlayInternal(SoundId id, Vector3? position, float volume, float pitch)
        {
            SoundBank.Entry entry = bank != null ? bank.Find(id) : null;
            if (entry == null) return null;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < SameSoundGap) return null;
            if (position.HasValue && ears != null && (position.Value - ears.position).magnitude > hearDistance) return null;
            lastPlayed[id] = now;

            AudioSource voice = FreeVoice(position.HasValue ? world : flat);
            if (position.HasValue) voice.transform.position = position.Value;
            voice.clip = SoundBank.Pick(entry);
            voice.volume = entry.volume * volume * SoundSettings.Gain(SoundChannel.Effects);
            voice.pitch = pitch * (1f + Random.Range(-entry.pitchChange, entry.pitchChange));
            voice.Play();
            return voice;
        }

        /// <summary>A silent voice, or the one that is closest to its end.</summary>
        static AudioSource FreeVoice(List<AudioSource> voices)
        {
            AudioSource best = voices[0];
            float bestLeft = float.MaxValue;
            foreach (AudioSource v in voices)
            {
                if (!v.isPlaying) return v;
                float left = v.clip != null ? v.clip.length - v.time : 0f;
                if (left < bestLeft) { best = v; bestLeft = left; }
            }
            return best;
        }

        // ---------- Start ----------

        void Awake()
        {
            Instance = this;

            for (int i = 0; i < WorldVoices; i++) world.Add(NewVoice("World_" + i, true));
            for (int i = 0; i < FlatVoices; i++) flat.Add(NewVoice("Flat_" + i, false));

            foreach (SoundId id in new[] { SoundId.MusicMorning, SoundId.MusicDay, SoundId.MusicNight }) AddBed(music, id, SoundChannel.Music);
            foreach (SoundId id in new[] { SoundId.Wind, SoundId.Birds, SoundId.Crickets }) AddBed(beds, id, SoundChannel.Ambience);
        }

        void Start()
        {
            if (bank == null) Debug.LogError("GameAudio: the Sound Bank is not assigned, there will be no sound.");

            // the ears move with the character, the camera is too far away
            cam = Camera.main;
            AudioListener old = cam != null ? cam.GetComponent<AudioListener>() : null;
            if (old != null) old.enabled = false;
            ears = new GameObject("Ears").transform;
            ears.SetParent(transform, false);
            ears.gameObject.AddComponent<AudioListener>();
            MoveEars(true);

            // the models get their work sounds
            CharacterRoster roster = CharacterRoster.Instance;
            if (roster != null)
            {
                foreach (CharacterAgent agent in roster.Agents)
                {
                    CharacterActions actions = agent != null ? agent.GetComponentInChildren<CharacterActions>() : null;
                    if (actions != null && actions.GetComponent<CharacterSounds>() == null) actions.gameObject.AddComponent<CharacterSounds>();
                }
            }

            GameState state = State;
            resultPlayed = state != null && state.result != GameResult.None;
            openWindows = CountWindows();
            messagesAfter = Time.unscaledTime + 1f;

            GameEvents.OnPhaseChanged += OnPhaseChanged;
            GameMessages.OnMessage += OnMessage;
        }

        void OnDestroy()
        {
            GameEvents.OnPhaseChanged -= OnPhaseChanged;
            GameMessages.OnMessage -= OnMessage;
            if (Instance == this) Instance = null;
        }

        public AudioSource NewVoice(string voiceName, bool inWorld)
        {
            var go = new GameObject(voiceName);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.dopplerLevel = 0f;
            s.spatialBlend = inWorld ? 1f : 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 5f;
            s.maxDistance = hearDistance;
            s.spread = 60f;
            return s;
        }

        void AddBed(List<Bed> list, SoundId id, SoundChannel channel)
        {
            SoundBank.Entry entry = bank != null ? bank.Find(id) : null;
            if (entry == null) return;

            AudioSource s = NewVoice(id.ToString(), false);
            s.clip = entry.clips[0];
            s.loop = true;
            s.volume = 0f;
            list.Add(new Bed { id = id, channel = channel, source = s, volume = entry.volume });
        }

        static GameState State => GameManager.Instance != null ? GameManager.Instance.State : null;

        // ---------- What happens in the game ----------

        void OnPhaseChanged(Phase phase)
        {
            if (phase == Phase.Morning) Play(SoundId.MorningBell);
            if (phase == Phase.Night) Play(SoundId.NightHorn);

            // many messages come together with a new phase: the bell or the horn is enough
            messagesAfter = Time.unscaledTime + 1.5f;
        }

        void OnMessage(string text, MessageKind kind)
        {
            float now = Time.unscaledTime;
            if (now < messagesAfter) return;

            SoundId id = SoundFor(text ?? "", kind);
            if (id == SoundId.None) return;

            Play(id);
            messagesAfter = now + 0.3f;
        }

        static SoundId SoundFor(string text, MessageKind kind)
        {
            if (text.Contains("caravan entered")) return SoundId.CaravanBells;

            switch (kind)
            {
                case MessageKind.Success:
                    if (text.StartsWith("Task completed")) return SoundId.TaskDone;
                    return text.Contains(" gold") ? SoundId.Coins : SoundId.Success;

                case MessageKind.Warning:
                    return text.Contains("broken down") ? SoundId.Break : SoundId.Warning;

                default:
                    return SoundId.None;
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            WatchButtons();
            WatchWindows();
            WatchResult();
            WatchNight(dt);
            UpdateMusic(dt);
            UpdateBeds(dt);
        }

        void LateUpdate()
        {
            MoveEars(false);
        }

        void MoveEars(bool atOnce)
        {
            if (ears == null || cam == null) return;

            Vector3 place = cam.transform.position;
            CharacterAgent selected = CharacterRoster.Instance != null ? CharacterRoster.Instance.Selected : null;
            if (selected != null && !NightSequence.Blocking) place = Vector3.Lerp(selected.transform.position, place, earsToCamera);

            float k = atOnce ? 1f : 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            ears.position = Vector3.Lerp(ears.position, place, k);
            ears.rotation = cam.transform.rotation;
        }

        /// <summary>Every button of the game clicks, also the buttons that will be made later.</summary>
        void WatchButtons()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || EventSystem.current == null) return;

            var pointer = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
            hits.Clear();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count == 0) return;

            Button button = hits[0].gameObject.GetComponentInParent<Button>();
            if (button != null && button.IsInteractable()) Play(SoundId.Click);
        }

        static int CountWindows()
        {
            int count = 0;
            if (MorningWindow.PointerOver) count++;
            if (NightWindow.PointerOver) count++;
            if (GameMenu.PointerOver) count++;
            if (TransferWindow.Instance != null && TransferWindow.Instance.IsOpen) count++;
            if (OrderWindow.Instance != null && OrderWindow.Instance.IsOpen) count++;
            if (CrisisWindow.Instance != null && CrisisWindow.Instance.IsOpen) count++;
            return count;
        }

        void WatchWindows()
        {
            int count = CountWindows();
            if (count > openWindows) Play(SoundId.WindowOpen);
            else if (count < openWindows) Play(SoundId.WindowClose);
            openWindows = count;
        }

        void WatchResult()
        {
            GameState state = State;
            if (resultPlayed || state == null || state.result == GameResult.None) return;

            resultPlayed = true;
            Play(state.result == GameResult.Victory ? SoundId.Victory : SoundId.Defeat);
        }

        /// <summary>If there is a raid, it can be heard in the middle of the night. The morning window tells the rest.</summary>
        void WatchNight(float dt)
        {
            bool running = NightSequence.Blocking;
            if (running && !nightRunning)
            {
                nightTime = 0f;
                raidPlayed = false;
            }
            if (!running && nightRunning)
            {
                // the night was skipped: the battle does not go on in the morning
                StopIfStill(raidVoice, SoundId.RaidHorn);
                StopIfStill(battleVoice, SoundId.Battle);
                raidVoice = battleVoice = null;
            }
            nightRunning = running;
            if (!running || raidPlayed) return;

            GameManager game = GameManager.Instance;
            NightManager night = game != null ? game.GetComponent<NightManager>() : null;
            if (night == null || night.LastReport == null || !night.LastReport.raid) return;

            nightTime += dt;
            if (nightTime < game.Config.nightSequenceSeconds * game.Config.raidMomentInNight * 0.5f) return;

            raidPlayed = true;
            raidVoice = Play(SoundId.RaidHorn);
            battleVoice = Play(SoundId.Battle, 0f);
            if (battleVoice == null) return;

            // the horn first, then the battle
            battleVoice.Stop();
            battleVoice.volume = VolumeOf(SoundId.Battle) * SoundSettings.Gain(SoundChannel.Effects);
            battleVoice.PlayDelayed(1.8f);
        }

        /// <summary>A voice that has already taken another sound (for example the morning bell) is left alone.</summary>
        void StopIfStill(AudioSource voice, SoundId id)
        {
            SoundBank.Entry entry = bank != null ? bank.Find(id) : null;
            if (voice != null && entry != null && System.Array.IndexOf(entry.clips, voice.clip) >= 0) voice.Stop();
        }

        float VolumeOf(SoundId id)
        {
            SoundBank.Entry entry = bank != null ? bank.Find(id) : null;
            return entry != null ? entry.volume : 0f;
        }

        // ---------- Music and surroundings ----------

        static Phase CurrentPhase => State != null ? State.phase : Phase.Day;

        void UpdateMusic(float dt)
        {
            SoundId wanted = CurrentPhase == Phase.Morning ? SoundId.MusicMorning
                           : CurrentPhase == Phase.Day ? SoundId.MusicDay
                           : SoundId.MusicNight;
            if (resultPlayed) wanted = SoundId.None;

            if (wanted != melody)
            {
                melody = wanted;
                melodyTime = 0f;
            }
            melodyTime += dt;

            foreach (Bed m in music)
            {
                bool on = m.id == melody;
                if (on)
                {
                    float play = m.source.clip.length * musicRepeats - musicFadeSeconds;
                    if (melodyTime > play + musicFadeSeconds + musicRestSeconds) melodyTime = 0f;
                    on = melodyTime < play;
                }
                Move(m, on ? 1f : 0f, dt / musicFadeSeconds);
            }
        }

        void UpdateBeds(float dt)
        {
            Phase phase = CurrentPhase;
            bool dark = phase == Phase.Evening || phase == Phase.Night;

            foreach (Bed b in beds)
            {
                float target = b.id == SoundId.Birds ? (dark ? 0f : 1f)
                             : b.id == SoundId.Crickets ? (dark ? 1f : 0f)
                             : 1f;
                Move(b, target, dt / 2.5f);
            }
        }

        static void Move(Bed bed, float target, float step)
        {
            bed.level = Mathf.MoveTowards(bed.level, target, step);

            if (bed.level <= 0f)
            {
                if (bed.source.isPlaying) bed.source.Stop();
                return;
            }

            bed.source.volume = bed.level * bed.volume * SoundSettings.Gain(bed.channel);
            if (!bed.source.isPlaying) bed.source.Play();
        }
    }
}
