using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;

namespace InfiniteStore
{
    public enum RunState { Ready, Running, Paused, Dying, Dead }

    // The one owner of run state: timer, difficulty, fog, pause, death and best time.
    // UI and other systems subscribe to StateChanged instead of reaching into gameplay code.
    [DefaultExecutionOrder(-50)]
    [AutoStaticsCleanup]
    public sealed partial class GameManager : MonoBehaviour
    {
        const string BestTimeKey = "InfiniteStore.BestTime";

        // Survives the scene reload so "Try again" skips the title screen.
        static bool startOnLoad;

        public static GameManager Instance { get; private set; }

        [SerializeField] PlayerController player;
        [SerializeField] Camera playerCamera;
        [Tooltip("Lights out: the fog is pale while the main lights are on.")]
        [SerializeField] StoreLights lights;
        [Tooltip("0 = new random seed every run.")]
        [SerializeField] int fixedSeed;

        [Header("Fog")]
        [SerializeField] Color fogColor = new Color(0.012f, 0.012f, 0.016f);
        [SerializeField] float fogStart = 1.5f;
        [SerializeField] float fogChangePerSecond = 0.25f;

        [Header("Death")]
        [SerializeField] float faceTurnSeconds = 0.25f;
        [SerializeField] float holdOnFaceSeconds = 1.0f;
        [SerializeField, Range(0f, 1f)] float catchLightScale = 0.06f;

        public RunState State { get; private set; } = RunState.Ready;
        public event Action<RunState> StateChanged;

        public int Seed { get; private set; }
        public float SurvivalTime { get; private set; }
        public float BestTime { get; private set; }
        public bool IsNewBest { get; private set; }
        public DifficultyStage Stage { get; private set; }
        public float VisibleDistance { get; private set; }
        public PlayerController Player => player;

        bool cursorWasLocked;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Seed = fixedSeed != 0 ? fixedSeed : Environment.TickCount ^ Guid.NewGuid().GetHashCode();
            BestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);
            Stage = Difficulty.Evaluate(0f);
            VisibleDistance = Stage.VisibleDistance;
            ApplyFog();
            player.InputEnabled = false;
        }

        void OnEnable()
        {
            if (GameInput.Instance != null) GameInput.Instance.PausePressed += OnPausePressed;
        }

        void OnDisable()
        {
            if (GameInput.Instance != null) GameInput.Instance.PausePressed -= OnPausePressed;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (startOnLoad)
            {
                startOnLoad = false;
                StartRun();
            }
            else
            {
                SetCursorLocked(false);
            }
        }

        void Update()
        {
            if (State != RunState.Running) return;

            SurvivalTime += Time.deltaTime;
            Stage = Difficulty.Evaluate(SurvivalTime);
            VisibleDistance = Mathf.MoveTowards(VisibleDistance, Stage.VisibleDistance, fogChangePerSecond * Time.deltaTime);
            ApplyFog();

            // In a browser, Esc releases the mouse before the game sees the key: losing the mouse pauses.
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (locked) cursorWasLocked = true;
            else if (cursorWasLocked) Pause();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && State == RunState.Running) Pause();
        }

        void ApplyFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // fogColor is the dark store; lights out moves from the lit fog to it.
            Color color = lights != null ? Color.Lerp(fogColor, lights.LitFogColor, lights.Level) : fogColor;
            RenderSettings.fogColor = color;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = VisibleDistance + 1f;
            if (playerCamera != null)
            {
                playerCamera.farClipPlane = VisibleDistance + 1.5f;
                playerCamera.backgroundColor = color;
            }
        }

        public void StartRun()
        {
            if (State != RunState.Ready) return;
            SurvivalTime = 0f;
            player.InputEnabled = true;
            if (GameInput.Instance != null) GameInput.Instance.ClearLook();
            cursorWasLocked = false;
            SetCursorLocked(true);
            Set(RunState.Running);
        }

        void OnPausePressed()
        {
            if (State == RunState.Running) Pause();
            else if (State == RunState.Paused) Resume();
        }

        public void Pause()
        {
            if (State != RunState.Running) return;
            Time.timeScale = 0f;
            player.InputEnabled = false;
            SetCursorLocked(false);
            Set(RunState.Paused);
        }

        public void Resume()
        {
            if (State != RunState.Paused) return;
            Time.timeScale = 1f;
            player.InputEnabled = true;
            if (GameInput.Instance != null) GameInput.Instance.ClearLook();
            cursorWasLocked = false;
            SetCursorLocked(true);
            Set(RunState.Running);
        }

        public void PlayerCaught(EmployeeAI employee)
        {
            if (State != RunState.Running) return;
            player.InputEnabled = false;
            employee.BeginCatch();
            player.PlayCaught();
            Set(RunState.Dying);
            StartCoroutine(DeathSequence(employee));
        }

        IEnumerator DeathSequence(EmployeeAI employee)
        {
            // First person throughout: snap to its blank face, shake, cut to black (game rules, section 5).
            player.AddShake(1f);
            float t = 0f;
            while (t < faceTurnSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / faceTurnSeconds);
                employee.LungeTowardsPlayer(k);
                player.SetLightScale(Mathf.Lerp(1f, catchLightScale, k));
                player.LookTowards(employee.HeadPosition, k);
                yield return null;
            }
            t = 0f;
            while (t < holdOnFaceSeconds)
            {
                t += Time.deltaTime;
                player.LookTowards(employee.HeadPosition, 1f);
                yield return null;
            }

            IsNewBest = SurvivalTime > BestTime;
            if (IsNewBest)
            {
                BestTime = SurvivalTime;
                PlayerPrefs.SetFloat(BestTimeKey, BestTime);
                PlayerPrefs.Save();
            }
            SetCursorLocked(false);
            Set(RunState.Dead);
        }

        public void TryAgain()
        {
            startOnLoad = true;
            Reload();
        }

        public void GoToMenu()
        {
            startOnLoad = false;
            Reload();
        }

        void Reload()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Set(RunState next)
        {
            State = next;
            StateChanged?.Invoke(next);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
