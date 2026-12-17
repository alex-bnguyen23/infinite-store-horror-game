using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

namespace InfiniteStore
{
    // Reads the project-wide actions (Assets/InputSystem_Actions.inputactions) through callbacks.
    // Gameplay code reads these values instead of touching devices directly.
    [DefaultExecutionOrder(-100)]
    [AutoStaticsCleanup]
    public sealed partial class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        public Vector2 Move { get; set; }
        public bool SprintHeld { get; set; }
        public bool CrouchHeld { get; set; }
        public event Action PausePressed;

        InputActionMap playerMap;
        InputAction move, look, sprint, crouch, pause;
        Vector2 pointerLookAccumulated;
        Vector2 stickLook;

        void Awake()
        {
            Instance = this;
            var actions = InputSystem.actions;
            playerMap = actions.FindActionMap("Player", true);
            move = playerMap.FindAction("Move", true);
            look = playerMap.FindAction("Look", true);
            sprint = playerMap.FindAction("Sprint", true);
            crouch = playerMap.FindAction("Crouch", true);
            pause = playerMap.FindAction("Pause", true);
        }

        void OnEnable()
        {
            move.performed += OnMove; move.canceled += OnMove;
            look.performed += OnLook; look.canceled += OnLook;
            sprint.performed += OnSprint; sprint.canceled += OnSprint;
            crouch.performed += OnCrouch; crouch.canceled += OnCrouch;
            pause.performed += OnPause;
            playerMap.Enable();
        }

        void OnDisable()
        {
            move.performed -= OnMove; move.canceled -= OnMove;
            look.performed -= OnLook; look.canceled -= OnLook;
            sprint.performed -= OnSprint; sprint.canceled -= OnSprint;
            crouch.performed -= OnCrouch; crouch.canceled -= OnCrouch;
            pause.performed -= OnPause;
            Move = Vector2.zero;
            SprintHeld = CrouchHeld = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Returns this frame's look rotation in degrees (x = yaw, y = pitch) and clears pointer motion.
        public Vector2 ConsumeLook(float mouseDegreesPerPixel, float stickDegreesPerSecond)
        {
            Vector2 result = pointerLookAccumulated * mouseDegreesPerPixel + stickLook * (stickDegreesPerSecond * Time.unscaledDeltaTime);
            pointerLookAccumulated = Vector2.zero;
            return result;
        }

        public void ClearLook()
        {
            pointerLookAccumulated = Vector2.zero;
        }

        void OnMove(InputAction.CallbackContext c) => Move = c.canceled ? Vector2.zero : Vector2.ClampMagnitude(c.ReadValue<Vector2>(), 1f);

        void OnLook(InputAction.CallbackContext c)
        {
            if (c.control != null && c.control.device is Pointer)
            {
                if (!c.canceled) pointerLookAccumulated += c.ReadValue<Vector2>();
            }
            else
            {
                stickLook = c.canceled ? Vector2.zero : c.ReadValue<Vector2>();
            }
        }

        void OnSprint(InputAction.CallbackContext c) => SprintHeld = !c.canceled;
        void OnCrouch(InputAction.CallbackContext c) => CrouchHeld = !c.canceled;
        void OnPause(InputAction.CallbackContext c) => PausePressed?.Invoke();
    }
}
