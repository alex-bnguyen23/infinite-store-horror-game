using System;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(Animator))]
public sealed class EnemyAnimation : MonoBehaviour
{
    static readonly int Speed = Animator.StringToHash("Speed");
    static readonly int Noticed = Animator.StringToHash("Noticed");
    static readonly int Chasing = Animator.StringToHash("Chasing");
    static readonly int Searching = Animator.StringToHash("Searching");
    static readonly int Catch = Animator.StringToHash("Catch");

    [Header("Head look")]
    [SerializeField] float maxYaw = 75f;
    [SerializeField] float maxPitchUp = 40f;
    [SerializeField] float maxPitchDown = 50f;
    [Tooltip("How fast the head snaps onto you (weight per second). High = sudden, which reads as unnatural.")]
    [SerializeField] float lookInSpeed = 7f;
    [SerializeField] float lookOutSpeed = 1.5f;
    [SerializeField, Range(0f, 1f)] float neckShare = 0.35f;

    Animator animator;
    bool chasing;
    bool caught;
    int lastStepFrame;
    Transform head, neck;
    Vector3 headForwardLocal;
    Vector3 lookTarget;
    bool lookActive;
    float lookWeight;

    public event Action<float> Footstep;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        if (animator.isHuman)
        {
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            // In the bind pose the face points along the body's forward; remember that axis in head space.
            if (head != null) headForwardLocal = Quaternion.Inverse(head.rotation) * transform.forward;
        }
    }

    void OnEnable()
    {
        chasing = caught = false;
        lastStepFrame = -1;
        lookActive = false;
        lookWeight = 0f;
        animator.Rebind();
        animator.Update(0f);
    }

    // The AI supplies actual horizontal speed and intent. Detection stays outside the Animator.
    public void SetMovement(float speed, bool isChasing, bool isSearching)
    {
        if (caught) return;
        if (isChasing && !chasing) animator.SetTrigger(Noticed);
        if (!isChasing && chasing) animator.ResetTrigger(Noticed);
        chasing = isChasing;
        animator.SetBool(Chasing, chasing);
        animator.SetBool(Searching, !chasing && isSearching);
        animator.SetFloat(Speed, Mathf.Max(0f, speed));
    }

    // Turn the head toward a world point (the player's eyes) while active; eases back when not.
    public void SetLookTarget(Vector3 point, bool active)
    {
        lookTarget = point;
        lookActive = active;
    }

    void LateUpdate()
    {
        if (head == null) return;
        lookWeight = Mathf.MoveTowards(lookWeight, lookActive ? 1f : 0f, (lookActive ? lookInSpeed : lookOutSpeed) * Time.deltaTime);
        if (lookWeight <= 0.001f) return;

        // Clamp the wanted direction relative to the body so the head never turns past what a neck could.
        Vector3 local = transform.InverseTransformDirection(lookTarget - head.position);
        float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);
        float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -maxPitchUp, maxPitchDown);
        Vector3 wanted = transform.rotation * (Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward);

        // Applied on top of the animated pose every frame, so nothing accumulates.
        if (neck != null)
        {
            Quaternion neckDelta = Quaternion.FromToRotation(head.rotation * headForwardLocal, wanted);
            neck.rotation = Quaternion.Slerp(Quaternion.identity, neckDelta, neckShare * lookWeight) * neck.rotation;
        }
        Quaternion headDelta = Quaternion.FromToRotation(head.rotation * headForwardLocal, wanted);
        head.rotation = Quaternion.Slerp(Quaternion.identity, headDelta, lookWeight) * head.rotation;
    }

    public void PlayCatch()
    {
        if (caught) return;
        caught = true;
        animator.SetTrigger(Catch);
    }

    public void OnFootstep(AnimationEvent step)
    {
        if (caught || step.animatorClipInfo.weight < 0.5f || lastStepFrame == Time.frameCount) return;
        lastStepFrame = Time.frameCount;
        Footstep?.Invoke(step.floatParameter);
    }
}
