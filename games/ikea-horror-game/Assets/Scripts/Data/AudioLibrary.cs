using UnityEngine;

namespace InfiniteStore
{
    // Every clip the game plays, in one asset. Filled by Infinite Store > Build Game Scene
    // from Assets/Audio (copied from asset/music/, see its README for the intended use of each file).
    [CreateAssetMenu(menuName = "Infinite Store/Audio Library", fileName = "AudioLibrary")]
    public sealed class AudioLibrary : ScriptableObject
    {
        [Header("Music")]
        public AudioClip titleLoop;
        [Tooltip("Three synchronized 16 s layers: started together, faded in and out with the danger level.")]
        public AudioClip threatLoop;
        public AudioClip pursuitLoop;
        public AudioClip panicLoop;
        public AudioClip endOfShift;

        [Header("Ambience")]
        public AudioClip afterHoursLoop;
        public AudioClip[] fluorescentLoops;
        public AudioClip[] starterFlickers;
        [Tooltip("A bank of main lights switching off during lights out.")]
        public AudioClip lightBankOff;
        [Tooltip("Distant carts and furniture drags, triggered now and then somewhere in the dark.")]
        public AudioClip[] distantNoises;
        public AudioClip[] announcements;

        [Header("Player")]
        public AudioClip[] walkSteps;
        public AudioClip[] sprintSteps;
        public AudioClip[] crouchSteps;
        public AudioClip[] gasps;
        public AudioClip windedLoop;
        public AudioClip exhaustedLoop;
        public AudioClip heartbeatLoop;

        [Header("Employee")]
        public AudioClip[] patrolSteps;
        public AudioClip[] chaseSteps;
        public AudioClip notice;
        public AudioClip grabRush;
        public AudioClip catchImpact;
        public AudioClip lineStillHere;
        public AudioClip lineStopRunning;
        public AudioClip lineStoreClosed;

        [Header("UI")]
        public AudioClip focus;
        public AudioClip confirm;
        public AudioClip pause;
        public AudioClip resume;
        public AudioClip receiptPrint;
        public AudioClip newBest;

        // In a web build clips decode in the background, and reading length before that logs a warning.
        public static float Length(AudioClip clip, float fallback) =>
            clip != null && clip.loadState == AudioDataLoadState.Loaded ? clip.length : fallback;

        // Random pick that never repeats the previous one.
        public static AudioClip Pick(AudioClip[] clips, ref int last)
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int i;
            if (last < 0 || last >= clips.Length) i = Random.Range(0, clips.Length);
            else
            {
                i = Random.Range(0, clips.Length - 1);
                if (i >= last) i++;
            }
            last = i;
            return clips[i];
        }
    }
}
