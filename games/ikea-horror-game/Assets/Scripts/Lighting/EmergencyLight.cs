using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace InfiniteStore
{
    // A ceiling fixture on emergency power. Its glow is always visible; LightBudget decides
    // whether its real light is on (only the nearest few at once).
    [DisallowMultipleComponent]
    [AutoStaticsCleanup]
    public sealed partial class EmergencyLight : MonoBehaviour
    {
        public static readonly List<EmergencyLight> All = new List<EmergencyLight>();

        [SerializeField] Light lightSource;
        [SerializeField] float baseIntensity = 4f;

        bool flicker;
        float phase;

        public void Configure(bool shouldFlicker, float noisePhase)
        {
            flicker = shouldFlicker;
            phase = noisePhase;
            lightSource.intensity = baseIntensity;
        }

        public void SetBudgeted(bool on)
        {
            if (lightSource.enabled != on) lightSource.enabled = on;
        }

        void OnEnable()
        {
            lightSource.enabled = false;
            All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        void Update()
        {
            if (!flicker || !lightSource.enabled) return;
            float t = Time.time + phase;
            // Mostly steady with sudden dropouts, like a failing tube.
            float dropout = Mathf.PerlinNoise(t * 2.3f, phase) < 0.32f ? 0.1f : 1f;
            float buzz = 0.85f + 0.15f * Mathf.PerlinNoise(t * 25f, phase * 0.5f);
            lightSource.intensity = baseIntensity * dropout * buzz;
        }
    }
}
