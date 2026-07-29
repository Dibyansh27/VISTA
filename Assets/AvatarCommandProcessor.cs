using UnityEngine;
using Vista.Runtime;

/// Kept for scene backwards-compatibility — thin wrapper that delegates to
/// AvatarAnimationController so command vocabulary stays in one place.
public class AvatarCommandProcessor : MonoBehaviour
{
    public Animator avatarAnimator;
    public AvatarAnimationController animationController;

    private void Start()
    {
        if (animationController == null)
            animationController = GetComponent<AvatarAnimationController>()
                                  ?? GetComponentInChildren<AvatarAnimationController>();

        if (animationController != null && animationController.avatarAnimator == null && avatarAnimator != null)
            animationController.avatarAnimator = avatarAnimator;
    }

    public void ProcessCommand(string command)
    {
        if (animationController != null)
        {
            animationController.TriggerAnimationFromText(command);
            return;
        }
        // Fallback: direct Animator path if no controller wired.
        if (avatarAnimator == null || string.IsNullOrEmpty(command)) return;
        var action = AvatarActionRecognizer.Recognize(command);
        if (action.IsValid) avatarAnimator.SetTrigger(action.TriggerName);
    }
}
