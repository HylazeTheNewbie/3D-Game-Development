# Context Handover Session 4 — `bloodVFX` Pure-Graph Outer-Shell Burst & Orientation Fixes

**Date**: 2026-12-04  
**Project**: 3D Dev Assignment (Bloody Hell)  
**Workspace**: `Assets/Scenes/BossScene.unity`  
**Unity Version**: Unity 6000.6.8f1 (URP)  

---

## 1. Executive Summary & Objective

The objective of this session was to refine `bloodVFX` (child of `CellularSpawner`) so that blood particles burst uniformly outward from the **visible outer spherical shell** of `CellularSpawner` (simulating spawner destruction), without unwanted particle rotation, and with **zero scripts or code**—keeping everything purely inside the VFX Graph and Shader Graph assets.

---

## 2. Root Causes Identified

1. **Wrong `PositionShape` (`Box` instead of `Sphere`)**:
   - `Assets/Scripts/Editor/BloodVFXSetup.cs` previously passed integer `1` for `PositionShape.shape`, which resolved to `Box` rather than `Sphere`. Because `arcSphere` did not exist on a `Box` block, the sphere radius was never applied and particles spawned inside a `1x1x1` box.
2. **Outer Bounding Cube vs. Visible Sphere Layer (`CellularSpawner`)**:
   - `CellularSpawner` (world position `(-0.29, 17.43, 0.01)`, `localScale = (2, 2, 2)`) contains multiple child meshes:
     - `Object_40`: 24-vertex bounding **cube** (`bounds.extents = (10.40, 10.40, 10.40)`, material `material_0`).
     - `Object_84`: 11,676-vertex **visible outer sphere membrane** (`bounds.extents = (5.91, 5.91, 5.91)`, material `SpawnerMembraneMat`).
   - Using `10.4` spawned particles in empty air outside the visible sphere. Matching `Object_84` requires `radius = 5.91` (since `bloodVFX` has `localScale = (0.5, 0.5, 0.5)` under `CellularSpawner`'s `(2, 2, 2)`, giving `lossyScale = (1, 1, 1)`).
3. **Off-Center Local Position**:
   - `bloodVFX` had `localPosition = (0, -0.85, 0)` instead of `(0, 0, 0)`, offsetting the burst below `CellularSpawner`'s center.
4. **Unwanted Particle Rotation**:
   - System 1 Output's `Orient` block was set to `mode: 6` with `faceRay: 1`, causing particles to tilt/rotate unpredictably.
5. **VelocitySpherical Slot Resync**:
   - After VFX Graph slot resyncing, `VelocitySpherical`'s `MinSpeed` and `MaxSpeed` had reset to `0` and `1`.

---

## 3. Key Work Completed

### A. Pure-Graph VFX Configuration (`Assets/Visual Effect Graph/bloodVFX.vfx`)
- **System 1 (`Spawn System` -> `Initialize` -> `Update` -> `Output`)**:
  - `Loop = false`, `Rate = 64` (single burst via `VFXSpawnerBurst`), `capacity = 128`.
  - `PositionShape`: `shape = 0` (`Sphere`), `positionMode = 0` (`Surface`), `spawnMode = 0` (`Random`), `arcSphere.sphere.center = (0, 0, 0)`, `arcSphere.sphere.radius = 5.91` (matches visible `Object_84` / `SpawnerMembraneMat` sphere surface), `arc = 2π` (`6.2831855`).
  - `VelocitySpherical`: `center = (0, 0, 0)`, `composition = 0` (`Overwrite`), `speedMode = 1` (`Random`), `DirectionBlend = 1` (purely radial outward normal to the sphere surface), `MinSpeed = 4`, `MaxSpeed = 11`.
  - `Gravity`: `(0, -9.81, 0)` in `Update`, plus terrain `CollisionShape` (`SDF`) triggering `TriggerEvent (OnCollide)`.
  - `Orient` (System 1 Output): `mode = 0` (`FaceCameraPlane`) to eliminate unwanted initial/velocity rotation.
- **System 2 (`GPUEvent` -> `Initialize` -> `Update` -> `Output`)**:
  - Spawns persistent terrain blood stains at `collisionEventPosition` / `collisionEventNormal` using `Assets/Shaders/BloodShaderGraph.shadergraph`.

### B. Scene Hierarchy & Pure-Graph Cleanup
- **`bloodVFX` GameObject**:
  - `localPosition = (0, 0, 0)` (world position `(-0.29, 17.43, 0.01)`), `localScale = (0.5, 0.5, 0.5)` (`lossyScale = (1, 1, 1)`).
  - Components: `Transform`, `VisualEffect`, `VFXRenderer` only (no MonoBehaviours).
- **Removed Editor Setup Script**:
  - Deleted `Assets/Scripts/Editor/BloodVFXSetup.cs` and `Assets/Scripts/Editor/BloodVFXSetup.cs.meta` after verifying no other scripts referenced it.
  - Reimported `Assets/Visual Effect Graph/bloodVFX.vfx` and saved `BossScene.unity` (`0` console errors).

---

## 4. Next Steps / Pending Work

- **Spawner Death Trigger**: `bloodVFX` currently plays on start/Play (`Loop = false`, single burst) because `CellularSpawner` death logic is not yet implemented. When spawner destruction is implemented later, trigger `bloodVFX.Play()` (or `SendEvent("OnPlay")`) on spawner death and disable `Play On Awake` / initial playback if desired.
