using UnityEngine;
using Vista.Runtime;

public class AvatarAnimationController : MonoBehaviour
{
    public Animator avatarAnimator;

    [Tooltip("Log every recognition attempt (spammy) — keep off in release.")]
    public bool verboseLogging = false;

    private static readonly int _isTalkingHash = Animator.StringToHash("IsTalking");

    private void Start()
    {
        if (avatarAnimator == null)
        {
            avatarAnimator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            if (avatarAnimator == null)
                Debug.LogError("[AvatarAnimationController] Animator not found on avatar.");
        }
    }

    public bool TriggerAnimationFromText(string input)
    {
        if (avatarAnimator == null || string.IsNullOrEmpty(input)) return false;

        var action = AvatarActionRecognizer.Recognize(input);
        if (!action.IsValid)
        {
            if (verboseLogging) Debug.Log($"[Avatar] no action matched in: '{input}'");
            return false;
        }

        if (!HasParameter(action.TriggerName))
        {
            Debug.LogWarning($"[Avatar] recognized '{action.DisplayName}' but Animator has no '{action.TriggerName}' trigger. " +
                             "Add it in your Animator Controller to enable this animation.");
            return false;
        }

        avatarAnimator.SetTrigger(action.TriggerName);
        if (verboseLogging) Debug.Log($"[Avatar] played '{action.DisplayName}' → trigger '{action.TriggerName}'");
        return true;
    }

    public void StartTalkingAnimation()
    {
        if (avatarAnimator != null) avatarAnimator.SetBool(_isTalkingHash, true);
    }

    public void StopTalkingAnimation()
    {
        if (avatarAnimator != null) avatarAnimator.SetBool(_isTalkingHash, false);
    }

    private bool HasParameter(string paramName)
    {
        if (avatarAnimator == null || avatarAnimator.runtimeAnimatorController == null) return false;
        foreach (var p in avatarAnimator.parameters)
            if (p.name == paramName) return true;
        return false;
    }
}
