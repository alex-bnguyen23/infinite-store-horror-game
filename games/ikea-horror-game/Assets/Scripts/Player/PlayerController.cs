using System;
using UnityEngine;

namespace InfiniteStore
{
    // First-person walk / sprint / crouch with stamina, from docs/guide/game-rules.md section 6.
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        public const float WalkSpeed = 3f;
        public const float SprintSpeed = 6f;
        public const float CrouchSpeed = 1.5f;

        // Hearing ranges for employees (game rules, section 4).
        public const float SprintNoise = 15f;
        public const float WalkNoise = 4f;
        public const float CrouchNoise = 1.5f;

        [Header("References")]
        [SerializeField] Transform cameraPivot;
        [SerializeField] Transform cameraTransform;

        [Header("Look")]
        [SerializeField] float mouseDegreesPerPixel = 0.08f;
        [SerializeField] float stickDegreesPerSecond = 160f;
        [SerializeField] float maxPitch = 85f;

        [Header("Body")]
        [SerializeField] float standHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.1f;
        [SerializeField] float standEyeHeight = 1.65f;
        [SerializeField] float crouchEyeHeight = 0.85f;
        [SerializeField] float acceleration = 18f;

        [Header("Stamina")]
        [SerializeField] float sprintSeconds = 8f;
        [SerializeField] float refillSeconds = 10f;

        [Header("Head bob")]
        [SerializeField] float bobAmplitude = 0.035f;
        [SerializeField] float bobStepsPerMetre = 0.55f;

        CharacterController controller;
        PlayerAnimation bodyAnimation;
        Light ownLight;
        float ownLightIntensity;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float yaw, pitch;
        float eyeHeight;
        float bobPhase, bobWeight;
        float shake;
        float stepDistance;

        // One footstep, fired by distance travelled (audio picks the clip from IsSprinting / IsCrouching).
        public event Action Footstep;

        public bool InputEnabled { get; set; }
        public float Stamina01 { get; private set; } = 1f;
        public bool Exhausted { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public float Speed { get; private set; }
        public Vector3 EyePosition => cameraPivot.position;
        public Vector3 Forward => transform.forward;

        // How far away an employee can hear you right now.
        public float NoiseRadius
        {
            get
            {
                if (Speed < 0.2f) return 0f;
                if (IsSprinting) return SprintNoise;
                return IsCrouching ? CrouchNoise : WalkNoise;
            }
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            bodyAnimation = GetComponentInChildren<PlayerAnimation>();
            ownLight = GetComponentInChildren<Light>();
            if (ownLight != null) ownLightIntensity = ownLight.intensity;
            yaw = transform.eulerAngles.y;
            eyeHeight = standEyeHeight;
            ApplyHeight(standHeight);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var input = GameInput.Instance;
            Vector2 moveInput = Vector2.zero;
            bool wantsSprint = false, wantsCrouch = false;

            if (InputEnabled && input != null)
            {
                Vector2 look = input.ConsumeLook(mouseDegreesPerPixel, stickDegreesPerSecond);
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);
                moveInput = input.Move;
                wantsSprint = input.SprintHeld;
                wantsCrouch = input.CrouchHeld;
            }

            IsCrouching = wantsCrouch;
            bool moving = moveInput.sqrMagnitude > 0.01f;
            IsSprinting = wantsSprint && moving && !IsCrouching && !Exhausted && Stamina01 > 0f;

            // Stamina: drains while sprinting, refills otherwise. Running dry locks sprint until full.
            if (IsSprinting)
            {
                Stamina01 -= dt / sprintSeconds;
                if (Stamina01 <= 0f)
                {
                    Stamina01 = 0f;
                    Exhausted = true;
                    IsSprinting = false;
                }
            }
            else
            {
                Stamina01 = Mathf.Min(1f, Stamina01 + dt / refillSeconds);
                if (Exhausted && Stamina01 >= 1f) Exhausted = false;
            }

            float targetSpeed = IsSprinting ? SprintSpeed : IsCrouching ? CrouchSpeed : WalkSpeed;
            Vector3 wish = transform.right * moveInput.x + transform.forward * moveInput.y;
            Vector3 targetVelocity = wish * targetSpeed;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * dt);

            verticalVelocity = controller.isGrounded ? -2f : verticalVelocity + Physics.gravity.y * dt;
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);

            Vector3 actual = controller.velocity;
            actual.y = 0f;
            Speed = actual.magnitude;

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            UpdateSteps(dt);
            UpdateCrouch(dt);
            UpdateCamera(dt);

            if (bodyAnimation != null) bodyAnimation.SetMovement(Speed, IsCrouching);
        }

        void UpdateSteps(float dt)
        {
            if (Speed < 0.4f || !controller.isGrounded)
            {
                // Half a stride already "taken", so the first step lands soon after you start moving.
                stepDistance = 0.5f;
                return;
            }
            // Longer strides when faster: about 1.7 steps/s crouching, 2.4 walking, 3 sprinting.
            float stride = Mathf.Lerp(0.9f, 2f, Mathf.InverseLerp(CrouchSpeed, SprintSpeed, Speed));
            stepDistance += Speed * dt / stride;
            if (stepDistance >= 1f)
            {
                stepDistance -= 1f;
                Footstep?.Invoke();
            }
        }

        void UpdateCrouch(float dt)
        {
            float targetHeight = IsCrouching ? crouchHeight : standHeight;
            ApplyHeight(Mathf.MoveTowards(controller.height, targetHeight, 4f * dt));
            eyeHeight = Mathf.MoveTowards(eyeHeight, IsCrouching ? crouchEyeHeight : standEyeHeight, 4f * dt);
        }

        void ApplyHeight(float height)
        {
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        void UpdateCamera(float dt)
        {
            // Step-driven bob that settles to zero when you stop.
            bobWeight = Mathf.MoveTowards(bobWeight, Speed > 0.2f ? Mathf.Clamp01(Speed / SprintSpeed) + 0.4f : 0f, 3f * dt);
            bobPhase += Speed * bobStepsPerMetre * dt * Mathf.PI * 2f;
            float bobY = Mathf.Sin(bobPhase) * bobAmplitude * bobWeight;
            float bobX = Mathf.Cos(bobPhase * 0.5f) * bobAmplitude * 0.6f * bobWeight;

            cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
            Vector3 shakeOffset = shake > 0f ? UnityEngine.Random.insideUnitSphere * (shake * 0.05f) : Vector3.zero;
            cameraTransform.localPosition = new Vector3(bobX, bobY, 0f) + shakeOffset;
        }

        // Death sequence: turn the view toward a point (the employee's face).
        public void LookTowards(Vector3 point, float t)
        {
            Vector3 dir = point - cameraPivot.position;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion look = Quaternion.LookRotation(dir);
            Vector3 e = look.eulerAngles;
            float targetPitch = e.x > 180f ? e.x - 360f : e.x;
            yaw = Mathf.LerpAngle(yaw, e.y, t);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(targetPitch, -maxPitch, maxPitch), t);
        }

        public void AddShake(float amount) => shake = Mathf.Max(shake, amount);

        // 1 = normal. The death sequence dims it so a face half a metre away isn't blown out.
        public void SetLightScale(float scale)
        {
            if (ownLight != null) ownLight.intensity = ownLightIntensity * scale;
        }

        public void PlayCaught()
        {
            if (bodyAnimation != null) bodyAnimation.PlayCaught();
        }
    }
}
