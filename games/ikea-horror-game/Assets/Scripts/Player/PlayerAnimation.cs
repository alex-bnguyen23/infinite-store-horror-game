using System;
using UnityEngine;

[RequireComponent(typeof(Animator))]
[DisallowMultipleComponent]
public sealed class PlayerAnimation : MonoBehaviour
{
    static readonly int Speed = Animator.StringToHash("Speed");
    static readonly int Crouch = Animator.StringToHash("Crouch");
    static readonly int Caught = Animator.StringToHash("Caught");

    Animator animator;
    bool caught;
    int lastStepFrame = -1;

    // Audio only. Enemy perception uses movement state independently of animation.
    public event Action<float> Footstep;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
    }

    // Call once per frame with actual horizontal speed in metres per second.
    public void SetMovement(float speed, bool crouching)
    {
        if (caught) return;
        animator.SetBool(Crouch, crouching);
        animator.SetFloat(Speed, Mathf.Clamp(speed, 0f, crouching ? 1.5f : 6f), 0.08f, Time.deltaTime);
    }

    public void PlayCaught()
    {
        if (caught) return;
        caught = true;
        animator.SetTrigger(Caught);
    }

    // Synchronized blend children fire together. Only the dominant clip plays audio.
    public void OnFootstep(AnimationEvent step)
    {
        if (caught || step.animatorClipInfo.weight < 0.5f || lastStepFrame == Time.frameCount) return;
        lastStepFrame = Time.frameCount;
        Footstep?.Invoke(step.floatParameter);
    }
}
