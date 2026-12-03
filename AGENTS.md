# Defend the North Pole — project handoff

Updated: 2026-12-03. This records the work completed in the original development chat and guidance for continuing it. The project inventory and settings were checked when this file was written. Test results below are from the earlier implementation runs, not a fresh gameplay test on this date.

## Project intent and working agreement

- Project: **Defend the North Pole** (DtNP), at `P:\git\DtNP`.
- Intended game: a Christmas-themed, Command & Conquer style game about Santa defending the North Pole.
- Current implementation: a third-person, walkable combat and base-building prototype. Full RTS controls and systems have not been implemented.
- Art direction: stylised cartoon / low poly. Santa was refined after feedback that the first mesh was too crude.
- Keep the snowman character and original scenes available for later use.
- The user supplied a Santa character sheet and imported the animation packs through their Unity account.
- Prefer completing concrete changes and verification without repeated confirmation for already-authorised work. Respect actual filesystem permissions; this repository is outside the original chat's default writable workspace.
- Do not treat this handoff as permission to publish, communicate externally, or make unrelated changes.

## Documentation maintenance (required)

- Keep this file current as part of every change affecting behaviour, controls, assets, dependencies, verification steps or known limitations. Update the relevant existing sections, remove superseded claims, and update the date; do not merely append conflicting history.
- Keep root `Instructions.md` current in the same change whenever player controls, UI labels, scene startup, construction prerequisites/times/limits or other player-visible behaviour changes. It is the complete player guide; check actual scripts and gameplay rather than copying old handoff claims.
- Keep `Assets/BaseBuilding/How to play.txt` consistent with the construction guide when those rules change.
- Clearly distinguish fresh verification from historical results and untested changes. Document limitations honestly; do not report planned features or source-only edits as verified gameplay.

## Expanded landscape (2026-12-03)

- `Assets/Scripts/NorthPoleLandscape.cs` creates a 440 x 440 unit mesh snowfield at scene load, eight times the original 55-unit width and depth (64 times its area). It replaces the runtime ground and original boundaries without overwriting scene assets.
- A level central area of radius 32 keeps existing Santa/target spawns, all three forts, doors and elf routes at their original elevations. A smooth 40-unit transition leads into broad low hills and dips, with at most 4.5 units of elevation above/below zero.
- The new field has a matching MeshCollider, expanded perimeter colliders and deterministic outer pines reusing the existing art. Character movement/input and base-site coordinates stay unchanged.
- This environment appears on entering Play in scenes containing the original `Snowfield`; edit-time scenes retain the original field. Restart Play to recreate it after code changes. Do not rerun the older scene generators to install it.
- Include terrain size, maximum triangle slope, ground raycasts, boundary blocking and CharacterController traversal when verifying landscape changes. Keep the construction area level unless building placement and elf travel are updated together.
- Fresh verification on 2026-12-03: Unity 6000.6.8f1 compiled and ran `SantaExploration` in `C:\Users\Keith\Documents\Codex\2026-12-03\wor\work\DtNP-verify`. `LandscapeChecks` passed: 440 x 440 bounds, 48,841 vertices, maximum triangle slope 8.38 degrees, elevations -4.47 to +4.39, 680 added pines, ground-raycast coverage, all three fort footprints flat, 14 spawned targets, four 30-unit CharacterController ground traversals and four perimeter blocking checks. Source hashes matched the deployed script. The traversal checks isolated ground movement from tree collisions. This was a headless run; visual appearance and the full construction chain were not retested. The scratch Editor also reported the previously recorded Unity Search indexing exception; the checks still completed with exit code 0.

## Unity setup

- Unity Editor: **6000.6.8f1**, marketed as Unity 6.6.
- Installed executable used during development: `C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe`.
- The project was initially created using the Built-in Render Pipeline. After the deprecation warning, it was migrated to **Universal Render Pipeline** and its materials were converted.
- Current package declarations include `com.unity.render-pipelines.universal` **17.6.0** and `com.unity.ugui` **2.6.0**.
- URP assets are in `Assets/Settings`, including `PC_RPAsset.asset`.
- Controls currently use `UnityEngine.Input` / the legacy input API. Do not silently switch input backends.
- A Unity `.gitignore` was added for generated directories and IDE files. No Git commit, remote setup, or repository history is claimed by this handoff.

## Scenes and how to try the prototype

| Scene | Purpose |
| --- | --- |
| `Assets/Scenes/NorthPole.unity` | Original snowy forest and tree showcase, with an orthographic RTS-style camera. |
| `Assets/Scenes/SnowmanExploration.unity` | Preserved playable snowman scene. |
| `Assets/Scenes/SantaExploration.unity` | Santa exploration/combat scene. Runtime base building also works here. |
| `Assets/Scenes/NorthPoleBaseBuilding.unity` | Separate starter scene for the Santa/base-building prototype. |

Open `SantaExploration` or `NorthPoleBaseBuilding`, allow imports/compilation to finish, then press Play. Many gameplay objects are created at runtime and will not all appear in the edit-time Hierarchy.

**Build-settings discrepancy:** at handoff time, `ProjectSettings/EditorBuildSettings.asset` still enables only `SnowmanExploration.unity`. The previous feature deployment preserved the main project's build settings. For a standalone build of the newer prototype, deliberately select the intended Santa/base-building scene first; do not assume the current build list already uses it.

After script or runtime-spawning changes, stop and restart Play mode to recreate gameplay objects cleanly.

## Controls and interaction priorities

| Input | Behaviour |
| --- | --- |
| WASD / arrow keys | Camera-relative movement; Santa's body and head face movement. |
| Left Shift | Run. |
| Space | Jump/hop. |
| Q / E | Orbit the follow camera. |
| Mouse wheel | Camera zoom. |
| Left mouse button | Aim and fire the bazooka. |
| Right mouse button | Aim without firing. |
| F near an amber base flag | Select that base site. |
| Construction panel | Order igloos, walls and cannon upgrades; numbered buttons select an igloo to upgrade. |

Movement has priority over mouse-controlled body rotation. When stationary, aiming can rotate Santa into his shoulder-firing stance. Moving without aiming keeps his head facing travel. Clicking the construction panel must not fire the bazooka. F was chosen for building interaction to avoid the existing E camera control.

## Trees and environment

- Created a reusable snow-covered pine prefab: `Assets/Prefabs/SnowPine.prefab`.
- Initial tree used a faceted trunk, layered seven-sided foliage and separate snow caps, with materials/meshes in `Assets/Art`.
- Original forest generation used varied tree sizes/rotations, a central showcase pine, a snowfield, winter sun, ambient lighting and fog.
- Collision was expanded after Santa could walk through branches: `NorthPoleCombat.ImproveTree` adds three stepped foliage box colliders in addition to the trunk capsule.
- Base building disables whole nearby pine objects, including their branch colliders, to provide construction clearings.

## Snowman and combat targets

- `Assets/Prefabs/SnowmanPlayer.prefab` preserves the original cartoon snowman: rounded snow body/head, coal eyes/buttons/smile, carrot nose, twig arms, scarf and top hat.
- `SnowmanPlayer.cs` implements its original movement; `SnowmanFollowCamera.cs` is also reused by Santa.
- `NorthPoleCombat` creates **14 snowman targets** when a Santa scene starts.
- Target clones have player movement disabled, a physical capsule collider and `SnowmanTarget` health logic.
- World-positioned health bars are drawn above targets.
- Default health is 100. Rockets deal 40 damage, so three successful direct hits defeat a target.
- Targets are currently stationary practice enemies, not an attacking enemy AI or wave system.

## Santa model, rig and animation history

- Built a simplified 3D Santa inspired by the supplied character sheet, rather than an exact sculpted reproduction.
- Original model included a red suit, beard, nose, eyes, hat, fur trim, belt/buckle, boots and backpack, plus a decorative launcher.
- Started with a custom skinned rig and authored Idle/Walk/Run/Jump clips.
- After the user imported **Human Basic Motions FREE**, upgraded the skeleton to a valid Unity Humanoid avatar, with 17 mapped bones including the required arm/leg chains.
- Connected imported male idle, forward walk, forward run and jump clips via a locomotion blend tree and airborne state.
- Keep `applyRootMotion` off: `CharacterController` drives movement.
- Added Unity UI after the imported pack's demo script failed to compile because `UnityEngine.UI`, `Button` and `Text` were unavailable.
- Refined Santa's mesh: shaped coat, continuous sleeves/trousers, blended elbow/knee weights, fuller beard, eyes/highlights, eyebrows, cheeks, moustache, curved hat, fur details, boots and backpack trim.
- Refined mesh recorded approximately **34,540 triangles / 20,112 vertices**. These are recorded generation figures, not a hard budget requirement.
- Removed the launcher baked into the mesh, leaving exactly one functional runtime bazooka.

Important Santa assets under `Assets/Characters/Santa`:

- `FatherChristmas.prefab` — main character prefab.
- `SantaHumanoidAvatar.asset` — validated Humanoid avatar.
- `SantaHumanMotions.controller` — imported locomotion/jump controller.
- `Refined/SantaRefinedMesh.asset` and refined materials — current character appearance.
- Original meshes, authored clips/controller, and completion-marker text files remain as development history. Their existence does not mean they are the currently used assets.

Imported animations live under `Assets/Kevin Iglesias/Human Animations`. Preserve their `.meta` files and references. Do not delete or regenerate the imported packs as a routine cleanup.

## Bazooka attachment, aiming and damage

- `BazookaVisual` creates the single hollow-barrel weapon, brass bands, receiver, grips and shoulder rest. It is separate from the character mesh.
- `SantaWeaponPose` applies a stable upper-body firing pose after the Animator, while retaining animated hips/legs and body bob.
- A two-bone arm solver keeps the right hand on the trigger grip and the left hand on the angled fore-end support. Santa's short cartoon arms require an angled stance and the offset support grip.
- The tube is mounted above the shoulder with face/arm clearance. Do not revert to the old weapon position at the middle of the upper arm.
- `StanceYaw` is 48 degrees. Requested aim is constrained to reachable hand positions.
- Execution order matters: `SantaWeaponPose` runs at 200; `SantaBazooka` at 250. Shots spawn in LateUpdate after the shoulder/hand pose is applied.
- When not aiming, clear the aim point so mouse position does not continuously turn Santa.
- `SnowRocket` is now a separate script. It travels at 22 units/second, sphere-casts for collision, has a four-second lifetime and a 1.6-unit splash radius. Damage is deduplicated per snowman and checked for intervening obstacles.
- Weapon visuals/projectiles exclude layer 2 where appropriate. Keep this consistent with raycast masks and camera collision checks.

## Base-building gameplay

`BaseBuildingGame` starts automatically in scenes containing Santa and loads `Resources/NorthPoleBaseKit`. The asset must exist at `Assets/Resources/NorthPoleBaseKit.asset` with its prefab/material references intact.

Three predefined sites:

| Site | Centre |
| --- | --- |
| Holly Clearing | `(0, 0, -14)` |
| Aurora Ridge | `(-14, 0, 13)` |
| Frostpine Camp | `(14, 0, 13)` |

- Sites have amber flags, perimeter markers and four visible foundation pads.
- Santa must be within 10 units to issue construction orders.
- Each site has its own worker, progress and buildings. One job can run at a site at a time.
- The first order creates an elf builder. He walks via the centre to the work point, then starts crafting.
- First igloo: eight seconds of work, plus travel time.
- Cannon upgrade: six seconds of work, plus travel time; available once that igloo is complete.
- Circular fort walls: twelve seconds of work, plus travel around the perimeter; require the first igloo.
- Additional corner igloos require completed walls. Maximum **four igloos per site**, arranged around a ring of radius 5.6.
- Each igloo can receive one cannon. Duplicate upgrades/jobs, remote orders and invalid prerequisite orders are rejected.
- Adding an igloo removes the corresponding wall sector so walls do not pass through the building.
- A permanent fort entrance is left between the south and east igloos, around 135 degrees.
- Igloos have hollow ice-block domes and arched entrance tunnels; completed structures have physical collisions.
- Construction reveals pieces progressively, with a scale/pop animation. Building colliders become active when construction completes. Santa is moved clear if completion would trap him.
- During wall work, the elf walks to successive perimeter work points and hammers between travel legs.
- Allied Santa/elf controller collisions are ignored so Santa standing on the site marker cannot permanently block the elf's route.
- Existing snowman targets are moved out of construction plots at runtime.
- Roof cannons automatically acquire nearby snowmen, turn/elevate, check line of sight and launch damaging snowballs. Current search range is 22 units and firing interval is 2.4 seconds.

Prototype limits: construction is free; there is no economy, resource gathering, save/load, building damage, build cancellation, production queue or full RTS unit-order system. Construction state resets on leaving Play mode. Worker travel uses direct routes through the designed clearings, not a general NavMesh/pathfinding system.

## Elf and crafting animation assets

- Created `Assets/BaseBuilding/Prefabs/ElfBuilder.prefab`: low-poly green tunic/hat, red trim/leggings, pointed ears, brown boots, brass details and a hand-held hammer.
- Elf uses a skinned mesh and the validated Humanoid skeleton/avatar arrangement, with a smaller root scale than Santa. It does not use Santa's weapon-pose override.
- `Assets/BaseBuilding/ElfCrafting.controller` combines imported idle/walk locomotion with these imported clips:
  - `HumanM@HammeringGround01_R - Begin.fbx`
  - `HumanM@HammeringGround01_R - Loop.fbx`
  - `HumanM@HammeringGround01_R - Stop.fbx`
- `Speed` and `Working` drive the elf's controller. The hammer is shown while working.
- The user imported the Human Crafting animations; they were not downloaded or purchased by the agent.

## Runtime code map

All paths below are relative to `Assets/Scripts`.

| File | Responsibility |
| --- | --- |
| `SantaPlayer.cs` | Movement, facing, running, jumping, locomotion parameters; exposes `IsMoving` and a testable `Move` method. |
| `SantaBazooka.cs` | Mouse aim/fire, movement-facing priority, construction-panel input guard, projectile spawning. |
| `SantaWeaponPose.cs` | Shoulder placement, stable upper body, arm solving, head direction and reach constraints. |
| `BazookaVisual.cs` | Single runtime weapon geometry, grips, muzzle and owned resource cleanup. |
| `SnowRocket.cs` | Projectile movement, impacts, splash and obstruction-aware damage. |
| `SnowmanPlayer.cs` | Preserved snowman player controls. |
| `SnowmanFollowCamera.cs` | Follow/orbit/zoom and camera collision. |
| `SnowmanTarget.cs` | Target health, health bars and defeat. |
| `NorthPoleCombat.cs` | Runtime targets, tree collision improvements and Santa weapon setup. |
| `BaseBuilding/BaseBuildingGame.cs` | Runtime building startup, site markers/clearings, selection and construction UI. |
| `BaseBuilding/FortBaseSite.cs` | Site prerequisites/state, jobs, wall layout, corner igloos and upgrades. |
| `BaseBuilding/ElfBuilder.cs` | Worker travel, facing, crafting state and hammer visibility. |
| `BaseBuilding/ConstructionReveal.cs` | Progressive visual assembly and collider activation. |
| `BaseBuilding/FortCannon.cs` | Automatic roof-cannon targeting and fire. |
| `BaseBuilding/NorthPoleBaseKit.cs` | ScriptableObject holding prefab/material references. |

## Editor generation tools

`Assets/Editor` contains the generation/migration history:

- `NorthPoleSetup.cs` — original pine, forest and lighting generation.
- `SnowmanLevelSetup.cs` — snowman and exploration scene generation.
- `SantaSetup.cs` — original Santa creation; decorative launcher generation was removed.
- `UpgradeRendering.cs` — URP assignment and material conversion.
- `SantaHumanAnimations.cs` — Humanoid conversion and imported animation hookup.
- `SantaRefinement.cs` — current refined mesh generation and preview rendering.
- `BaseBuildingAssets.cs` — igloo, wall, cannon, elf, crafting controller, resource kit and starter scene generation.

Menus are under **Tools > Defend the North Pole**. These are authoring/migration tools, not actions required every time Play starts. Several older scripts use completion markers or delayed initialisation. Inspect their guards and what they overwrite before rerunning them; some replace assets/controllers or save/change scenes and build settings. Preserve user edits and stable GUIDs rather than blindly rebuilding everything.

`Assets/BaseBuilding/How to play.txt` contains player-facing instructions.

## Validation completed during implementation

The project was compiled and exercised using a separate local Unity verification copy while the user's main Editor remained open. Verified files were then copied back with hash comparisons. Recorded checks passed for:

- Valid Humanoid avatar and normalised skin weights.
- Idle/walk/run deformation; retained imported controller and jump configuration.
- Exactly one bazooka and three live rockets defeating a snowman target.
- 108 animated aim poses, with hand contact and no tested arm/head vertices inside the barrel core. Recorded maximum hand error was below one micrometre in those checks; this is a test result, not a guarantee for arbitrary future poses.
- Eight movement/head-facing directions and idle state.
- Fourteen targets, health/combat behaviour and foliage collisions.
- Three independent base sites, distance/prerequisite/duplicate-order rejection.
- Imported elf crafting loop, progressive construction and solid completed colliders.
- Working cannon acquisition/fire, all four cannon upgrades and the four-igloo limit.
- Actual CharacterController traversal through an igloo entrance and fort gate, and blocking at fort walls.
- New code compiled without the obsolete API warnings reported by the user.

The seven reported warnings were fixed by replacing `FindFirstObjectByType` with `FindAnyObjectByType`, and removing obsolete `FindObjectsSortMode` arguments from `FindObjectsByType`. Continue using the APIs supported by this installed Unity version.

Verification helpers were kept outside the main project; do not assume a committed automated test suite exists. The external verification workspace was `C:\Users\Keith\Documents\Codex\2026-11-06\ca\work\DtNP-verify`, with editor helpers `SantaRefinementChecks` and `BaseBuildingChecks`, and reports under its `Logs` directory. If it still exists, it is a scratch copy, not the source of truth. Resynchronise current project files before relying on it.

## Practical lessons and continuation guidance

- The authoritative project is `P:\git\DtNP`, not the original chat workspace or verification copy.
- Do not launch another batch Unity process against a project already open in an Editor. Earlier attempts exited before loading it. Use a separate verification copy or an appropriate live-editor workflow; a successful shell launch alone does not prove Unity loaded/compiled the project.
- Useful batch arguments: `-batchmode -projectPath <copy> -executeMethod <EditorClass.Method> -logFile <log>`. Add `-quit` for synchronous generation. Asynchronous Play-mode checks must exit themselves. Read the log for actual success/errors.
- Preserve `.meta` files, prefab references, the imported animation assets and the single-bazooka invariant.
- Do not fix mesh updates with `EditorUtility.CopySerialized` alone. It left stale native mesh buffers during refinement. Explicitly clear/copy vertices, normals, UVs, weights, bind poses and each submesh's triangles while preserving the mesh asset GUID.
- Headless URP previews initially showed incorrect shared material colours. Warm-up render passes and synchronous shader compilation were used for reliable previews; inspect the final rendered image rather than trusting a file's existence.
- An intermittent `UnityEditor.Search.SearchDatabase` indexing exception appeared in the scratch Editor logs. Gameplay checks still passed. It was not identified as a game-code error or fixed in the main project; distinguish it from compiler/runtime errors before changing game code.
- Run checks appropriate to the feature. For character/weapon changes, verify movement-facing, hand contact and barrel clearance through locomotion and aim extremes. For construction changes, play the full prerequisite chain and physically traverse doors/gates.
- Do not claim that a warning/error is fixed based only on edited source, or that tests were run today when citing the historical reports above.
- Update this file when behaviour, controls, assets, dependencies or known limitations change.

## Original chat artifacts (optional reference)

External previews and guides were saved under `C:\Users\Keith\Documents\Codex\2026-11-06\ca\outputs`, including tree/Santa-era character previews, `Santa-shoulder-mounted.png`, `North-Pole-fort.png`, `Elf-builder.png`, `Elf-crafting.png` and `Base-building-guide.txt`. These are previews/documentation, not imported runtime dependencies. Some earlier character images show superseded model/weapon arrangements; use the project assets as the current reference.
