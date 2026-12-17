using UnityEngine;
using UnityEngine.Rendering;
using Unity.Scripting.LifecycleManagement;

namespace InfiniteStore
{
    // Lights out (game rules, section 2): every run starts with the store fully lit, then the main
    // lights shut off in banks until the store is back to its normal dark lighting.
    // "Lit" is only fixture glow plus store-wide ambient light and a pale fog: it adds no real lights.
    // The dark end is the scene's own lighting (ambient from the scene, fog color from GameManager), unchanged.
    [DefaultExecutionOrder(-45)]
    [AutoStaticsCleanup]
    public sealed partial class StoreLights : MonoBehaviour
    {
        public static StoreLights Instance { get; private set; }

        [SerializeField] GameManager game;

        [Header("Fully lit store")]
        [SerializeField] Color litAmbient = new Color(0.46f, 0.47f, 0.49f);
        [SerializeField] Color litFogColor = new Color(0.25f, 0.26f, 0.27f);

        [Header("Bank off sound")]
        [SerializeField, Range(0f, 1f)] float clunkVolume = 0.9f;
        [Tooltip("Played from this far away, in a random direction: a breaker somewhere in the store.")]
        [SerializeField] float clunkDistance = 8f;

        Color darkAmbient;
        // URP lights surfaces from the ambient probe, not RenderSettings.ambientLight, so both move together.
        SphericalHarmonicsL2 darkProbe, litProbe;
        int banksOff;
        AudioSource clunk;

        // 1 = every bank on, 0 = every bank off (the normal dark store).
        public float Level => 1f - (float)banksOff / Banks;

        // One bank goes off each time the hunt gets harder (1:00, 3:00, 5:00, 8:00).
        static int Banks => Difficulty.StepCount;
        public Color LitFogColor => litFogColor;

        // Whether the fixture with this bank roll is still on. Dark when there is no StoreLights in the scene.
        public static bool IsLit(float bankRoll) =>
            Instance != null && Mathf.Min(Banks - 1, (int)(bankRoll * Banks)) >= Instance.banksOff;

        void Awake()
        {
            Instance = this;
            darkAmbient = RenderSettings.ambientLight;
            darkProbe = RenderSettings.ambientProbe; // the scene's own ambient: exactly where lights out ends
            litProbe = new SphericalHarmonicsL2();
            // The probe holds linear values, as Unity builds it from a flat ambient color.
            litProbe.AddAmbientLight(QualitySettings.activeColorSpace == ColorSpace.Linear ? litAmbient.linear : litAmbient);
            ApplyAmbient();

            // Its own object: it moves to a spot near the player each time it plays.
            var clunkGo = new GameObject("Light Bank Off");
            clunkGo.transform.SetParent(transform, false);
            clunk = clunkGo.AddComponent<AudioSource>();
            clunk.playOnAwake = false;
            clunk.spatialBlend = 0.4f; // from somewhere in the store, but always heard
            clunk.dopplerLevel = 0f;
            clunk.rolloffMode = AudioRolloffMode.Logarithmic;
            clunk.minDistance = clunkDistance;
            clunk.maxDistance = 40f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (banksOff >= Banks || game == null) return;
            int target = Difficulty.StepsPassed(game.SurvivalTime); // survival time stops while paused
            if (target == banksOff) return;

            banksOff = target;
            ApplyAmbient();
            var all = CeilingFixture.All;
            for (int i = 0; i < all.Count; i++) all[i].Refresh();
            PlayClunk();
        }

        void ApplyAmbient()
        {
            float level = Level;
            RenderSettings.ambientLight = Color.Lerp(darkAmbient, litAmbient, level);
            RenderSettings.ambientProbe = darkProbe * (1f - level) + litProbe * level;
        }

        void PlayClunk()
        {
            var audio = GameAudio.Instance;
            if (audio == null || audio.Library.lightBankOff == null) return;
            Vector2 dir = Random.insideUnitCircle.normalized * clunkDistance;
            clunk.transform.position = game.Player.transform.position + new Vector3(dir.x, StoreGenerator.CeilingHeight, dir.y);
            clunk.pitch = Random.Range(0.94f, 1.04f);
            clunk.PlayOneShot(audio.Library.lightBankOff, clunkVolume * audio.EffectsVolume);
        }
    }
}
