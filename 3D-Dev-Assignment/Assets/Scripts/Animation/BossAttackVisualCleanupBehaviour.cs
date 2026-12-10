using UnityEngine;

/// <summary>
/// Cleans up world-space attack markers if an Animator transition interrupts the clip
/// before its final warning-off or laser-stop animation event.
/// </summary>
public sealed class BossAttackVisualCleanupBehaviour : StateMachineBehaviour
{
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.GetComponent<BossAttackWarningVisuals>()?.HideWarning();
        animator.GetComponent<BossLaserVisual>()?.StopBeam();
    }
}