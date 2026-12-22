using UnityEngine;
using Vista.Runtime;

public class AvatarAnimationController : MonoBehaviour
{
    public Animator avatarAnimator;

    public bool TriggerAnimationFromText(string text) => Play(AvatarActionRecognizer.Recognize(text));

    public bool Play(AvatarActionRecognizer.Action action)
    {
        if (!action.IsValid || !avatarAnimator || !avatarAnimator.runtimeAnimatorController) return false;
        // Keep only the most recent gesture when two commands arrive in the same frame.
        bool supported = false;
        foreach (var parameter in avatarAnimator.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Trigger) continue;
            if (parameter.name == action.TriggerName) supported = true;
            else avatarAnimator.ResetTrigger(parameter.nameHash);
        }
        if (supported) avatarAnimator.SetTrigger(action.TriggerName);
        return supported;
    }

    public void StartTalkingAnimation() => avatarAnimator.SetBool("IsTalking", true);
    public void StopTalkingAnimation() => avatarAnimator.SetBool("IsTalking", false);
}
