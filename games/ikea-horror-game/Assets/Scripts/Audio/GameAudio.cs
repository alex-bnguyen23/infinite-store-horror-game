using System.Collections;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace InfiniteStore
{
    // All non-positional game audio, plus the world one-shots that have no owner:
    //  - music: the title loop, three synchronized run layers (Threat, Pursuit, Panic) faded by danger, and the receipt sting
    //  - the after-hours bed, distant carts and furniture drags, PA announcements
    //  - the player's footsteps, breathing and heartbeat
    //  - the catch, pause and receipt sounds
    // Employees and emergency lights play their own spatialized sounds (EmployeeAudio, EmergencyLight)
    // and read the shared clip library and volumes from here.
    // There is no AudioMixer yet: Music / Effects / Ambience volumes are a simple gain layer every source multiplies in.
    [DefaultExecutionOrder(-40)]
    [AutoStaticsCleanup]
    public sealed partial class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        [SerializeField] AudioLibrary library;
        [SerializeField] GameManager game;
        [SerializeField] EmployeeDirector director;

        [Header("Volumes")]
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] float effectsVolume = 1f;
        [SerializeField, Range(0f, 1f)] float ambienceVolume = 0.8f;

        [Header("Danger music")]
        [Tooltip("The Panic layer is fully in when a hunting employee is this close.")]
        [SerializeField] float panicFullDistance = 4f;
        [Tooltip("The Panic layer starts fading in at this distance.")]
        [SerializeField] float panicStartDistance = 10f;

        [Header("World")]
        [SerializeField] Vector2 distantNoiseInterval = new Vector2(18f, 40f);
        [SerializeField] Vector2 announcementInterval = new Vector2(70f, 140f);

        public AudioLibrary Library => library;
        public float EffectsVolume => effectsVolume;
        public float AmbienceVolume => ambienceVolume;

        AudioSource title, threat, pursuit, panic, sting;
        AudioSource bed, ui, steps, breath, exhausted, heartbeat, impact;
        AudioSource worldNoise, announcer;

        float titleLevel, threatLevel, pursuitLevel, panicLevel, duck = 1f, bedLevel = 1f;
        float windedLevel, exhaustedLevel, heartLevel;
        bool runMusicStarted, wasHunted, wasExhausted;
        float nextNoise, nextAnnouncement, speechUntil, lineFreeAt;
        int lastWalk = -1, lastSprint = -1, lastCrouch = -1, lastGasp = -1, lastNoise = -1, lastAnnouncement = -1;

        // The nearest hunting employee, read by the heartbeat and Panic layer.
        float dangerDistance = float.PositiveInfinity;
        bool hunted;

        void Awake()
        {
            Instance = this;
            AudioListener.pause = false;

            title = Loop2D("Title Music", library.titleLoop);
            threat = Loop2D("Threat", library.threatLoop);
            pursuit = Loop2D("Pursuit", library.pursuitLoop);
            panic = Loop2D("Panic", library.panicLoop);
            sting = Source2D("Receipt Music");
            bed = Loop2D("After Hours", library.afterHoursLoop);
            ui = Source2D("UI");
            ui.ignoreListenerPause = true; // pause and resume sounds play while the game is paused
            steps = Source2D("Player Steps");
            breath = Loop2D("Winded", library.windedLoop);
            exhausted = Loop2D("Exhausted", library.exhaustedLoop);
            heartbeat = Loop2D("Heartbeat", library.heartbeatLoop);
            impact = Source2D("Catch");
            impact.clip = library.catchImpact;

            worldNoise = Source3D("Distant Noise", 3f, 30f);
            announcer = Source3D("PA", 10f, 45f);
            announcer.spatialBlend = 0.5f; // from somewhere in the store, but always intelligible

            bed.volume = 0f;
            bed.Play();
        }

        void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.Player.Footstep += OnPlayerStep;
        }

        void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.Player.Footstep -= OnPlayerStep;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start() => OnStateChanged(game.State);

        void OnStateChanged(RunState state)
        {
            switch (state)
            {
                case RunState.Ready:
                    if (!title.isPlaying) title.Play();
                    break;
                case RunState.Running:
                    if (AudioListener.pause)
                    {
                        AudioListener.pause = false;
                        ui.PlayOneShot(library.resume, effectsVolume);
                    }
                    StartRunMusic();
                    break;
                case RunState.Paused:
                    AudioListener.pause = true;
                    ui.PlayOneShot(library.pause, effectsVolume);
                    break;
                case RunState.Dying:
                    // Music and breath cut out under the grab; the heartbeat stops dead.
                    heartbeat.Stop();
                    heartLevel = 0f;
                    impact.volume = effectsVolume;
                    impact.PlayScheduled(AudioSettings.dspTime + 0.25); // lands as the lunge ends
                    break;
                case RunState.Dead:
                    StartCoroutine(ReceiptSounds());
                    break;
            }
        }

        void StartRunMusic()
        {
            if (runMusicStarted) return;
            runMusicStarted = true;
            // One audio clock for all three layers so they stay locked together for the whole run.
            double start = AudioSettings.dspTime + 0.1;
            threat.PlayScheduled(start);
            pursuit.PlayScheduled(start);
            panic.PlayScheduled(start);
            nextNoise = Time.time + Random.Range(distantNoiseInterval.x, distantNoiseInterval.y) * 0.5f;
            nextAnnouncement = Time.time + Random.Range(35f, 60f);
        }

        IEnumerator ReceiptSounds()
        {
            // GameUI cuts to black, then shows the receipt 0.8 s later.
            yield return new WaitForSecondsRealtime(0.8f);
            sting.PlayOneShot(library.endOfShift, musicVolume);
            ui.PlayOneShot(library.receiptPrint, effectsVolume);
            if (game.IsNewBest)
            {
                yield return new WaitForSecondsRealtime(1.9f);
                ui.PlayOneShot(library.newBest, effectsVolume);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var state = game.State;
            bool running = state == RunState.Running;

            ReadDanger();

            // ---- music levels ----
            bool speaking = announcer.isPlaying || Time.time < speechUntil;
            float duckTarget = state == RunState.Dying || state == RunState.Dead ? 0f : speaking ? 0.55f : 1f;
            duck = Mathf.MoveTowards(duck, duckTarget, (duckTarget < duck ? 3f : 0.6f) * dt);

            titleLevel = Mathf.MoveTowards(titleLevel, state == RunState.Ready ? 1f : 0f, (state == RunState.Ready ? 0.5f : 0.7f) * dt);
            threatLevel = Mathf.MoveTowards(threatLevel, runMusicStarted ? 1f : 0f, 0.5f * dt);

            float pursuitTarget = hunted ? 1f : 0f;
            float panicTarget = hunted ? 1f - Mathf.InverseLerp(panicFullDistance, panicStartDistance, dangerDistance) : 0f;
            // Snap in on detection, fade back to Threat slowly while it searches.
            pursuitLevel = Mathf.MoveTowards(pursuitLevel, pursuitTarget, (pursuitTarget > pursuitLevel ? 2f : 0.2f) * dt);
            panicLevel = Mathf.MoveTowards(panicLevel, panicTarget, (panicTarget > panicLevel ? 1.5f : 0.35f) * dt);

            title.volume = titleLevel * musicVolume;
            if (titleLevel <= 0f && title.isPlaying) title.Stop();
            threat.volume = threatLevel * duck * musicVolume;
            pursuit.volume = pursuitLevel * duck * musicVolume;
            panic.volume = panicLevel * duck * musicVolume;

            // ---- ambience bed ----
            float bedTarget = state == RunState.Dead ? 0.35f : state == RunState.Dying ? 0.5f : 1f;
            bedLevel = Mathf.MoveTowards(bedLevel, bedTarget, 1f * dt);
            bed.volume = bedLevel * ambienceVolume * 0.9f;

            // ---- player body ----
            UpdateBody(dt, running);

            if (!running) return;

            // ---- world one-shots ----
            if (Time.time >= nextNoise)
            {
                nextNoise = Time.time + Random.Range(distantNoiseInterval.x, distantNoiseInterval.y);
                PlayAround(worldNoise, AudioLibrary.Pick(library.distantNoises, ref lastNoise), 10f, 18f, 0.2f, ambienceVolume * 0.9f);
            }
            if (Time.time >= nextAnnouncement)
            {
                if (hunted || Time.time < lineFreeAt)
                {
                    nextAnnouncement = Time.time + 15f; // not over a chase or an employee's line
                }
                else
                {
                    nextAnnouncement = Time.time + Random.Range(announcementInterval.x, announcementInterval.y);
                    var clip = AudioLibrary.Pick(library.announcements, ref lastAnnouncement);
                    PlayAround(announcer, clip, 12f, 16f, 2.8f, ambienceVolume);
                    lineFreeAt = Time.time + AudioLibrary.Length(clip, 12f) + 4f;
                }
            }
        }

        void UpdateBody(float dt, bool running)
        {
            var p = game.Player;
            bool alive = running || game.State == RunState.Paused;

            // Breathing: winded while stamina is low, heavy gasping while exhausted (sprint locked).
            float windedTarget = alive && !p.Exhausted ? Mathf.Clamp01((0.6f - p.Stamina01) / 0.6f) : 0f;
            float exhaustedTarget = alive && p.Exhausted ? 1f : 0f;
            windedLevel = Mathf.MoveTowards(windedLevel, windedTarget, 0.8f * dt);
            exhaustedLevel = Mathf.MoveTowards(exhaustedLevel, exhaustedTarget, (exhaustedTarget > 0f ? 2f : 0.4f) * dt);
            SetLoop(breath, windedLevel * 0.7f * effectsVolume);
            SetLoop(exhausted, exhaustedLevel * 0.75f * effectsVolume);

            if (running && p.Exhausted && !wasExhausted) Gasp();
            wasExhausted = p.Exhausted;

            // Heartbeat: rises while hunted, quicker and louder the closer it is, fades out slowly once you've lost it.
            float closeness = hunted ? 1f - Mathf.InverseLerp(3f, 16f, dangerDistance) : 0f;
            float heartTarget = alive && hunted ? Mathf.Lerp(0.45f, 1f, closeness) : 0f;
            heartLevel = Mathf.MoveTowards(heartLevel, heartTarget, (heartTarget > heartLevel ? 1.5f : 0.12f) * dt);
            if (game.State != RunState.Dying && game.State != RunState.Dead)
            {
                SetLoop(heartbeat, heartLevel * 0.9f * effectsVolume);
                heartbeat.pitch = Mathf.Lerp(1f, 1.25f, closeness);
            }

            if (running && hunted && !wasHunted) Gasp(); // the moment you're spotted
            wasHunted = hunted;
        }

        void ReadDanger()
        {
            hunted = false;
            dangerDistance = float.PositiveInfinity;
            if (director == null) return;
            Vector3 p = game.Player.transform.position;
            var active = director.Active;
            for (int i = 0; i < active.Count; i++)
            {
                var s = active[i].CurrentState;
                if (s != EmployeeAI.State.Notice && s != EmployeeAI.State.Chase && s != EmployeeAI.State.Catch) continue;
                hunted = true;
                float d = Vector3.Distance(active[i].transform.position, p);
                if (d < dangerDistance) dangerDistance = d;
            }
        }

        void OnPlayerStep()
        {
            var p = game.Player;
            AudioClip clip;
            float volume;
            // The crouch recordings are already quieter, so they need no extra attenuation.
            if (p.IsSprinting) { clip = AudioLibrary.Pick(library.sprintSteps, ref lastSprint); volume = 0.75f; }
            else if (p.IsCrouching) { clip = AudioLibrary.Pick(library.crouchSteps, ref lastCrouch); volume = 0.9f; }
            else { clip = AudioLibrary.Pick(library.walkSteps, ref lastWalk); volume = 0.5f; }
            steps.pitch = Random.Range(0.95f, 1.05f);
            steps.PlayOneShot(clip, volume * effectsVolume);
        }

        void Gasp() => ui.PlayOneShot(AudioLibrary.Pick(library.gasps, ref lastGasp), 0.8f * effectsVolume);

        // ---------- shared with EmployeeAudio and GameUI ----------

        // An employee wants to speak: one voice at a time across the store, never over a PA message.
        public bool TryClaimLine(AudioClip line)
        {
            if (line == null || Time.time < lineFreeAt || announcer.isPlaying) return false;
            speechUntil = Time.time + AudioLibrary.Length(line, 5f);
            lineFreeAt = speechUntil + 10f;
            return true;
        }

        public void PlayFocus() => ui.PlayOneShot(library.focus, 0.6f * effectsVolume);

        // Buttons that reload the scene would cut a normal one-shot off, so this one outlives the scene.
        public void PlayConfirm()
        {
            var go = new GameObject("Confirm Sound");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            s.PlayOneShot(library.confirm, effectsVolume);
            Destroy(go, AudioLibrary.Length(library.confirm, 0.3f) + 0.1f);
        }

        // ---------- helpers ----------

        void PlayAround(AudioSource source, AudioClip clip, float minDistance, float maxDistance, float height, float volume)
        {
            if (clip == null) return;
            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(minDistance, maxDistance);
            source.transform.position = game.Player.transform.position + new Vector3(dir.x, height, dir.y);
            source.PlayOneShot(clip, volume);
        }

        static void SetLoop(AudioSource source, float volume)
        {
            source.volume = volume;
            if (volume > 0.001f) { if (!source.isPlaying) source.Play(); }
            else if (source.isPlaying) source.Stop();
        }

        AudioSource Source2D(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            return s;
        }

        AudioSource Loop2D(string name, AudioClip clip)
        {
            var s = Source2D(name);
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            return s;
        }

        AudioSource Source3D(string name, float minDistance, float maxDistance)
        {
            var s = Source2D(name); // moved to a spot in the world each time it plays
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = minDistance;
            s.maxDistance = maxDistance;
            return s;
        }
    }
}
