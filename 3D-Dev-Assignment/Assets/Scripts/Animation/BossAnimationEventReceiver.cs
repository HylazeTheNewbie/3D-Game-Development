using System;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class BossAnimationEventReceiver : MonoBehaviour
{
    [Serializable] public sealed class AnimationCue : UnityEvent { }

    [SerializeField] private AnimationCue warningStarted = new AnimationCue();
    [SerializeField] private AnimationCue warningEnded = new AnimationCue();
    [SerializeField] private AnimationCue laserCharged = new AnimationCue();
    [SerializeField] private AnimationCue laserStarted = new AnimationCue();
    [SerializeField] private AnimationCue laserEnded = new AnimationCue();
    [SerializeField] private AnimationCue projectileReleased = new AnimationCue();
    [SerializeField] private AnimationCue stompImpacted = new AnimationCue();

    public event Action<string> AnimationEventReceived;

    public void BossWarningOn() { GetComponent<BossAttackWarningVisuals>()?.ShowWarning(); Raise(warningStarted, nameof(BossWarningOn)); }
    public void BossWarningOff() { GetComponent<BossAttackWarningVisuals>()?.HideWarning(); Raise(warningEnded, nameof(BossWarningOff)); }
    public void BossLaserCharge() { GetComponent<BossLaserVisual>()?.Charge(); Raise(laserCharged, nameof(BossLaserCharge)); }
    public void BossLaserStart() { GetComponent<BossLaserVisual>()?.StartBeam(); Raise(laserStarted, nameof(BossLaserStart)); }
    public void BossLaserStop() { GetComponent<BossLaserVisual>()?.StopBeam(); Raise(laserEnded, nameof(BossLaserStop)); }
    public void BossProjectileRelease() { GetComponent<BossProjectileVisual>()?.Fire(); Raise(projectileReleased, nameof(BossProjectileRelease)); }
    public void BossStompImpact() => Raise(stompImpacted, nameof(BossStompImpact));

    private void Raise(AnimationCue cue, string cueName)
    {
        cue.Invoke();
        AnimationEventReceived?.Invoke(cueName);
    }
}
