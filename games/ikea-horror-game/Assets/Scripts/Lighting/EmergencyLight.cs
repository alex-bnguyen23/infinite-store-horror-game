using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace InfiniteStore
{
    // A ceiling fixture that casts real light: an emergency light, or a main light while its bank is on
    // (CeilingFixture disables this component when lights out switches the bank off).
    // Its glow is always visible; LightBudget decides whether its real light is on (only the nearest few at once).
    [DisallowMultipleComponent]
    [AutoStaticsCleanup]
    public sealed partial class EmergencyLight : MonoBehaviour
    {
        public static readonly List<EmergencyLight> All = new List<EmergencyLight>();

        [SerializeField] Light lightSource;
        [SerializeField] float baseIntensity = 4f;

        bool flicker;
        float phase;
        bool wasDropped;
        float nextFlickerSound;
        int lastFlicker = -1;
        AudioSource hum;

        void Awake()
        {
            // Mono hum at the fixture; only the budgeted (nearest few) lights run it, like their real light.
            hum = gameObject.AddComponent<AudioSource>();
            hum.playOnAwake = false;
            hum.loop = true;
            hum.spatialBlend = 1f;
            hum.dopplerLevel = 0f;
            hum.rolloffMode = AudioRolloffMode.Logarithmic;
            hum.minDistance = 1.5f;
            hum.maxDistance = 10f;
        }

        public void Configure(bool shouldFlicker, float noisePhase)
        {
            flicker = shouldFlicker;
            phase = noisePhase;
            lightSource.intensity = baseIntensity;
        }

        public void SetBudgeted(bool on)
        {
            if (lightSource.enabled != on) lightSource.enabled = on;
            if (on && !hum.isPlaying) StartHum();
            else if (!on && hum.isPlaying) hum.Stop();
        }

        void StartHum()
        {
            var audio = GameAudio.Instance;
            if (audio == null || audio.Library.fluorescentLoops == null || audio.Library.fluorescentLoops.Length == 0) return;
            var loops = audio.Library.fluorescentLoops;
            hum.clip = loops[Mathf.Abs(Mathf.FloorToInt(phase * 7f)) % loops.Length];
            hum.volume = 0.6f * audio.AmbienceVolume;
            // Neighbouring hums never phase together (skipped while a web build is still decoding the clip).
            if (hum.clip.loadState == AudioDataLoadState.Loaded) hum.time = Random.Range(0f, hum.clip.length * 0.9f);
            hum.Play();
        }

        void OnEnable()
        {
            lightSource.enabled = false;
            wasDropped = false;
            All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
            lightSource.enabled = false;
            hum.Stop();
        }

        void Update()
        {
            if (!flicker || !lightSource.enabled) return;
            float t = Time.time + phase;
            // Mostly steady with sudden dropouts, like a failing tube.
            bool dropped = Mathf.PerlinNoise(t * 2.3f, phase) < 0.32f;
            float dropout = dropped ? 0.1f : 1f;
            // The starter ticks as the tube struggles back on.
            if (wasDropped && !dropped && Time.time >= nextFlickerSound) PlayFlicker();
            wasDropped = dropped;
            float buzz = 0.85f + 0.15f * Mathf.PerlinNoise(t * 25f, phase * 0.5f);
            lightSource.intensity = baseIntensity * dropout * buzz;
            if (hum.isPlaying) hum.volume = (dropped ? 0.15f : 0.6f) * (GameAudio.Instance != null ? GameAudio.Instance.AmbienceVolume : 1f);
        }

        void PlayFlicker()
        {
            var audio = GameAudio.Instance;
            if (audio == null) return;
            nextFlickerSound = Time.time + Random.Range(1.5f, 4f);
            var clip = AudioLibrary.Pick(audio.Library.starterFlickers, ref lastFlicker);
            if (clip != null) hum.PlayOneShot(clip, 0.8f);
        }
    }
}
