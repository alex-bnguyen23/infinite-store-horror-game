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

    Animator animator;
    bool chasing;
    bool caught;
    int lastStepFrame;

    public event Action<float> Footstep;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
    }

    void OnEnable()
    {
        chasing = caught = false;
        lastStepFrame = -1;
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
