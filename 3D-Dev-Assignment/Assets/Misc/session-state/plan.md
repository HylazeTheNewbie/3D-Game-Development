# Universal Health UI Plan

## Problem and proposed approach

Create reusable health UI using the Crimson Dread UI Kit visuals, with prefab layouts for a player HUD, always-visible NPC overhead bars, and a top-center boss/spawner bar stack. Use a hybrid health architecture: existing player/enemy scripts remain untouched and are observed through adapters, while new actors use a concrete `IHealthComponent` and a shared read-only display contract.

This phase creates the contracts, component, adapters, and reusable UI prefabs, but does not attach or wire them into scenes, actor prefabs, the player, boss, NPCs, or spawner. Health reaching zero raises events; actor-specific death handling remains outside `HealthComponent`.

After implementation, record the agreed plan and what was actually implemented in a handover document under `Assets\Misc` (preferably `Assets\Misc\Handover_Sessions`). The current planning artifact remains `session-state\plan.md`. No repository files have been changed as part of this planning task.

## Findings from the current project

- `IHealthComponent` already defines `OnHealthChanged`, damage/heal contracts, max-health updates, and kill behavior. It extends `IDamageable` and `IHealable`.
- `ILivingEntity` exposes an `IHealthComponent Health` property. `IPlayer`, `IEnemy`, and `ICivilian` extend `ILivingEntity`; `IBossEnemy` extends `IEnemy`.
- These are currently contracts only: there is no concrete `IHealthComponent` implementation found.
- `PlayerStateScript` owns player health, exposes `CurrentHealth`, `maxHealth`, and `OnHealthChanged`, and directly updates a serialized `Image`. It is wired to the player health image in `GameScene` and should remain unchanged.
- `EnemyScript` owns enemy health, exposes `CurrentHealth` and `maxHealth`, but has no health-change event. Its `OnHit` method changes health and triggers death behavior. It should remain unchanged.
- `BossScene` currently has a `CellularSpawner` and boss object, but no dedicated health component or health bar connected to either.
- Crimson Dread provides `png/bar_frame.png` and `png/bar_fill_health.png`, plus a precomposed 75% sample. They are image assets, not a Unity UI prefab or health logic. Their Unity import settings currently treat them as textures rather than UI sprites.

## Feasible implementation choices

### Option A — Full migration to a shared `IHealthComponent`

Implement a central health component and change `PlayerStateScript` and `EnemyScript` to delegate all health state to it.

- **Advantages:** One authoritative implementation and consistent events/behavior.
- **Disadvantages:** Requires modifying existing scripts, which the user explicitly wants to avoid. It may also cause gameplay regressions while replacing existing logic.
- **Assessment:** Not recommended for this task.

### Option B — Shared health component plus read-only adapters for legacy actors (recommended)

Implement a concrete `IHealthComponent` for new health-bearing actors (including future boss/spawner use), and a small read-only `IHealthDisplaySource` contract used by the view. The new component owns health state for actors that adopt it; separate adapters expose legacy player/enemy health without taking over that state or damage logic.

- For `PlayerStateScript`, an adapter can forward its existing health-changed event and provide initial current/max values.
- For `EnemyScript`, an adapter can read the exposed current/max values and detect changes by polling because that script has no change event. Keep this compatibility behavior in the adapter, not the view.
- The view reads an initial value and then listens for notifications. Existing player/enemy scripts remain unchanged.
- `HealthComponent` raises its health/death events at zero; it does not disable or destroy the actor. The actor owns its death response.
- **Advantages:** Respects script ownership, supports a reusable view and new actors, and avoids making the bar responsible for damage or health rules.
- **Disadvantages:** Enemy compatibility requires polling until its health script can expose an event in a later, authorized change.
- **Assessment:** Best fit for the stated constraints.

### Option C — Bind the UI directly to each existing script

Create separate bar presenters for `PlayerStateScript`, `EnemyScript`, and the new health component.

- **Advantages:** Fewest interface changes up front.
- **Disadvantages:** Duplicates binding logic, couples the UI to gameplay classes, and becomes harder to extend to civilians and future NPCs.
- **Assessment:** Fast but less maintainable than Option B.

## Recommended architecture details

1. **Read-only display contract:** Add `IHealthDisplaySource` for current/max health and health-change notifications. Keep observation separate from damage/healing APIs so a bar cannot mutate actor health.
2. **New health owner:** Add a concrete `HealthComponent` implementing `IHealthComponent` and the display contract. It owns initialized current/max health, damage, healing, max-health updates, and life-state/events for actors that use it. On reaching zero, it raises events only; actor-specific death behavior remains with the actor. It is not attached to any scene object in this phase.
3. **Legacy bridges:** Add `PlayerHealthAdapter` and `EnemyHealthAdapter`; do not modify any line in `PlayerStateScript` or `EnemyScript`. The player adapter forwards the existing event and values. The enemy adapter polls current/max values and only notifies when they change.
4. **Reusable view:** Add `HealthBarView` bound to `IHealthDisplaySource`. It initializes the displayed value immediately, clamps the fill ratio, manages event subscriptions safely, and is unaware of concrete actor classes.
5. **Crimson Dread asset/prefab setup:** Configure `bar_frame.png` and `bar_fill_health.png` as UI sprites, then assemble reusable frame/fill UI. Create prefab variants/configurations for:
   - Player HUD in screen space.
   - Always-visible NPC overhead bars in world space, billboarded toward the camera.
   - Boss and CellularSpawner bars in a screen-space top-center stack with a slight downward offset and enough spacing to avoid overlap.
6. **Explicitly deferred:** Do not attach components/adapters/UI to player or actor prefabs, and do not wire any scenes or objects. This includes BossScene's boss and CellularSpawner; deployment is a later task.
7. **Verification:** Validate compilation, sprite import/view layout, full/partial/zero fill, health/death event behavior, adapter initial values and updates, enemy polling behavior, camera-facing NPC layout, and boss/spawner stacking. Confirm the legacy player/enemy scripts are unchanged and no scene wiring occurred.
8. **Handover record:** After implementation, write a concise record of the approved plan, new assets/components, validation performed, and deferred wiring under `Assets\\Misc\\Handover_Sessions`.

## Decisions confirmed

- Include player and NPC UI, plus the CellularSpawner; do not extend the UI system to buildings.
- Player health uses a HUD; ordinary NPC bars are always visible overhead and billboard toward the camera.
- Boss and CellularSpawner bars appear near top-center with a slight downward offset and are arranged as a stack.
- Keep existing player and enemy health scripts unchanged; use adapters for presentation.
- New actors use the concrete `HealthComponent` implementing `IHealthComponent` and `IHealthDisplaySource`.
- At zero health, `HealthComponent` raises events only; actor-level code owns death handling.
- This implementation phase has no scene or actor-prefab wiring. It creates reusable scripts and UI prefab variants only.
- After implementation, put a handover summary under the project's `Assets/Misc/Handover_Sessions` folder.

## Implementation todos

1. Define `IHealthDisplaySource` and implement a new `HealthComponent` with damage/healing/max-health support and event-only death notification.
2. Add `PlayerHealthAdapter` and polling `EnemyHealthAdapter` without changing legacy health scripts.
3. Configure Crimson Dread frame/fill images as UI sprites and create `HealthBarView` plus player HUD, NPC overhead, and boss/spawner top-center prefab variants.
4. Validate behavior/layout, confirm legacy scripts and scenes remain unchanged, and write the implementation/handover record under `Assets/Misc/Handover_Sessions`.

Scene/prefab attachment and gameplay integration are deliberately deferred to a later task.

## Current request: create a health UI context and session handover

Create a context handover focused on health UI planning and the current planning-only state, under `3D-Dev-Assignment\Assets\Misc\Handover_Sessions`. Use the existing handover format and preserve all previous handovers. Do not include unrelated boss-animation or VFX session details.

The document should give the next session enough project context to continue planning or implement later, without suggesting implementation currently exists. Record the original discovery (legacy health ownership, Crimson Dread assets, relevant interfaces), the user's approved hybrid architecture and display/layout decisions, the implementation scope that was planned and explicitly deferred, and the current state after restoration: implementation artifacts were removed, sprite importer metadata restored, earlier handovers preserved, and no scenes or legacy scripts changed. Make clear implementation should only resume when requested.

### Handover preparation steps

1. Create a session handover Markdown file, using the next session number and the established heading/section conventions, plus its Unity `.meta` file.
2. Summarize health-specific background, confirmed decisions, planned architecture and UI variants, deferred scene/prefab wiring, and the planning-only/restored status.
3. Verify the handover is in the requested folder and contains no claims that removed implementation assets are present.

Repository files remain unchanged until the user explicitly asks to start implementation of this plan.
