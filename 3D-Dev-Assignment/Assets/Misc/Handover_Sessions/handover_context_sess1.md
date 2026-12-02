# Bloody Hell - Development Context & Job Handover

This handover document summarizes the project vision, narrative context, technical stack, completed work, and clear guidelines for future AI prompting sessions.

---

## 1. Project Overview & Narrative Context

* **Project Title**: *Bloody Hell* (by Bloody Hell Studio)
* **Theme**: Educational & Cultural Promotion — **The Human Immune System**
* **Genre**: Fast-Paced First-Person Shooter (FPS)
* **Protagonist**: An elite **White Blood Cell (WBC)** equipped with biological weapons (enzymes, antibodies).
* **Supporting Characters**:
  * **Red Blood Cells (RBCs)**: Fragile civilian transporters that need protection.
  * **Platelets**: Repair crew sealing wounds and weaving fibrin scabs.
* **Core Narrative Arc**:
  * **Act 1: The Breach**: Bacteria flood a skin wound. The WBC rescues trapped RBCs. One rescued RBC carries an unnoticed **faint purple mark**.
  * **Act 2: Holding the Line**: The WBC defends platelet engineers weaving a protective scab against pathogen waves.
  * **Act 3: The Betrayal Within (Current Focus)**: Deep in the core blood vessels, the companion RBC with the purple mark mutates into a monstrous **viral-cancer hybrid Boss**. The player must eliminate their former ally to prevent systemic collapse.
* **Core Gameplay Mechanics & Feedback**:
  * *ATP Orbs*: Bursting pathogens drop glowing energy, temporarily boosting fire rate (positive reinforcement).
  * *Cellular Fatigue*: Low HP applies movement and attack debuffs (discouraging reckless hits).
  * *Civilian Survival Quota*: Losing too many RBCs results in mission defeat.

---

## 2. Technical Stack & Repository Setup

* **Engine**: Unity 6 (`6000.6.8f1`) using **Universal Render Pipeline (URP)**.
* **Workspace Path**: `D:\Degree Studies\Degree Y2S2\3D Game Dev\Github Repo\3D-Game-Development\3D-Dev-Assignment`
* **Key Scenes**:
  * [MainMenu.unity](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scenes/MainMenu.unity): Start menu and UI effects.
  * [GameScene.unity](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scenes/GameScene.unity): Act 1 & 2 levels (wound defense & scab repair).
  * [BossScene.unity](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/Scenes/BossScene.unity): Act 3 Boss arena.
* **Core 3D Models & Textures**:
  * `Assets/3DModel/Virus/`, `Assets/3DModel/redBloodCell/`, `Assets/3DModel/whitBloodCell/`
  * `Assets/Texture/RedBloodCellTexture.jpg` (Vascular organic surface)
  * `Assets/Texture/ViralPurpleTexture.png` (Extracted seamless purple viral texture)
  * `Assets/Texture/WhiteBloodCellTexture.png` (Immune microscopic surface)
  * `Assets/Proxima_Centauri/Textures/T_Proxima_PlasmaLatLong_4K.png` (Plasma fluid)

---

## 3. Current State of `BossScene`

* **Terrain Object**: `BossTerrain` placed at `(-125, 0, -125)` so that world origin `(0, 10, 0)` is the center of the arena floor.
* **Dimensions**: `250m × 50m × 250m` with `513 × 513` heightmap resolution.
* **Environmental Narrative Architecture**:
  1. **Ruptured Mutation Caldera `(0, 0)`**:
     * Torn outer rim rising to ~14m (radius 9m–16m).
     * Inner depression down to ~8m with a central emergence mound at `(0, 11.5, 0)` where the disguised RBC burst open into the virus boss.
  2. **Radial Infection Fissures**: 4 tendril trenches radiating along 45°, 135°, 225°, and 315° towards cover mounds.
  3. **Escort Path ("Trail of Deception")**: Running along the South axis from `(0, -70)` to `(0, -16)`.
  4. **Tactical Cover Mounds**: 4 large mounds at `(±36m, ±36m)` (+5.5m crest).
  5. **Mutated Blister Nodes**: 4 secondary cysts at `(0, ±32m)` and `(±32m, 0)`.
  6. **South Entrance Overlook Ledge**: At `(0, 14.5, -70)` where the player spawns and overlooks the chamber.
  7. **Perimeter Walls**: Towering vessel walls ramping to ~40m height from radius 78m to 108m+.
* **Terrain Texturing**:
  * Configured via [BossTerrainData.asset](file:///D:/Degree%20Studies/Degree%20Y2S2/3D%20Game%20Dev/Github%20Repo/3D-Game-Development/3D-Dev-Assignment/Assets/BossTerrainData.asset) using 4 blended `TerrainLayer` assets in `Assets/Materials/` (Vascular red bed, purple viral blight, white immune trail, and plasma center pool).

---

## 4. Immediate Roadmap & Next Priorities

1. **Player Integration**:
   * Spawn First-Person WBC Player Controller at `(0, 14.5, -70)` on the South ledge facing North (`0°` rotation).
   * Verify input bindings, camera rig, and character collider with the terrain.
2. **Boss Integration**:
   * Place the Virus/Mutant Boss prefab at `(0, 11.5, 0)` inside the central ruptured caldera.
   * Configure basic boss idle/aggro triggers or cinematic staging.
3. **Lighting & Ambience (No complex scripts)**:
   * Biological vascular atmosphere: adjust Directional Light and Ambient Sky to deep crimson/purple tones.
   * Enable URP Fog with reddish/purple tint to give deep-vessel claustrophobia.
4. **Decorative Props & Fibrin Props**:
   * Place background red blood cells, floating platelets, or fibrin fibers around the perimeter.

---

## 5. Ready-To-Use Prompt for Future Sessions

Copy and paste this prompt when starting a new session:

```text
I am continuing development on my Unity 6 project "Bloody Hell" (FPS game where you play as a White Blood Cell defending the body). 
We are working on "BossScene.unity" (Act 3: The Betrayal Within, where the companion Red Blood Cell carrying a faint purple mark mutates into the Virus/Cancer Boss).

The terrain in BossScene is already fully generated, contoured, and textured (250x50x250m, centered at (0, 10, 0), with a central ruptured mutation caldera at (0,0), 4 tactical cover mounds at (+-36, +-36), and a South player entrance ledge at (0, -70)). Detailed references are saved in boss_arena_terrain_guide.md and project_context_handover.txt.

Please inspect the current scene state and help me with the next step: [INSERT YOUR NEXT STEP HERE, e.g., Setting up the player spawn on the south ledge / Staging the boss in the center / Configuring atmospheric lighting and fog].
```
