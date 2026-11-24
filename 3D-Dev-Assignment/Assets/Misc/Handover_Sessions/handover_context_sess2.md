# Bloody Hell - Development Context & Job Handover (Session 2)

This handover document summarizes the architecture, design decisions, completed work, repository state, and next steps following Session 2 development on *Bloody Hell*.

---

## 1. Executive Summary & Narrative Context

* **Project Title**: *Bloody Hell* (by Bloody Hell Studio)
* **Target Engine**: Unity 6 (`6000.6.8f1`) using Universal Render Pipeline (URP)
* **Genre**: Fast-Paced First-Person Shooter (FPS)
* **Theme**: Educational & Cultural Promotion — **The Human Immune System**
* **Protagonist**: An elite **White Blood Cell (WBC)** equipped with biological armaments (enzymes, antibodies, macrophages).
* **Narrative Arc**:
  * **Act 1: The Breach**: Bacteria penetrate skin barrier; WBC rescues trapped RBC civilians. One rescued RBC bears a subtle purple mutation mark.
  * **Act 2: Holding the Line**: WBC defends Platelet engineers constructing fibrin scabs against waves of bacterial invaders.
  * **Act 3: The Betrayal Within**: Deep inside the primary vasculature, the companion RBC mutates into a monstrous viral-cancer hybrid Boss.
* **Core Gameplay Pillars**:
  * *ATP Burst Reinforcement*: Defeated pathogens drop ATP orbs, granting temporary fire rate boosts.
  * *Cellular Fatigue*: Low HP inflicts movement sluggishness and weapon handling penalties.
  * *Civilian Survival Quota*: Excessive RBC casualties trigger mission failure.

---

## 2. Session 2 Architecture Overhaul: Component Composition

In Session 2, development intentionally transitioned from monolithic scripting (`PlayerController` handling health, damage, movement, and combat all-in-one) to a decoupled **Component Composition (Composition over Inheritance)** architecture.

All core gameplay contracts reside under:
* `Assets/Scripts/Interface/`
* `Assets/Scripts/Game_Data/`

### 2.1 Entity Hierarchy & Composition Layout

```
                              +--------------------------+
                              |         IEntity          |
                              | - GetEntityComponent<T>()|
                              | - TryGetEntityComponent()|
                              +--------------------------+
                                           |
                                           v
                              +--------------------------+
                              |      ILivingEntity       |
                              |--------------------------|
                              | + Health:        IHealth |
                              | + StatusEffects: IStatus |
                              | + Movement:      IMove   |
                              +--------------------------+
                                /            |           \
                               /             |            \
            +--------------------+   +----------------+   +--------------------+
            |      IPlayer       |   |     IEnemy     |   |     ICivilian      |
            |--------------------|   |----------------|   |--------------------|
            | + Combat:  ICombat |   | + Targeting    |   | + Role             |
            | + ATP:     IATP    |   | + BossPhases   |   | + Infection        |
            | + Inter.:  IInter. |   | + DnaDropAmount|   | + CivilianSurvival |
            +--------------------+   +----------------+   +--------------------+
```

### 2.2 Complete Interface & Data Matrix

| File Path | Primary Interfaces / Types | Responsibility & Capabilities |
| :--- | :--- | :--- |
| [IEntity.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IEntity.cs) | `IEntity` | Root identity contract (`EntityId`, `Transform`, `GameObject`, `IsActive`), generic component lookup (`GetEntityComponent<T>`, `TryGetEntityComponent<T>`). |
| [ILivingEntity.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/ILivingEntity.cs) | `ILivingEntity` | Composes `IHealthComponent Health`, `IStatusEffectComponent StatusEffects`, and `IMovementComponent Movement`. Declares death lifecycle events (`OnDeath`). |
| [IPlayer.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IPlayer.cs) | `IPlayer` | Extends `ILivingEntity`. Composes `ICombatComponent Combat`, `IATPComponent ATP`, and `IInteractionComponent Interaction`. |
| [IEnemy.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IEnemy.cs) | `IEnemy`, `PathogenType` | Extends `ILivingEntity`. Composes `ITargetingComponent Targeting`, optional `IBossPhaseComponent BossPhases`, pathogen classification (`Bacteria`, `Virus`, `CancerHybrid`, `Parasite`), DNA resource yields. |
| [ICivilian.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/ICivilian.cs) | `ICivilian`, `CivilianRole` | Extends `ILivingEntity`. Composes `IInfectionComponent Infection`, handles civilian rescue states (`RedBloodCell`, `PlateletRepairCrew`). |
| [IHealthComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IHealthComponent.cs) | `IHealthComponent` | Current/Max health, shields, invulnerability window, damage calculation via `IDamageable`, healing logic via `IHealable`. |
| [IDamageable.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IDamageable.cs) | `IDamageable`, `IHealable` | Unified damage application with `DamageData`, lethal checks, heal application. |
| [DamageData.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Game_Data/DamageData.cs) | `DamageData`, `DamageType` | Damage payload: instigator, attacker, amount, hit point, surface normal, critical hit flag, and elemental/biological types (`Physical`, `EnzymeAcid`, `ViralToxin`, `ThermalScab`, `CellularNecrosis`). |
| [IStatusEffectComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IStatusEffectComponent.cs) | `IStatusEffectComponent`, `IStatusEffect`, `StatusEffectType` | Dynamic debuffs/buffs: `CellularFatigue` (slows on low HP), `ViralInfection`, `AcidBurn`, `SluggishFlow`, `AdrenalineRush`. |
| [IMovementComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IMovementComponent.cs) | `IMovementComponent` | FPS locomotion contract: `Move()`, `Sprint()`, `Jump()`, `Crouch()`, grounded detection, speed modifier stack. |
| [ICombatComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/ICombatComponent.cs) | `ICombatComponent` | Weapon loadout manager: `EquippedWeapon`, weapon switching, primary/secondary fire triggering, aiming down sights, reloading. |
| [IFirearm.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IFirearm.cs) | `IFirearm`, `FireMode`, `AmmoType`, `WeaponState` | Weapon state machine (`Idle`, `Firing`, `Reloading`, `Empty`), fire rates, recoil, spread, ammo types (`EnzymeDart`, `AntibodyBurst`, `MacrophageSlug`, `FibrinSpray`). |
| [IProjectile.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IProjectile.cs) | `IProjectile` | Velocity, ballistic drop, penetration/piercing count, biological splatter effects. |
| [IATPComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IATPComponent.cs) | `IATPComponent` | Biological energy resource: capacity, burn rate, burst fire-rate multiplier, overload trigger. |
| [ITargetingComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/ITargetingComponent.cs) | `ITargetingComponent` | Enemy AI sensory contract: field of view, acquisition range, aggro target tracking, lost target timeout. |
| [IBossPhaseComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IBossPhaseComponent.cs) | `IBossPhaseComponent` | Act 3 Boss state management: phase indexing (Phase 1 RBC Masked -> Phase 2 Ruptured Caldera -> Phase 3 Enraged Hybrid), phase transition events, invulnerability phases. |
| [IInfectionComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IInfectionComponent.cs) | `IInfectionComponent` | Mutation tracking: infection percentage, progression rate, mutation threshold trigger (used for companion RBC betrayal). |
| [IInteractionComponent.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IInteractionComponent.cs) | `IInteractionComponent` | Player interaction raycast, focus targeting, interaction hold/press prompts. |
| [IInteractable.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/IInteractable.cs) | `IInteractable` | World interaction target (scab repair stations, trapped RBC civilians, bio-terminals). |
| [ICollectable.cs](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scripts/Interface/ICollectable.cs) | `ICollectable`, `CollectableType` | Dropped rewards: DNA resource (for upgrades), ATP orbs (for speed/fire boosts), health enzymes. |

---

## 3. Implementation Blueprint for Concrete Components

When creating concrete implementations, developers should adhere to this composition pattern:

```csharp
using UnityEngine;
using BloodyHell.Interface;

[RequireComponent(typeof(HealthComponent), typeof(MovementComponent))]
public class PlayerEntity : MonoBehaviour, IPlayer
{
    public string EntityId { get; private set; }
    public bool IsActive => gameObject.activeInHierarchy;
    public Transform Transform => transform;
    public GameObject GameObject => gameObject;

    // Component references hooked cleanly
    public IHealthComponent Health { get; private set; }
    public IStatusEffectComponent StatusEffects { get; private set; }
    public IMovementComponent Movement { get; private set; }
    public ICombatComponent Combat { get; private set; }
    public IATPComponent ATP { get; private set; }
    public IInteractionComponent Interaction { get; private set; }

    public event System.Action<ILivingEntity> OnDeath;

    private void Awake()
    {
        EntityId = $"Player_{GetInstanceID()}";
        Health = GetComponent<IHealthComponent>();
        StatusEffects = GetComponent<IStatusEffectComponent>();
        Movement = GetComponent<IMovementComponent>();
        Combat = GetComponent<ICombatComponent>();
        ATP = GetComponent<IATPComponent>();
        Interaction = GetComponent<IInteractionComponent>();

        if (Health != null)
            Health.OnDeath += () => OnDeath?.Invoke(this);
    }

    public TComponent GetEntityComponent<TComponent>() where TComponent : class
        => GetComponent<TComponent>();

    public bool TryGetEntityComponent<TComponent>(out TComponent component) where TComponent : class
        => TryGetComponent(out component);
}
```

---

## 4. Current Repository & Scene Status

* **Current Branch**: `manhin` (synced with `origin/manhin`)
* **Latest Landmark Commit**: `5bb586f` — *"Initialization & Creation of base interface for game objects"*
* **Compilation Status**: All 20 interface and data files compiled in Unity 6 with **0 errors**.
* **Staged / Untracked Assets**:
  * `Assets/3DModel/bloodsacCrawler/` & `Assets/Prefab/character/BloodsacCrawler_Stylized.prefab` (crawler pathogen model & prefab)
  * `Assets/Animator/BloodSacCrawlerAnimator.controller`
  * `Assets/Texture/BloodsacCrawler/` & `Assets/Texture/Sci_Fi_Essential_Pack/`
  * `Assets/Scenes/BossScene.unity` (Terrain and lighting stage intact)

---

## 5. Immediate Next Steps & Development Roadmap

1. **Concrete Component Implementation**:
   * Implement `HealthComponent.cs` implementing `IHealthComponent` and `IDamageable`.
   * Implement `StatusEffectComponent.cs` implementing `IStatusEffectComponent` (supporting Cellular Fatigue).
   * Implement `MovementComponent.cs` or adapt StarterAssets FirstPersonController to satisfy `IMovementComponent`.
2. **Player Entity Assembly**:
   * Create `PlayerEntity.cs` on the Player Capsule prefab at South Ledge `(0, 14.5, -70)` in [BossScene.unity](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scenes/BossScene.unity).
3. **Enemy AI & Pathogen Hookup**:
   * Implement `EnemyEntity.cs` using `BloodsacCrawler_Stylized.prefab` with `ITargetingComponent`.
   * Hook up DNA dropping upon lethal damage (`DamageData`).
4. **Boss Staging & Phase State Machine**:
   * Hook `BossPhaseComponent.cs` to the mutated RBC boss at Caldera center `(0, 11.5, 0)`.

---

## 6. Ready-to-Use Prompt for Next Session

Copy and paste this prompt when resuming work:

```text
I am continuing development on my Unity 6 project "Bloody Hell" (Fast-paced FPS where an elite White Blood Cell fights pathogens inside the human body).

We are working on the 'manhin' branch. In Session 2, we established the full decoupled Component Composition architecture in 'Assets/Scripts/Interface/' (IEntity, ILivingEntity, IPlayer, IEnemy, ICivilian, IHealthComponent, ICombatComponent, IMovementComponent, IFirearm, DamageData, etc.) and compiled cleanly with 0 errors. Detailed notes are saved in Assets/Misc/Handover_Sessions/handover_context_sess2.md.

Please inspect the existing codebase and help me with the next step: [INSERT YOUR NEXT STEP HERE, e.g.:
- Creating the concrete HealthComponent and StatusEffectComponent scripts
- Refactoring the PlayerController to implement IPlayer and IMovementComponent
- Hooking up the BloodsacCrawler enemy prefab with EnemyEntity and AI targeting
- Staging the Boss phase transitions in BossScene.unity].
```
