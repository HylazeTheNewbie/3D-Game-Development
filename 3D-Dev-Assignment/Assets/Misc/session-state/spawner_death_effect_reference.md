# Spawner Death Effect — Technical Reference

**Scene:** Assets/Scenes/BossScene.unity  
**Object:** CellularSpawner  
**Script:** Assets/Scripts/SpawnerDeathEffect.cs

## Sequence

1. HealthComponent.OnKilled starts the effect once and hides SpawnerHealthBar.
2. The bloodScatterVFX child is detached at the spawner's world position as death begins.
3. Over 3 seconds of unscaled time, the spawner shrinks to zero while supported renderer colors blend 60% toward black.
4. The script activates bloodScatterVFX and sends its OnPlay event.
5. Four seconds after the VFX starts, the script destroys both the detached VFX object and the spawner.

The VFX child is saved in BossScene and its Visual Effect Graph exposes OnPlay and OnStop events. At runtime, SpawnerDeathEffect clears the automatic initial event and deactivates the child during Awake; it explicitly sends OnPlay only after the shrink. This keeps the burst death-only.

## Renderer tint

The script caches renderer material colors exposing _BaseColor or _Color. During the transition it writes the gradual tint with per-renderer MaterialPropertyBlock values. This isolates the color change to the spawner instead of changing a shared material used elsewhere. The blood VFX hierarchy is excluded.

Materials without either color property are skipped. No custom shader or material asset is edited. Shrinking and the death VFX continue even when a shader has no supported color property.

## Saved Inspector settings

- shrinkAndBlackenDuration: 3 seconds
- darkeningAmount: 0.6
- effectCleanupDelay: 4 seconds
- bloodScatterEffect: child bloodScatterVFX
- spawnerHealthBar: SpawnerHealthBar
- root SphereCollider: trigger enabled, center (0,0,0), radius 2.955 local
- bloodScatterVFX: inactive before death

## Self-test (2026-12-08)

- Before death, the VFX was inactive and the health bar was active.
- Fifteen body hits using the existing weapon hit handler reduced spawner HP from 500 to 0.
- On death, the health bar was hidden and the VFX was detached. The VFX GameObject became active after the shrink phase.
- Cleanup was temporarily set to 30 seconds in Play Mode to keep the detached effect available for inspection; this was runtime-only. The saved cleanup delay remained 4 seconds.
- Unity Console contained zero errors and one unrelated warning: “Failed to create agent because there is no valid NavMesh.”
- Limitation: the particle burst was not captured visually. Its Graph OnPlay event exists and is sent by the death script, but a frame showing the particles was not obtained.

## Tuning and next playtest

Adjust the saved Inspector fields on CellularSpawner > SpawnerDeathEffect. For visual review, reduce the spawner to zero HP and check the darken/shrink sequence, single OnPlay burst, hidden health bar, and cleanup. Tint appearance depends on the renderer shaders exposing _BaseColor or _Color.
