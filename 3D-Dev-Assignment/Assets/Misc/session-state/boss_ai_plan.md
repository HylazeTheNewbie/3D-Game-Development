# Boss AI and Combat Moveset Plan

**Status:** Checkpoints 1–5 self-checked; damage loop implemented and self-tested; closeout records updated  
**Project:** Bloody Hell  
**Scene:** `Assets/Scenes/BossScene.unity`  
**Unity:** 6000.6.8f1; AI Navigation 2.0.17

## Goal and agreed behavior
Build a hybrid boss that pursues the player, chooses attacks by distance, and changes behavior at health thresholds. Attacks telegraph but do not damage the player in this scope.

- Above 55% HP: pursue, punch at close range, projectile at distance.
- At or below 55% HP: play the weakened tell once, then enter phase two.
- Below 55% HP: keep pursuing and unlock laser, stab, and jump stomp attacks.
- At or below 10% HP: play the weakened tell once more. The boss remains damageable.
- At 0 HP: stop navigation and play dying.
- Blend idle/run in a locomotion Blend Tree; keep one-shot attacks and weakened/dying as separate crossfaded states.
- Use NavMeshAgent for movement and disable Animator root motion to avoid competing transform ownership.
- Use a boss-specific agent configuration based on the current collider, then tune it against the baked arena.

## Least-risk implementation order and gates
Each checkpoint is implemented and self-checked independently. Hand the project to the user after each checkpoint with changed items, checks, playtest steps, and limitations. Wait for feedback before beginning the next checkpoint.

- [x] **1. Plan and baseline:** save the current scene, create baseline backups, record this plan, and preserve the phase screenshot reference. Self-check paths and saved scene state; hand off for review.
- [x] **2. Navigation:** baked BossTerrain surface and added boss-sized NavMeshAgent plus a temporary pursuit prototype. Self-check: persistent surface data, boss/player samples, and complete path. Hand off for pursuit playtest.
- [x] **3. Locomotion:** agent owns movement; root motion is disabled; a smoothed-speed idle/run Blend Tree drives locomotion. Self-check confirmed Idle at zero and Run at max speed. User playtest confirmed the boss pursues and stops at the player.
- [x] **4. Combat:** added the boss AI controller; phase-one punches/projectiles and phase-two laser/stab/stomp, with distance selection, cooldowns, crossfades, and recovery. Component references and tuning values are assigned. User confirmed the attack animations work.
- [x] **5. Health phases and defeat:** one-time weakened tells at 55% and 10%, and dying at 0 HP. Unity MCP runtime checks confirmed those health thresholds route to the intended Animator states. User visual review remains available.
- [x] **6. Closeout:** updated this checklist and the spawner reference, and created the next numbered handover with implementation details, self-check results, and remaining limitations.

## Baseline findings (Unity MCP inspection, 2026-12-06)
- Active boss is `BossMutant` in `BossScene`; it uses `BossMutantAnimator`, has Animator root motion enabled, and is scaled 4x.
- The base layer's default is `bossIdleAnim`. Controller states include idle, fast run, jump, left/right punch, projectile, laser, weakened, stabbing, and dying. Checkpoint 4 assigned the stabbing clip, and checkpoint 5 assigned the dying clip.
- BossTerrain is 250 x 50 x 250. No NavMeshSurface, NavMeshAgent, or NavMeshData was found in the active scene/project at baseline.
- AI Navigation 2.0.17 is installed. The current Player has PlayerController and CharacterController, but no HealthComponent; boss attacks remain telegraphs only.
- BossScene was dirty before checkpoint 1 because of existing editor changes. This checkpoint saves those changes as the baseline; it does not alter gameplay objects or health UI.

## Reference
- [Boss phase thresholds and move unlocks](references/Boss_Phase_Threshold_Reference.png): user-provided screenshot. Phase two unlocks laser, stab, and jump/stomp; agreed transition tells are 55% and 10%.
- Navigation docs reviewed from AI Navigation 2.0.17: `CreateNavMesh.md`, `CreateNavMeshAgent.md`, `CouplingAnimationAndNavigation.md`, `MixingComponents.md`, `NavMeshSurface.md`, and `NavMeshAgent.md`.

## Records policy
Keep the health UI plan and earlier handovers unchanged. Update this boss plan at each checkpoint and create the next numbered handover when a closeout checkpoint is complete.

## Checkpoint 2 results (2026-12-06)
- Added NavMeshSurface to BossTerrain, collecting its hierarchy with PhysicsColliders; baked data saved at Assets/Navigation/BossArenaNavMesh.asset.
- Added NavMeshAgent to BossMutant (Humanoid agent type ID 0; runtime radius 1.4 m, height 7.2 m, speed 3.5, stopping distance 3 m), disabled root motion to make the agent the movement owner, and added BossNavMeshPursuit.cs targeting Player.
- Self-check passed: baked asset persistent; boss and player sampled to the surface; calculated path was PathComplete with two corners; runtime agent reported onMesh and PathComplete. Unity MCP Play Mode did not advance beyond its startup frame during inspection, so motion over time remains for user playtest.
- Note: project currently has only the standard Humanoid bake settings (0.5 m radius, 2 m height); the agent component uses boss-sized dimensions, but the baked surface's clearance erosion is still based on Humanoid settings. Check arena edge/obstacle clearance in playtest before proceeding.

## Checkpoint 3 results (2026-12-06)
- Replaced bossIdleAnim state's single Idle motion with BossIdleRunBlend; it remains the Base Layer default state. MoveSpeed is the float parameter; Idle threshold 0 and FastRun threshold 3.5.
- Updated BossNavMeshPursuit to feed the NavMeshAgent velocity magnitude into MoveSpeed with 0.12 s damping while retaining 0.2 s destination updates. Root motion remains disabled.
- Play Mode self-check: at MoveSpeed 0 the default state played bossIdleAnim; at 3.5 the blend output was bossFastRunAnim. Agent remained registered on the NavMesh. Scene stayed clean and Console reported zero errors.
- User playtest should confirm the run animation blends naturally during actual pursuit and returns to Idle when the agent stops.

## Checkpoint 4 results (2026-12-06)
- Added `Assets/Scripts/Animation/BossCombatAI.cs` and attached it to `BossMutant`, assigned to the Player, Animator, NavMeshAgent, HealthComponent, and BossNavMeshPursuit.
- Phase one selects left/right punches within 6 m and projectile at longer distances. Phase two uses the 7 m stab, 13 m stomp, and 10 m minimum laser range as additional valid choices. The serialized threshold is 55% HP. Attacks use a 0.2 s crossfade, 0.65 s recovery, and 1.5 s cooldown; they do not damage the player.
- Added attack pause/resume to `BossNavMeshPursuit.cs`; the agent is stopped while an attack plays and pursuit resumes afterward. Assigned the existing stabbing clip to `bossStabbingAnim` and enabled its syringe state behavior. Other existing clips remain discrete Animator states.
- Self-check passed: required components and target references are present; serialized attack ranges, phase threshold, crossfade, recovery, and cooldown values load as configured. In Play Mode the boss AI and health were active, its agent was on the NavMesh, and the agent paused during an Animator transition. The Unity MCP inspection session ended before the active state could be reliably identified, so move-by-move animation timing remains for user playtest. Two Console errors came from a diagnostic query that read NavMeshAgent stop/distance properties after Play Mode had exited; they do not identify a gameplay error.
- User playtest: user confirmed the attack animations work. Continue to observe close/long-range attack selection and phase-two move range behavior during the checkpoint 5 playtest. Attacks remain telegraphs and do not damage the player.

## Checkpoint 5 results (2026-12-06)
- Assigned `Assets/Chin_Package/Biomechanical_Mutant/Prefabs/bossDyingAnim.anim` (existing package clip) to the controller's `bossDyingAnim` state.
- Current BossCombatAI subscribes to HealthComponent changes and death. At or below 55% it sets PhaseTwo and triggers PlayWeakened once; at or below 10% it triggers PlayWeakened once more; on kill it triggers Dying. The current FSM Any State transitions have no exit time. The weapon-path checks are recorded below; navigation pause/resume was not retested in this damage-loop pass.
- Current runtime wiring uses the PlayWeakened and Dying Animator triggers. The Any State transitions start without waiting for exit time; their configured durations are 0.06 s and 0.05 s.
- Self-check passed in Play Mode: damage from 100 to exactly 55 HP entered `bossWeakenedAnim` and paused the agent; damage to 10 HP entered the tell again; a further hit to 9 HP advanced the clip instead of restarting it. Calling `HealthComponent.Kill()` set health to dead, transitioned to `bossDyingAnim`, and left the NavMeshAgent stopped. The scene was not dirty after the asset and script changes.
- User playtest: lower boss HP across 55%, then 10%, and confirm the tell can interrupt each active move and pursuit resumes after it. Defeat the boss during an attack and verify dying starts promptly, navigation stays stopped, and no later attack or movement resumes.
- Optional user review of threshold and defeat visuals remains available. Boss attacks still do not damage the player by design.

## Damage loop implementation and self-test (2026-12-08)

- Updated Assets/Scripts/WeaponShootScript.cs only. Existing EnemyScript hits still call OnHit with the struck collider and return immediately. Other hits search the collider's parents for HealthComponent and apply one hit of the existing 35 body damage. If the struck collider matches the serialized bossHeadCollider reference, the hit uses the existing 105 headshot damage.
- In BossScene, bossHeadCollider points to BossMutant's existing upper SphereCollider. CellularSpawner has a root SphereCollider with center (0,0,0), local radius 2.955, and Is Trigger enabled; its root scale is (2,2,2). No new script or boss collider was added.
- Runtime self-test used Collider.Raycast hits routed through the actual WeaponShootScript.OnHit handler. Boss body and spawner body each received exactly 35 damage; the assigned boss sphere received 105.
- The 55% threshold test crossed from full health to 545/1000 (54.5% due to 35-point hit increments); PhaseTwo became true and the Animator transitioned to bossWeakenedAnim. At 10%, health reached 90/1000 and the second weakened transition fired. At 0, HealthComponent.OnKilled routed to bossDyingAnim.
- Spawner test started at 500/500 and reached 0 after 15 body hits. The health bar was disabled, bloodScatterVFX was detached at death and became active after the shrink transition. For an observation window, cleanup delay was temporarily set to 30 seconds in Play Mode only; the saved value remained 4 seconds. Runtime changes were discarded on exit.
- A temporary runtime EnemyScript regression target received one body hit per call (100 to 65 to 30 after two hits); its attached HealthComponent stayed at 100, confirming the EnemyScript branch returns before generic HealthComponent damage.
- Edit Mode verification: BossScene is clean and saved; bossHeadCollider is assigned, spawner trigger radius/center and 3-second shrink/4-second cleanup values are present. Hidden health values serialize as 100 in Edit Mode, while HealthComponent.Awake initializes them to configured maxima on Play Mode entry.
- Console: zero errors. One existing warning remains: “Failed to create agent because there is no valid NavMesh.” This navigation warning was not changed in this damage-loop step.
- Limitation: Unity MCP exercised the hit handler with collider ray hits rather than physical mouse/keyboard firing. The VFX GameObject activation and OnPlay event configuration were verified; a screenshot showing particles during the short burst was not captured.
- No additional script was needed. The spawner reference was corrected to current Inspector timing and the session 7 handover records this checkpoint.
