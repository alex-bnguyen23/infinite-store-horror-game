using UnityEngine;

namespace InfiniteStore
{
    // An employee's own spatialized sounds: footsteps from the walk and run animation events,
    // the notice cue, the occasional spoken line, and the grab.
    [RequireComponent(typeof(EmployeeAI))]
    [DisallowMultipleComponent]
    public sealed class EmployeeAudio : MonoBehaviour
    {
        [SerializeField] float stepMinDistance = 1.5f;
        [SerializeField] float stepMaxDistance = 25f;
        [SerializeField, Range(0f, 1f)] float lineOnChase = 0.35f;
        [SerializeField, Range(0f, 1f)] float lineOnSearch = 0.5f;
        [SerializeField, Range(0f, 1f)] float lineOnPatrol = 0.08f;

        EmployeeAI ai;
        EnemyAnimation anim;
        AudioSource steps, voice;
        int lastStep = -1;

        void Awake()
        {
            ai = GetComponent<EmployeeAI>();
            anim = GetComponentInChildren<EnemyAnimation>();
            steps = MakeSource("Steps", 1f);
            voice = MakeSource("Voice", EmployeeAI.EyeHeight - 0.1f);
        }

        void OnEnable()
        {
            if (anim != null) anim.Footstep += OnFootstep;
            ai.StateEntered += OnStateEntered;
        }

        void OnDisable()
        {
            if (anim != null) anim.Footstep -= OnFootstep;
            ai.StateEntered -= OnStateEntered;
            voice.Stop();
        }

        void OnFootstep(float strength)
        {
            var audio = GameAudio.Instance;
            if (audio == null) return;
            var lib = audio.Library;
            bool running = ai.CurrentState == EmployeeAI.State.Chase;
            var clip = AudioLibrary.Pick(running ? lib.chaseSteps : lib.patrolSteps, ref lastStep);
            float volume = (running ? 1f : 0.7f) * (strength > 0f ? Mathf.Clamp(strength, 0.5f, 1f) : 1f);
            steps.pitch = Random.Range(0.94f, 1.06f);
            steps.PlayOneShot(clip, volume * audio.EffectsVolume);
        }

        void OnStateEntered(EmployeeAI.State state)
        {
            var audio = GameAudio.Instance;
            if (audio == null || !isActiveAndEnabled) return;
            var lib = audio.Library;

            switch (state)
            {
                case EmployeeAI.State.Notice:
                    voice.PlayOneShot(lib.notice, audio.EffectsVolume);
                    break;
                case EmployeeAI.State.Chase:
                    Speak(audio, lib.lineStopRunning, lineOnChase);
                    break;
                case EmployeeAI.State.Search:
                    Speak(audio, lib.lineStillHere, lineOnSearch);
                    break;
                case EmployeeAI.State.Patrol:
                    Speak(audio, lib.lineStoreClosed, lineOnPatrol);
                    break;
                case EmployeeAI.State.Catch:
                    voice.Stop();
                    voice.PlayOneShot(lib.grabRush, audio.EffectsVolume);
                    break;
            }
        }

        void Speak(GameAudio audio, AudioClip line, float chance)
        {
            if (Random.value > chance || !audio.TryClaimLine(line)) return;
            voice.PlayOneShot(line, audio.EffectsVolume);
        }

        AudioSource MakeSource(string name, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = stepMinDistance;
            s.maxDistance = stepMaxDistance;
            return s;
        }
    }
}
