# Spawner Death Effect — Technical Reference

**Scene:** Assets/Scenes/BossScene.unity  
**Object:** CellularSpawner  
**Script:** Assets/Scripts/SpawnerDeathEffect.cs

## Sequence

1. HealthComponent.OnKilled begins the effect once and hides the spawner health bar.
2. Detach bloodScatterVFX at the spawner's world position.
3. Over 0.8 seconds of unscaled time, shrink the spawner and blend supported renderer colors 60% toward black.
4. Activate the VFX and send OnPlay.
5. Destroy the detached VFX and spawner after the configured 4-second cleanup delay.

The VFX starts inactive. Its automatic initial event is suppressed; the script explicitly sends OnPlay after the shrink. This keeps the burst death-only.

## Why the renderer code exists

The script caches renderer material colors that expose _BaseColor or _Color. During the transition it writes the gradual tint using a per-renderer MaterialPropertyBlock. This confines the effect to this spawner instead of changing a shared material used by other objects. The blood VFX hierarchy is excluded.

Materials without either color property are skipped. No custom shader is created and shared material assets are not edited. Shrinking and VFX playback still occur if tint is unsupported.

## Saved Inspector settings

- shrinkAndBlackenDuration: 0.8 seconds
- darkeningAmount: 0.6
- effectCleanupDelay: 4 seconds
- bloodScatterEffect: child bloodScatterVFX
- spawnerHealthBar: assigned health UI root
- bloodScatterVFX: inactive before death

Playtest once by killing the spawner. Check the transition, single burst, health bar hiding, detached VFX finishing, despawn, and Console. Visible tint depends on renderer shaders/material color properties.
