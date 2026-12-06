# Boss AI and Combat Moveset Plan

**Status:** Checkpoints 1–4 accepted; checkpoint 5 implemented and awaiting user phase/death playtest  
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
- [ ] **5. Health phases and defeat:** implemented one-time tells at 55% and 10%, and stop navigation/play dying at 0 HP. Self-check confirmed both thresholds and defeat interruption. User playtest is still needed; high-priority tells and death use short direct crossfades that do not wait on state exit time.
- [ ] **6. Closeout:** after feedback fixes, update this checklist and create the next numbered session handover with implementation, self-checks, user playtest feedback, and remaining work.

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
Keep the existing health UI `plan.md` and handovers 1–5 unchanged. Update this boss plan at each checkpoint. Create the next numbered handover only at checkpoint 6, after user playtest feedback and fixes.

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
- Updated `BossCombatAI` to subscribe to health changes and death. At 55% and 10%, the weakened tell interrupts an attack, pauses pursuit, plays once per threshold, then returns to locomotion and resumes pursuit. If one hit crosses both thresholds, the 10% tell takes priority. At 0 HP, active action coroutines are stopped, pursuit remains paused, and the dying animation takes priority.
- High-priority health tells and death call `Animator.CrossFadeInFixedTime` directly with a 0.05 s priority crossfade. They do not wait for the current state's exit time. Regular attacks retain the 0.2 s crossfade.
- Self-check passed in Play Mode: damage from 100 to exactly 55 HP entered `bossWeakenedAnim` and paused the agent; damage to 10 HP entered the tell again; a further hit to 9 HP advanced the clip instead of restarting it. Calling `HealthComponent.Kill()` set health to dead, transitioned to `bossDyingAnim`, and left the NavMeshAgent stopped. The scene was not dirty after the asset and script changes.
- User playtest: lower boss HP across 55%, then 10%, and confirm the tell can interrupt each active move and pursuit resumes after it. Defeat the boss during an attack and verify dying starts promptly, navigation stays stopped, and no later attack or movement resumes.
- Remaining limitation: actual user playtest of phase tells, attack interruption feel, and defeat is pending. Boss attacks still do not damage the player by design.
