# Defend the North Pole â€” project handoff

Updated: 2026-12-04. This records the work completed in the original development chat and guidance for continuing it. The project inventory and settings were checked when this file was written. Earlier dated validation describes the implementation at that time; the Dark Elf opening below supersedes initial enemy populations and free respawning in those historical checks. Historical implementation results are identified below; newer verification results are recorded in their dated feature sections.

## Project intent and working agreement

- Project: **Defend the North Pole** (DtNP), at `P:\git\DtNP`.
- Intended game: a Christmas-themed, Command & Conquer style game about Santa defending the North Pole.
- Current implementation: a walkable combat and base-building prototype with an autonomous Dark Elf resource/production chain, a high orthographic RTS camera and interactive world minimap. Full RTS unit-selection/order systems have not been implemented.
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

## Stone mine mesh, reusable emergence and actor size (2026-12-04)

- `Assets/Resources/Buildings/StoneMine.prefab` replaces the procedural stone mine with the supplied `Downloads/Stone Mine.glb`. Original bytes and extracted source textures/data are preserved under `Assets/Buildings/StoneMine/Source`; source SHA-256 `06d256bc320ca3d389bbc56318cc6cc8a1a03174e2b61cfe97823535ca413bcf`, 29,648 vertices / 30,416 triangles. Native mesh and URP/Lit material preserve source geometry and UVs with metallic/smoothness repacking; no package added. The supplied building is grounded and uniformly normalized to 4.2 units high, with a matching solid box footprint.
- `Tools/Art/extract_stone_mine.py` validates/extracts this specific static GLB. `StoneMineImport.Build` / Tools > Defend the North Pole > Import Stone Mine authors the native prefab while retaining generated GUIDs. Explicit authoring only; no startup/scene generator. Do not substitute another GLB without checking its transforms/material structure.
- `BuildingEmergence.Begin(visual)` accepts an intact visual hierarchy; `Reveal(progress)` sinks its top just below the ground at zero, smoothly raises it and rotates one full turn to the exact authored final pose. Dust stays in the fixed parent at ground level, with soft puffs and orbital velocity. Colliders stay off until completion; dust emission stops and existing particles fade. Enemy pause freezes work and dust. The Dark Elf's existing eight seconds of work drives progress; travel, costs, prerequisites and mining yields are unchanged. Work/output transforms never move or rotate with the visual.
- `DarkElfStructure` loads `Buildings/StoneMine` and is already wired to use `Buildings/CoalMine` with the same emergence when that Resources prefab is supplied later. Until then the coal mine retains its procedural appearance/reveal. The press retains its existing animation. Missing stone assets log an error and retain the old procedural fallback.
- Runtime Santa and Dark Elf source-pose heights are 2.55 units, a little above the top hat snowman's 2.45 units. Uniform root scaling preserves all rig/weapon coordinates and scales each CharacterController with its actor. Navigation clearance derives from the scaled Dark Elf capsule. Underlying source prefabs/import normalization, original scenes, snowmen and allied builders remain available. Santa's barrel/muzzle calibration scales together with his visual.
- Fresh verification on 2026-12-04: `MineVisualChecks`, `MineIndustryChecks` and adapted `CurrentSantaChecks` passed in isolated Unity 6000.6.8f1 in both Santa scenes. Checked source geometry/textures, grounded/buried poses and rise/turn stages, live orbital dust and emission stop, fixed work/output points, completion solidity and actual Santa blocking, reusable second mesh, both 2.55-unit source-pose heights, the complete seven-tree/mine/press chain and three coal-paid snowmen, independent balances/costs, pause/cap/fuel gates, scaled worker navigation/evasion, source animation deformation, valid Santa Humanoid, one modeled launcher, queued/moving shots with actual rocket travel, hand contact, calibrated barrel and preserved upper pose through 96 locomotion/heading/elevation combinations per scene. Unity mesh-baking checks use the scale-aware overload for the enlarged actor. Final mine-stage, character-comparison and Santa poses were directly rendered and inspected. A Resources dust material retains the transparent particle shader/variant for future standalone builds.
- These were headless functional checks plus direct Unity renders; no new standalone executable, frame-rate benchmark or full allied-fort regression was run. The known Unity Search indexing exception recurred separately from passing checks. Helpers/logs stay outside the main project in this chat's `work/DtNP-verify`; no scene assets, source-character GUIDs or build settings were regenerated. Deployment uses conflict preflight, backups and SHA-256 comparisons. Restart Play to load these changes; existing standalone builds need rebuilding.

## Top hat snowmen and independent portals (2026-12-04)

- Added the supplied `C:\Users\Keith\Downloads\Rigged_mesh.glb` as `Resources/Enemies/TopHatSnowman.prefab`, keeping its original bytes, textures, five-joint rig/hierarchy, UVs and weights under `Assets/Characters/TopHatSnowman/Source`. Source SHA-256 is `8aa5c5f8f3077799617ad28536a1c92a6a7e002099272bae902ceccc22f94e9a`: 19,667 vertices and 28,031 source triangles. The body keeps native skinning; a separate rigid hat uses its evaluated source-pose surface. Combined body/hat triangles preserve the supplied geometry. Appearance is normalized to 2.45 units high, grounded and +Z facing, with URP/Lit source textures and repacked metallic/smoothness. No render/import package added. Original snowmen and press assets remain intact.
- `TopHatSnowmanImport.Build` is an explicit authoring tool, never a startup generator. It splits the fused hat along its tilted brim, excludes head-colored surface fragments at the boundary, and keeps generated GUIDs. Calibration is specific to this source. Recreate inputs with `Tools/Art/extract_top_hat_snowman.py`, then Tools > Defend the North Pole > Import Top Hat Snowman. Do not rerun the original scene/art generators.
- `TopHatAttack` procedurally animates the separate hat: 0.25-second squash to 4.5% height, duplicate flattened hat, simultaneous 0.55-second growth into a stack, 0.15-second hold, then upper-hat launch. The original stays/restores at normal size. Range/LOS are checked before windup and again from the new hat at emission; losing the target/cover cancels the release. Disable/death cleans up a partial stack. The source rig contains no animation clips; no Humanoid retargeting or unrelated locomotion animation is claimed.
- `SnowmanEnemy` selects the hat attack when present, otherwise retaining the existing carrot path. Shared movement/tracking/range/health/cannon and bazooka damage rules remain. `SnowmanNose` has an optional 900-degree/second local-up spin; hats reuse its straight 12 m/s flight, 4-second lifetime, 0.1-unit sphere cast, two health damage, impact/launch audio and Santa protection. Cooldown is 2.8 seconds after actual launch. Enemy pause freezes windup, projectile rotation/flight and portal timers.
- `TopHatSnowmanSpawns` is initialized after the existing encounter/Dark Elf in both Santa scenes. Default three amber portals choose deterministic naturally clear ground around the central area (42–62-unit desired radii), searching nearby without disabling trees. No initial top hat enemies; every point waits a complete interval. Top hats use `SnowmanEnemy` with slot -1, avoiding press-slot ownership. Their separate default population limit is 14 (0–500). Press caps, fuel accounting and the single chute output are unchanged.
- F2 > **Top hats** exposes **Spawn points** 0–12, **Spawn interval** 1–60 seconds per point (default 20), and **Maximum top hats** 0–500 (default 14). Zero points stops arrivals and removes portals, retaining existing enemies. Lowering the cap removes excess top hats immediately; raising it grants no immediate enemies. Each point holds at most one ready output and retries blocked/crowded/within-eight-units-of-Santa positions without bursts. Newly added points start at zero elapsed time. The panel reports requested versus placed points if none can be placed. All settings are session-only. Shared movement/tracking/attack range/pause are in Snowmen; its population label is now **Maximum press snowmen**, and its attack slider is **Attack range**. The current active counts are separate per producer.
- Minimap: orange = top hat portals, red = both enemy types, blue = completed press. Existing camera, pointer guard and cannon targeting apply. Startup claims about no beacons/no free timed spawns above refer to the older press-only version; top hat portals explicitly supersede those restrictions for the new type.
- Fresh verification on 2026-12-04: `TopHatChecks` passed in isolated Unity 6000.6.8f1 in both Santa scenes. Checked source rig/triangle conservation and textured URP assets, 3 delayed portals, all 12 clear sites, per-point timing, pause, blocked and near-Santa refusal, separate cap and zero/removal behavior, press gate retention, each animation stage and exactly one emission, original-hat restoration, 12 m/s spinning flight, actual two-health impact, existing cooldown/range/cover/interruption rules, three-hit defeat, original press output and carrot firing/scenery collision. Six direct Unity attack-stage renders were inspected. This was functional headless verification, not a rendered frame-rate benchmark or full fort/Dark Elf production-chain regression.
- Used the computer-use skill in the isolated rendered Editor: confirmed readable Top hats controls and new character; clicked Spawn points from 3 to 8 and saw 8 placed/orange minimap markers, changed interval from 20 to 30 seconds, set cap to zero and saw the actor removed, and clicked Reset top hat defaults to restore 3/20/14. The final minimap legend was expanded to name orange portals after that inspection. The existing Unity Search indexing exception recurred independently of passing checks. External helpers/logs remain in this chat's `work/DtNP-verify`; scene assets/build settings were not regenerated. Restart Play after deployment; existing standalone executables require rebuilding.

## Expanded landscape (2026-12-03)

- `Assets/Scripts/NorthPoleLandscape.cs` creates a 440 x 440 unit mesh snowfield at scene load, eight times the original 55-unit width and depth (64 times its area). It replaces the runtime ground and original boundaries without overwriting scene assets.
- A level central area of radius 32 keeps existing Santa/target spawns, all three forts, doors and elf routes at their original elevations. A smooth 40-unit transition leads into broad low hills and dips, with at most 4.5 units of elevation above/below zero.
- The new field has a matching MeshCollider, expanded perimeter colliders and deterministic outer pines reusing the existing art. Character movement/input and base-site coordinates stay unchanged.
- This environment appears on entering Play in scenes containing the original `Snowfield`; edit-time scenes retain the original field. Restart Play to recreate it after code changes. Do not rerun the older scene generators to install it.
- Include terrain size, maximum triangle slope, ground raycasts, boundary blocking and CharacterController traversal when verifying landscape changes. Keep the construction area level unless building placement and elf travel are updated together.
- Historical verification earlier on 2026-12-03 (before the Dark Elf opening): Unity 6000.6.8f1 compiled and ran `SantaExploration` in `C:\Users\Keith\Documents\Codex\2026-12-03\wor\work\DtNP-verify`. `LandscapeChecks` passed: 440 x 440 bounds, 48,841 vertices, maximum triangle slope 8.38 degrees, elevations -4.47 to +4.39, 680 added pines, ground-raycast coverage, all three fort footprints flat, 14 spawned targets, four 30-unit CharacterController ground traversals and four perimeter blocking checks. Source hashes matched the deployed script. The traversal checks isolated ground movement from tree collisions. This was a headless run; visual appearance and the full construction chain were not retested. The scratch Editor also reported the previously recorded Unity Search indexing exception; the checks still completed with exit code 0.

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

**Build startup:** checked on 2026-12-03: `ProjectSettings/EditorBuildSettings.asset` enables `SantaExploration.unity` (GUID `a8e03e5f3de228b4b9defc1e5a325439`). This replaces the older recorded snowman-only build list. Existing standalone executables still require rebuilding to include new features.

After script or runtime-spawning changes, stop and restart Play mode to recreate gameplay objects cleanly.

## Controls and interaction priorities

| Input | Behaviour |
| --- | --- |
| WASD / arrow keys | Camera-relative movement; Santa's body and head face movement. |
| Left Shift | Run. |
| Space | Jump/hop. |
| Q / E | Rotate the overhead RTS camera. |
| Mouse wheel / camera slider / + and - buttons | Orthographic view zoom, without changing lens FOV. |
| Middle mouse drag | Pan the camera independently of Santa. |
| Home / Follow Santa button | Recenter on Santa and resume following. |
| Follow Evil Dwarf button | Continuously follow the Dark Elf / Evil Dwarf. |
| Minimap click | Inspect another world location with the camera. |
| M / map visibility button | Show/hide minimap; camera controls stay visible. |
| Left mouse button | Aim and fire the bazooka. |
| Right mouse button | Aim without firing. |
| F near an amber base flag | Select that base site. |
| F2 / settings button | Show or hide Snowmen, Dark Elf, General and Top hats settings. |
| Hold R near a pine | Chop for 2.5 seconds while stationary to gather 10 wood. |
| Construction panel | Order igloos, walls and cannon upgrades; numbered buttons select an igloo to upgrade. |

Movement has priority over mouse-controlled body rotation. When stationary, aiming can rotate Santa into his shoulder-firing stance. Moving without aiming keeps his head facing travel. Clicking the construction panel must not fire the bazooka. F was chosen for building interaction to avoid the existing E camera control.

## RTS camera and world minimap (2026-12-03)

- `NorthPoleCombat` configures `NorthPoleRtsCamera` on the main camera in Santa scenes and disables the legacy `SnowmanFollowCamera` component. Scene assets, original camera references and the legacy snowman scene remain intact.
- Orthographic projection uses a 55-degree pitch, 45-degree initial yaw, camera distance 72, and orthographic size 24 by default (clamped 10-80). Zoom changes view size, not perspective FOV. Do not restore the old foliage linecast that pulls the camera close; this is intended to stay above the battlefield. Far clip is 600; fog start/end are 130/420 for the RTS view.
- Follow uses terrain height so jumping does not bob the camera. Q/E rotate; mouse wheel over the world zooms. Middle-drag and minimap clicks switch to a bounded free camera focus. Home or the visible Follow Santa button recentres and resumes Santa tracking. Follow Evil Dwarf sits directly underneath and continuously tracks the Dark Elf through movement/work, using terrain height. The status names the active follow target. Both buttons, zoom and visibility controls remain available when M hides the minimap; the dwarf button is disabled if he is missing. Panning/map clicks cancel either follow mode. The camera keeps its Santa Target reference for the green minimap marker and uses a separate followed transform; switching targets preserves zoom/yaw.
- `NorthPoleMinimap` displays the full 440 x 440 field, north (+Z) up. Santa is green, base sites gold (cyan core when built), the Dark Elf purple, snowmen red and the completed press output blue. No spawn marker exists before the press is built. A white polygon marks the camera footprint. Enemy references refresh every 0.15 seconds; positions are drawn live. All enemies are shown, without fog of war. Terrain tint is a generated height overview, not a second expensive scene-render camera.
- The minimap sits under the upper-left controls, above the construction panel at normal Game-view heights. Its adjacent control panel is 154 pixels high to fit the two stacked follow buttons. Follow and zoom controls sit beside it. Minimap/camera widgets join the shared pointer guard so clicks do not fire the bazooka and UI scrolling does not zoom the world.
- Orthographic aiming rays use the camera far clip rather than the old 80-unit camera ray limit, which is too short near the edge of a zoomed-out overhead view. Rocket damage, speed and lifetime are unchanged.
- Historical verification earlier on 2026-12-03 (before the Dark Elf opening): `RtsChecks` passed in both Santa scenes in the isolated Unity 6000.6.8f1 copy (exit code 0). Checks covered orthographic startup/55-degree pitch/high position, disabled legacy follow, zoom bounds 10-80, full-world north-up coordinate mapping, three bases/fourteen enemy markers, aiming beyond the old 80-unit camera ray limit, rotated camera-relative movement, pan/free-focus bounds, return to Santa, and marker removal/return on death/respawn.
- Used the computer-use skill to inspect the rendered game and confirm that the upper-left minimap is visible, clicking a distant point pans the camera, the Follow Santa button returns the view to Santa, and the zoom slider provides wider and narrower orthographic views. The button and slider sit beside the map and remain available if it is hidden. The known Unity Search indexing exception appeared independently of the passing runtime checks.
- Fresh follow-control verification on 2026-12-03: `FollowDwarfChecks` passed in the isolated Unity 6000.6.8f1 Santa scene (exit code 0). Checked Santa startup, selecting and continuously tracking the dwarf across two terrain-grounded positions, unchanged zoom/yaw, retained Santa marker reference, pan/map cancellation, return to Santa and safe handling of a missing dwarf. Control layout/pointer-guard coverage was inspected in source; the new button was not mouse-clicked in this run. No other gameplay systems were retested. The external helper/report remain in the current verification copy; deployed files were hash-compared.
- Verification helpers remain outside the source project, under `C:\Users\Keith\Documents\Codex\2026-12-03\wor\work\DtNP-verify`; resync before reusing. Source scripts were hash-compared when installed. No scene assets, build settings or prefab GUIDs were regenerated.
## Trees and environment

- Created a reusable snow-covered pine prefab: `Assets/Prefabs/SnowPine.prefab`.
- Initial tree used a faceted trunk, layered seven-sided foliage and separate snow caps, with materials/meshes in `Assets/Art`.
- Original forest generation used varied tree sizes/rotations, a central showcase pine, a snowfield, winter sun, ambient lighting and fog.
- Collision was expanded after Santa could walk through branches: `NorthPoleCombat.ImproveTree` adds three stepped foliage box colliders in addition to the trunk capsule.
- Base building disables whole nearby pine objects, including their branch colliders, to provide construction clearings.

## Tree harvesting and currencies (2026-12-03)

- `NorthPoleCombat` adds `SantaResources` and `SantaHarvesting` to Santa. Harvesting registers only active pine roots in Start, after base/spawn clearings have disabled their trees. Do not reactivate cleared trees for harvesting or regrowth.
- Stand still, grounded, within 4.5 units of a reachable trunk and hold R for 2.5 seconds. Moving, releasing R or leaving reach interrupts progress. Chopping checks intervening collisions and suppresses bazooka input. Completion awards 10 wood once per tree cycle.
- `HarvestableTree` preserves original art, scale, rotation and collider state. It disables collision immediately, animates falling for 0.65 seconds, hides foliage and leaves a non-blocking stump. It keeps its root active for regrowth updates; disabling the entire root is reserved for permanent clearings.
- General settings expose a live 5â€“300 second regrowth delay (default 60), measured from felling. After the delay, scale growth takes two seconds. Character occupancy postpones growth/collider restoration so the tree does not trap characters. Only the original enabled colliders return. The tree can then be harvested again.
- Santa's currency HUD shows wood, stone and coal. All start at zero; only wood can be collected by Santa. `TrySpend` validates balances and amounts for future costs; Santa's outpost construction remains free. The Dark Elf uses a separate paid economy described below. Balances survive Santa's respawn, but reset when Play ends, as do felled-tree states and settings.
- Historical verification earlier on 2026-12-03 (before the Dark Elf opening): `ResourceChecks` passed in both `SantaExploration` and `NorthPoleBaseBuilding` using Unity 6000.6.8f1 in the separate verification copy. Checks covered active-tree registration, proximity-aware harvesting, one award per cycle, spending validation, falling/hiding and collider removal, live regrowth delay, growth scale animation, occupancy protection, restored collision and repeat harvesting, wood retained through Santa respawn, stone/coal remaining zero, and snowman movement/firing/projectile pause/resume. Construction/spawn clearings were checked for exclusion. These exercised the harvesting API; the full R-hold duration was not manually played.
- `EnemyChecks` regression also passed (exit code 0). Resource runs exited with code 0; the known Unity Search indexing exception recurred separately from gameplay checks. Helpers/reports are in the current scratch verification project and logs in its parent.
- Used the computer-use skill on the rendered verification Editor to confirm the currency HUD and chopping prompt, stump and regrown tree, Snowmen/General tab switching, the live regrowth slider, and the pause/resume button state and resumed enemy movement. No generated assets or scene GUIDs were replaced.
## Snowman and combat targets

- `Assets/Resources/Enemies/TexturedSnowman.prefab` is the current enemy appearance, imported from the supplied Snowman-Textured.glb. `Assets/Prefabs/SnowmanPlayer.prefab` and the original snowman exploration scene remain preserved as the earlier character.
- `SnowmanPlayer.cs` implements its original movement. `SnowmanFollowCamera.cs` remains for the legacy snowman scene; Santa scenes disable it at runtime in favour of `NorthPoleRtsCamera`.
- `NorthPoleCombat` starts `SnowmanEnemyGame` and one `DarkElfIndustry` in Santa scenes. Only Santa and the Dark Elf are active initially; preserved scene snowmen are disabled at runtime. The encounter owns up to 500 enemy slots (default cap fourteen), initially empty, and no free-standing press beacons; independent top hat portals now exist. `TrySpawn` is gated to a paid press-production call. Only the completed press registers a press output; every new or replacement press snowman must be manufactured using coal; top hat portals are independent.
- Enemy templates load the textured prefab from Resources/Enemies/TexturedSnowman (falling back with a warning only if that resource is missing). Enemy clones retain `SnowmanTarget` health and an enabled CharacterController, with `SnowmanPlayer` input disabled. The original snowman prefab and exploration scene remain available.
- World-positioned health bars are drawn above targets.
- Default health is 100. Rockets deal 40 damage, so three successful direct hits defeat a target.
- `SnowmanEnemy` mixes pursuit and wandering using a distinct stable personality for each slot, applies gravity, steers locally around solid obstacles and stops short of Santa. It is not a NavMesh or general pathfinding system; complex/concave obstacles may hold enemies up.
- `SnowmanEnemyGame` exposes a tabbed settings panel. The Snowmen tab contains a pause/resume button and five sliders: movement 0â€“3 m/s (default 1.1), tracking 0â€“100% (default 70), nose attack range 2â€“25 m (default 10), press-cycle interval 1â€“60 seconds (default 12). F2 or its button toggles the panel. Settings reset each Play session, and apply to existing enemies and subsequent press cycles. Population and pause controls are pinned below the tabs, and the other four settings use explicit rectangles in a scrollable area that adapts to Game-view height, preventing skin-dependent GUILayout clipping. The population slider sets the maximum active population from zero to 500 (default fourteen). Reducing it retires excess enemies immediately; increasing it permits subsequent paid outputs without filling any slots for free. Zero disables enemies. The press attempts at most one successful output per elapsed cycle; occupied positions retry without spending coal. No timed wave progression is implemented.
- Enemy personalities use a permutation across all 500 slots so they remain distinct at the largest population. Each enemy has a distinct tracking tendency around the setting; zero is pure wandering and one is full pursuit for everyone. Avoid assignments that accidentally give several slots the same personality.
- Steering and facing decisions run at staggered 0.2-second intervals; controller motion still runs each frame. Ground sampling reuses the landscape collider. Press spawns use one fixed chute outlet at local (0,0,-3.1), just beyond the front foundation lip, with a visible connecting chute. No randomized or alternate nearby spawn positions remain. Solid terrain/buildings/trees and other enemies are checked for both the standing capsule and a three-unit forward CapsuleCast. A blocked apron retries later without forest fallback.
- The press retries occupied/blocked output positions and never spawns within eight units of Santa. Defeated slots wait the selected press-cycle interval before becoming eligible for a new paid output; they never respawn on their own. Preserve the inactive template and its disabled input component.
- `SnowmanNose` fires a straight carrot at 12 m/s, with a four-second lifetime. Attacks require configured range and line of sight, use a 2.8-second cooldown and restore the visible nose after 0.65 seconds. Nose raycasts/spherecasts include layer 2 so they can hit Santa; ignore the owner, respect intervening scenery and damage Santa once for 2 health.
- `SantaHealth` projects a 64 x 9 pixel green-to-red animated health bar above Santa at root + 2.8 units, matching `SnowmanTarget`. It has no corner health panel. Health remains 100 maximum, with hit feedback. Nose damage is at most two health per second, with one second of protection after each accepted hit. The bar eases toward actual health at eight units per second; health does not drain passively. At zero, Santa immediately returns to the scene starting position with full health and three seconds of protection; existing construction remains. There is no game-over screen or save system.
- Snowmen pause stops snowman movement/firing and airborne carrot projectiles, and also Dark Elf movement/work and the press. It leaves Santa, tree growth, allied outpost construction, cannons and damage to snowmen running. Dark Elf job and production progress are frozen; existing snowman firing/slot eligibility deadlines use wall-clock time.
- Settings, currency and construction controls block bazooka input, and mouse-wheel zoom is suppressed while pointing at either panel.

- Historical verification earlier on 2026-12-03 (before the Dark Elf opening): the isolated Unity 6000.6.8f1 `EnemyChecks` run passed fourteen enemies/four spawn points, fourteen distinct tracking weights and both tracking endpoints, live movement-speed and attack-range changes, pursuit, line-of-sight and projectile cover, cooldown, single-hit damage and nose regrowth, delayed capped respawning, Santa knockout recovery and three-hit enemy health damage. Movement was checked with a fixed 60 Hz simulation and isolated from trees; obstacle steering through arbitrary forests/forts and full construction were not replayed. A separate run confirmed fourteen enemies initialize in `NorthPoleBaseBuilding` too (exit code 0). Automated screenshot capture was unavailable in the scratch batch Editor, so panel appearance has not been visually inspected. The known Unity Search indexing exception also appeared independently of the passing gameplay checks. Helpers/logs are in `C:\Users\Keith\Documents\Codex\2026-12-03\wor\work\DtNP-verify` and its parent. Re-sync current files before reusing this scratch copy.
## Santa health and population verification (2026-12-03)

- `HealthPopulationChecks` passed in the isolated Unity 6000.6.8f1 copy: animated bar decrease, one accepted hit per second, full-health return to the original start, three-second respawn protection, an actual population of 500, 500 distinct personalities, clamping, immediate reduction to ten, zero population, refill to fourteen and timed death replacement. At 500 active AI, 497 moved more than 0.1 units during three simulation seconds; this was a fixed-60-Hz headless functional check, not a rendered frame-rate benchmark.
- `EnemyChecks` was rerun with the new two-health nose damage and staggered steering; pursuit, live speed/range, cover, nose damage/regrowth/cooldown and capped respawning passed. Both runs exited with code 0. The known Unity Search indexing exception recurred independently of the passing gameplay checks. HUD layout has not been visually inspected.
- Helpers are in `C:\Users\Keith\Documents\Codex\2026-12-03\wor\work\DtNP-verify\Assets\Editor`; reports/logs are in that scratch project and its parent. Keep the source project authoritative and resync before further checks.
## Health-bar and settings layout correction (2026-12-03)

- Replaced Santa's corner health panel with the same projected 64 x 9 pixel bar used above snowmen. It follows Santa at root + 2.8 units and retains the slow animated decrease and existing damage/respawn rules.
- Replaced skin-dependent GUILayout stacking in the enemy panel with explicit control rectangles. The population slider is pinned under the heading; the four behaviour controls and reset button scroll below it. Panel height adapts to the Game view, and the existing pointer guards cover its updated bounds.
- Compiled and visually inspected the actual rendered UI in a separate Unity Editor copy. Confirmed the partially depleted overhead Santa bar and visible population slider; clicking the slider changed its limit and populated more enemies. This corrects the earlier headless-only validation, which did not establish UI visibility. Earlier notes saying HUD layout was uninspected describe the prior implementation.
## Imported textured snowman (2026-12-03)

- Source supplied by the user: `C:\Users\Keith\Documents\Codex\2026-12-03\t\outputs\Snowman-Textured.glb`. The original GLB is preserved under `Assets/Characters/SnowmanTextured/Source`, together with extracted source textures and meshdata. No glTF package or render-pipeline dependency was added.
- The static GLB has 20,273 vertices and 28,654 triangles, with no skeleton/animation. Its supplied UVs and textures were converted to native Unity meshes and a shared GPU-instanced URP/Lit material. Metallic/roughness channels are repacked to URP metallic/smoothness. The visual is normalized to 2.45 units tall, grounded at local Y=0 and oriented to +Z.
- The original carrot geometry is partitioned into a separate 304-triangle mesh named `Carrot nose`. The remaining mesh is `Textured body`; the assembled triangle count is unchanged. The nose's local +Y axis points forward, preserving the existing projectile orientation, nose disappearance and regrowth behaviour.
- `SnowmanEnemyGame` now loads `Resources/Enemies/TexturedSnowman` for all press-produced snowmen and paid replacements. CharacterController, disabled SnowmanPlayer input, SnowmanTarget health, AI, nose damage/audio and respawn slots remain on the enemy root. Keep the inactive template inactive and preserve original snowman assets/scenes.
- To regenerate, run `python Tools/Art/extract_snowman.py <input.glb> Assets/Characters/SnowmanTextured/Source`, then use Tools > Defend the North Pole > Import Textured Snowman. The extractor intentionally supports this static single-mesh GLB, not arbitrary animated glTF. The explicit editor tool updates its generated meshes/material/prefab and preserves mesh GUIDs; inspect changes before rerunning it over edited art. It does not run automatically or change build settings.
- Historical verification earlier on 2026-12-03 (before the Dark Elf opening): `SnowmanModelChecks` passed in both Santa scenes for geometry conservation, 2.45-unit height/grounding, URP textures, detachable carrot orientation and all fourteen initial enemies using the replacement. `EnemyChecks` passed pursuit, live settings, line of sight, carrot damage/regrowth, cooldown, death and respawning with the new prefab. `HealthPopulationChecks` reached 500 new-model enemies and exercised movement, cap reduction/zero/refill and timed replacement; this was a functional headless check, not a rendered frame-rate benchmark. All exited with code 0.
- Inspected front/back Unity renders and a direct render from the verification scene's game camera, confirming textured models beside Santa at RTS scale. A fullscreen standalone game obscured computer-use capture of the verification window, so the direct game-camera render was used for a reliable visual check. Never drive a mismatched window based on such a capture. The existing standalone build is unchanged and needs rebuilding to include the new assets. The known Unity Search indexing exception recurred separately from the passing gameplay checks.
- Import/check helpers and rendered previews remain in the current scratch verification project and its parent. The original user GLB is copied byte-for-byte; the companion FBX was not used as a substitute. Preserve generated asset metadata when deploying or rebuilding.
## Evil Dwarf character asset (2026-12-03)

- Imported the user-supplied `C:\Users\Keith\Documents\Codex\2026-12-03\t\outputs\Evil-Dwarf-Rigged.glb` as `Assets/Characters/EvilDwarf/Evil Dwarf.prefab`. The original GLB is preserved byte-for-byte under its `Source` folder, with extracted textures, rig data, an independently evaluated source pose and a hash/count manifest.
- The native SkinnedMeshRenderer retains all 27,871 vertices, 29,537 triangles, 22 joints, hierarchy, inverse bind matrices, four-weight skinning and UVs. A shared URP/Lit material uses the base-color texture and repacked metallic/smoothness data. No glTF package or dependency was added.
- The prefab is grounded and normalized to 1.8 units tall using an outer wrapper, retaining the source rig transforms internally. The source has no animation clips; its nonstandard skeleton is not a validated Unity Humanoid avatar. The source prefab retains no gameplay/Animator setup. Its derived `Resources/Enemies/DarkElf.prefab` now plays the Dark Elf with a generic Animator, CharacterController and `DarkElfIndustry`; the source remains available unchanged. The derived actor is protected from weapon damage and has no health or SnowmanTarget component.
- Recreate this specific asset with `python Tools/Art/extract_evil_dwarf.py <input.glb> Assets/Characters/EvilDwarf/Source`, followed by Tools > Defend the North Pole > Import Evil Dwarf. This explicit authoring tool updates generated assets while preserving existing asset GUIDs; it does not run on startup or modify scenes/build settings. Inspect custom prefab/material edits before rebuilding. See the asset's `Readme.txt`.
- Historical verification earlier on 2026-12-03 (before the Dark Elf opening): `EvilDwarfChecks` passed in the synchronized isolated Unity 6000.6.8f1 project (exit code 0): geometry counts, 22 internal bone references/bind matrices, normalized weights, source-pose skinning agreement (maximum vertex error 1.37e-7 units), actual forearm deformation, grounded 1.8-unit height, culling bounds covering the character, URP texture references/data color space, repeat-import mesh GUID stability and no assigned gameplay/animation controller. Inspected front/back Unity renders and confirmed the textured helmet, beard, axe, shield and clothing. No gameplay encounter was added or tested. Helpers, report and renders remain in `C:\Users\Keith\Documents\Codex\2026-12-03\wor\work\DtNP-verify`; resync before reuse. Deployment was verified by file hashes.

## Dark Elf industrial opening (2026-12-03)

- Both Santa scenes start with exactly Santa and one Dark Elf character (the imported Evil Dwarf), plus three non-character top hat portals. No snowmen, allied workers or enemy structures exist at the start; portals wait 20 seconds by default. Original snowman scene objects are disabled only in the Santa encounter; original source scenes/prefabs are retained. Santa can still order his optional free outposts; their builders appear only on an order.
- `DarkElfIndustry` uses `Resources/Enemies/DarkElf.prefab`, a derivative of the unchanged imported source. He runs at 12 units/second (Santa sprints at 6), flees within 10 units until at least 16 units away, and resumes interrupted work. He has no damageable target/health component: weapon immunity deliberately guarantees the requested unkillable antagonist. There is no enemy defeat/win condition yet.
- A separate zero-start enemy wallet pays actual costs. He physically cuts seven available pines (2.5 seconds each, +10 wood), builds the stone mine for 30 wood (8 seconds), mines four 10-stone batches (5 seconds each), builds the coal mine for 40 wood (8 seconds), mines four 5-coal batches (5 seconds each), and builds the press for 40 stone + 20 coal (12 seconds). All durations exclude travel/evasion. He then works at the coal mine to sustain production. Santa's balances are not credited or debited by enemy jobs.
- Building sites: stone mine (25,0,8), coal mine (25,0,-24), press (0,0,28), grounded on terrain. Mines reserve small permanently cleared footprints. The press has a permanent 14-unit-radius clearing and a 12-unit-wide southbound exit corridor (X -6 to 6, Z -5 to 28). Full mature renderer/branch-collider bounds are considered to exclude overhangs, not just trunk positions. These reserved pines are disabled before harvest registration and never credited as wood or regrown; clearance is rechecked before press construction. Actual harvested trees use the shared felling/stump/regrowth system via a currency-neutral `Fell(Vector3)` overload; Santa's existing overload still credits him once.
- Snowmen face south and emerge only at the press chute outlet (local Z -3.1); the outlet and three units of forward travel must be unobstructed. Occupied/blocked outlets wait without shifting the spawn position or charging coal. The press remains at (0,0,28), with the existing tree-free clearing/lane.
- Each finished press output burns 2 coal, at a default 12-second cycle. Construction's 20 coal is spent separately. Paused, unfueled, full/zero-cap or obstructed production makes no snowman and burns no coal. Increasing the population cap does not spawn anything automatically. Defeated slots require both interval eligibility and a new paid production cycle. `RespawnSeconds` is retained as the internal interval property; the player-facing slider is now **Press cycle**.
- The stone mine uses the supplied `Stone Mine.glb` (see the current mesh/animation section above); the coal mine retains its stone/timber portal, cart rails and resource cart. The press is a whimsical chunky stone-and-brass snowman mould with hopper, piston/ram, spinning flywheel, furnace, coal bunker, boiler and chimney steam. The imported stone mine rises/rotates with dust; the coal mine and press retain progressive piece reveals. All become solid only at completion. Machinery stops when unfueled, capped or paused. No additional art/render dependencies were installed.
- Original generic **DarkElfIdle**, **DarkElfRun** and **DarkElfBuildMine** clips target the source joint transforms directly, with a generic Avatar/controller and root motion off. Axe-working motion is reused for chopping, mining and construction. They do not depend on Humanoid retargeting. The skeleton's nonstandard left leg remains named Extra_18/Extra_19; do not rename/rebuild its hierarchy casually. Regenerate only with Tools > Defend the North Pole > Build Dark Elf Industry Assets; it owns the derived prefab, clips and controller and retains their GUIDs.
- F2 settings have Snowmen, Dark Elf, General and Top hats tabs; Dark Elf is selected initially. His tab shows task, separate balances, progress, costs, output count and Find Dark Elf on camera. The tab scrolls in short Game views. Purple on the minimap marks him; blue marks the completed press only. The shared panel pointer guard covers the new tab. Enemy pause freezes his tasks and factory alongside snowmen; Santa and allied outposts continue.
- Fresh verification on 2026-12-03: `DarkElfChecks` passed in both Santa scenes in synchronized isolated Unity 6000.6.8f1 (exit code 0), with a final Santa-scene rerun after UI changes. Checks drove actual CharacterController routes/trees/jobs through the complete paid chain, asserted exact starting characters/no free spawns, seven real tree fells, independent resource accounting, build/mining prerequisites and costs, three paid live snowmen, zero/full cap and raising-cap behavior, blocked-output/no-fuel-charge behavior, paused work/fuel/production, faster-than-Santa evasion and a bazooka impact leaving the protected actor alive. Generic clips deformed over 500 vertices and the live Animator entered Running and Building/mining states.
- Historical press-exit verification on 2026-12-03 (before replacing the offset pads with a single chute outlet): `PressExitChecks` passed in both Santa scenes in isolated Unity 6000.6.8f1 (exit code 0). Ran the complete seven-tree/mine/press chain with unchanged costs at the new site, checked 70 physical capsule samples along the lane and absence of pine colliders within the apron, produced four paid snowmen within the bounded front pads, and confirmed every snowman advanced more than four units south using its actual AI and CharacterController. The lane remained clear after accelerated tree regrowth. Blocking the entire apron refused production rather than falling back to the forest. These were headless gameplay/physics checks; no new UI or art was added. The known Unity Search indexing exception appeared separately from the passing checks. Helpers/reports remain in the current external verification copy and the active chat work/press-exits folder; deployment was hash-checked. Restart Play to recreate the relocated press and reserved clearings.
- Single-outlet correction on 2026-12-03: removed the 30 offset spawn pads and moved the press output from local Z -5.2 to -3.1 at its front lip, with a short visible chute. Existing collision, three-unit egress, fuel, population, pause and Santa-distance checks remain. Source changes and copied-file hashes were checked; the user explicitly plans to gameplay-test this move, so no new Unity gameplay run is claimed. Restart Play to recreate the output/chute.
- Used the computer-use skill to inspect the rendered verification Editor running on normal time: saw axe work at the stone mine, running to the coal mine, readable Dark Elf resource/cost/status controls, the finished operating press with turning machinery/steam, and eight manufactured snowmen. Switched to Snowmen and clicked Pause snowmen, confirming Resume snowmen state and paused machinery. Final label contrast, initial tab and idle-steam visibility were source/compile and headless verified after that UI inspection. The existing Unity Search indexing exception appeared separately from passing game checks.
- The prior 14-enemy/four-beacon and immediate population-fill tests above are historical and must be adapted before reuse. Current helpers/logs and preview renders remain outside the source under `C:\Users\Keith\Documents\Codex\2026-12-03\wor\work\DtNP-verify` and the active chat's `work/dark-elf`. This verifies the new chain, not a full rerun of Santa's original fort/weapon suites. No scene assets, source-model GUIDs or build settings were changed. Deployment is hash-checked. Restart Play in the main Editor to get the new opening; existing standalone builds need rebuilding.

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
- `Imported/SantaImportedAvatar.asset` — current Humanoid avatar for the supplied GLB. The original avatar is preserved as history.
- `SantaHumanMotions.controller` — imported locomotion/jump controller.
- `Imported/SantaImportedMesh.asset`, `SantaLowerClothing.asset` and materials — current appearance. The refined mesh/materials are preserved as the previous appearance.
- Original meshes, authored clips/controller, and completion-marker text files remain as development history. Their existence does not mean they are the currently used assets.

Imported animations live under `Assets/Kevin Iglesias/Human Animations`. Preserve their `.meta` files and references. Do not delete or regenerate the imported packs as a routine cleanup.

## Supplied Santa mesh replacement (2026-12-03)

- The playable `FatherChristmas.prefab` uses the supplied `Downloads/santa.glb`, preserved byte-for-byte under `Assets/Characters/Santa/Imported/Source` with source textures, rig data, source-pose evaluation and a SHA-256/count manifest. The supplied GLB contains 24,646 vertices / 29,493 triangles. Its upper body, launcher and boots retain their source geometry/UVs. The playable source mesh renders 27,147 triangles; a 600-vertex / 960-triangle skinned lower-clothing mesh replaces incomplete trousers/cuffs exposed by locomotion (28,107 rendered triangles combined). No glTF package, scene or build-settings change is required. Previous meshes, materials, avatar and animations remain available.
- The source has no animation clips. Its left hand is fused to the coat and its automatic arm weights pull nearby clothing/head vertices when independently reposed. The playable conversion deliberately preserves the complete upper-body firing pose, including the modeled launcher and left hand on hip. Closed replacement trousers/cuffs use smooth hip/knee transitions on a valid Humanoid rig; the retained boots follow the foot bones; the existing idle/walk/run/jump controller drives the legs with root motion off. This is not a separately animated-arm conversion.
- `SantaImportedVisual` owns the supplied visual's aiming and calibrated barrel/muzzle data. Aiming turns/leans the entire visual together, preserving the fused source pose and avoiding a deformation seam at the coat hem. The collider and movement root stay upright. The source barrel is angled relative to the body, so stationary facing uses this prefab's calibrated stance (about -12.6 degrees) rather than the legacy 48-degree stance. Moving still has priority over root facing.
- `BazookaVisual.Create` detects `SantaImportedVisual` and creates only one weapon/muzzle root; the visible launcher is already in the character mesh. It does not add a second procedural tube. Legacy Santa prefabs continue to use the original generated bazooka and two-arm IK path. `SantaWeaponPose.StanceAngle` supplies the appropriate stance to `SantaBazooka`.
- The combined asset visual is normalized to 2.24 units high in its source pose (runtime actor scale now presents Santa at 2.55 units), with rest feet at Y=0 and the source hips centered horizontally. The CharacterController, prefab root/Animator/renderer IDs, existing controller references, input, projectile damage/speed/lifetime and audio are retained. URP/Lit uses original base color and repacked metallic/smoothness.
- Regeneration for this exact source: `python Tools/Art/extract_santa.py <santa.glb> Assets/Characters/Santa/Imported/Source`, then Tools > Defend the North Pole > Import Supplied Santa Mesh. The explicit native importer preserves generated asset GUIDs. Barrel calibration is specific to this file; inspect renders and recalibrate if changing the source asset. No Blender or new Unity package is needed at runtime or for this final import path. Generated lower clothing/material assets are maintained by the same importer.
- Fresh preparation verification on 2026-12-03: Unity 6000.6.8f1 compiled the isolated project. The asset checks passed valid Humanoid, internal bones/bind matrices, 2.24-unit grounded source mesh, source textures and real animation deformation. Santa scene checks exercised queued-turn firing, actual rocket trajectory, movement priority, 96 locomotion/facing/elevation poses, rigid preservation of the supplied upper pose, one visible launcher, modeled-barrel/muzzle alignment and weapon/audio hooks. Neutral and idle/walk/run/jump renders were inspected. This does not establish arbitrary independent-arm animation or a rendered frame-rate benchmark. The known Unity Search indexing exception recurred separately from the passing checks. See the packaged per-scene reports for exact run results.
- Deployed on 2026-12-03 after user authorization: 42 prepared files were copied into `P:\git\DtNP` with preflight conflict checks, external backups and SHA-256 verification. The current game (including the concurrent Dark Elf changes) was then synchronized into the unique isolated Santa copy for integration checks, without rerunning the art generator. `CurrentSantaChecks` passed in both Santa scenes: current one-Dark-Elf/zero-snowmen startup, valid deployed Humanoid/source textures, one modeled launcher, queued-turn and moving fire with actual rocket trajectory, 96 locomotion/heading/elevation poses per scene, preserved upper pose, modeled barrel alignment and generated lower-clothing deformation. Maximum checked lower-body triangle edge was 0.1721 units. The existing Unity Search indexing exception appeared independently of passing checks. This was headless gameplay plus direct Unity renders; the full Dark Elf production chain and standalone executable were not rebuilt/retested. Restart Play to load the replacement. Helpers/logs remain in the unique preparation copy; deployment reports/backups are in this chat's outputs. The supplied upper pose is preserved by design; general arm animation would require further manual remeshing/rigging.

## Bazooka attachment, aiming and damage

- Current supplied Santa behavior is described above. The historical generated Santa remains available and uses the procedural hollow barrel, brass bands, receiver, grips and shoulder rest. Its `SantaWeaponPose` path maintains the original 48-degree stance, shoulder offset 0.33, support palm (-0.34, -0.205, 0.50) and trigger palm (0, -0.30, 0.12), with two-bone arm solving and head direction. Those are legacy-fit coordinates, not the supplied model's barrel calibration.
- Execution order remains `SantaWeaponPose` at 200, `SantaBazooka` at 250. Bazooka aiming resolves in LateUpdate after camera/Animator updates, turns a stationary body, reapplies the visual pose and samples the current muzzle on emission. Shots wait until the movement/body facing is within four degrees of the intended stance. A short click queues for at most 0.4 seconds; held fire keeps requesting shots. UI, harvesting and invalid input cancel pending shots; cooldown starts on emission.
- `SnowRocket` travels at 22 units/second, sphere-casts, has a four-second lifetime and a 1.6-unit splash radius. Damage is deduplicated per snowman and checked for cover. Weapon objects/projectiles retain their existing layer/raycast rules. When not aiming, mouse position does not continuously turn Santa.

## Weapon sounds and background music (2026-12-03)

- `NorthPoleCombat` creates `NorthPoleAudio` in Santa scenes. It loads original generated WAV assets from `Assets/Resources/NorthPoleAudio`: Bazooka (0.65-second bass/air whoosh), Cannon (0.46-second thump/metallic transient), Carrot (0.24-second high pew), BazookaHit (0.8-second low impact), CannonHit (0.45-second icy crack/thump), CarrotHit (0.16-second tick/pop), and WinterPatrol (40-second original stereo bell/pad/bass loop).
- Successful bazooka, cannon and carrot emissions each invoke their distinct launch clip. Each type has its own separate collision/impact clip. SnowRocket retains the bazooka/cannon type through Launch, and Explode emits its matching impact once; SnowmanNose emits the carrot impact on any solid hit. Timeout/despawn is silent. Do not play firing sounds for blocked/cooldown/rejected shots. Music loops on a separate 2D source; the existing main-camera AudioListener is reused.
- Effects use a 16-source pool, screen-relative stereo pan and horizontal distance from the RTS focus, so the elevated camera does not make shots inaudible through 3D distance rolloff. Carrot audio is rate-limited to one onset per 0.07 seconds for large crowds; it cannot steal an occupied bazooka/cannon voice. Aggregate voice gain is bounded to preserve mix headroom.
- General settings add exactly two audio sliders: Music volume (default 18%) and Sound effects (default 70%), independently adjustable to zero. The single effects slider controls all six weapon launch/impact sounds; no per-weapon audio sliders are added. The existing tree-regrowth control stays in General. Values reset each Play session. Enemy pause does not pause background music.
- WAVs are original synthesis with no downloaded recordings. `Tools/Audio/generate_audio.py` recreates them using only Python's standard library; run it from the project or pass an output directory. Keep audio `.meta` GUIDs stable when regenerating clips. `Assets/Resources/NorthPoleAudio/Synthesis.json` records durations, waveform RMS and hashes.
- Fresh checks on 2026-12-03: `AimAudioChecks` passed in both Santa scenes for 180-degree queued-click turns, no early old-direction shot, actual projectile travel along the new muzzle, moving-turn gating, hand contact, distinct non-silent sound clips and real bazooka/cannon/carrot firing hooks, looping music configuration, one listener, mute/volume setters and bounded carrot voice bursts. Further checks covered idle/walk/run/jump, eight headings and low/level/high aim (96 poses) with hand-contact and head/arm barrel-core clearance.
- Used the computer-use skill to inspect the General volume controls in the actual verification Editor. Runtime logging confirmed the music AudioSource playing with loop enabled. This establishes playback state and signal data; physical speaker output was not assessed. The known Unity Search indexing exception recurred separately from passing gameplay checks. Helpers/logs remain in the current scratch verification copy and its parent.
- Impact extension verification: `ImpactAudioChecks` passed actual bazooka, cannon and carrot collisions, exactly one matching impact cue per projectile type, silent expiry, six unique non-silent launch/hit clips and independent music/effects controls. The final 96-pose aiming/barrel-clearance suite passed in both Santa scenes after raising the mount; all runs exited with code 0. Music playback state and audio sliders were also checked in the rendered verification Editor; physical speaker output was not assessed.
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

Prototype limits: Santa's outpost construction is free; the Dark Elf pays the mine and press costs described above. Wood gathering and wood/stone/coal balances are implemented. There is no save/load, building damage, build cancellation, production queue or full RTS unit-order system. Construction state resets on leaving Play mode. Worker travel uses direct routes through the designed clearings, not a general NavMesh/pathfinding system.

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
| `SantaWeaponPose.cs` | Supplied-visual aiming dispatch and preserved legacy shoulder/arm IK. |
| `SantaImportedVisual.cs` | Intact supplied pose, visual aiming and modeled-launcher muzzle calibration. |
| `BazookaVisual.cs` | Single runtime weapon geometry, grips, muzzle and owned resource cleanup. |
| NorthPoleAudio.cs | Distinct firing effects, looping music, bounded voices and volume controls. |
| SnowRocket.cs | Projectile movement, impacts, splash and obstruction-aware damage. |
| `SnowmanPlayer.cs` | Preserved snowman player controls. |
| `SnowmanFollowCamera.cs` | Preserved legacy snowman follow/orbit/zoom and camera collision. |
| `NorthPoleRtsCamera.cs` | Santa overhead orthographic camera, follow/recenter, pan, rotation and zoom. |
| `NorthPoleMinimap.cs` | Full-world overview, live markers, camera footprint and click-to-inspect controls. |
| `SnowmanTarget.cs` | Target health, health bars and defeat. |
| `NorthPoleCombat.cs` | Enemy encounter startup, tree collision improvements and Santa weapon setup. |
| `SnowmanEnemyGame.cs` | Initially empty capped enemy slots, paid press-output gating, slot eligibility and live settings. |
| `DarkElfIndustry.cs` | Protected fast antagonist, evasion, separate economy, tree/mine/build jobs, press fuel and status tab. |
| `DarkElfNavigator.cs` | Terrain-grounded A* routes and CharacterController movement around solid obstacles. |
| `DarkElfStructure.cs` | Runtime mine prefab selection and stone/brass snowman press, construction reveal, collisions and machinery animation. |
| `BuildingEmergence.cs` | Reusable whole-building rise/turn reveal, orbital dust and completion collision. |
| `SnowmanEnemy.cs` | Individual pursuit/wandering, local obstacle steering and nose attacks. |
| `SnowmanNose.cs` | Shared carrot/spinning-hat projectiles, obstruction checks and damage to Santa. |
| `TopHatAttack.cs` | Squash/duplicate/grow/stack/launch animation of the supplied hat. |
| `TopHatSnowmanSpawns.cs` | Independent timed portals, clear placement, population and settings. |
| SantaResources.cs | Session wood/stone/coal balances, wood credit, spending validation and currency HUD. |
| SantaHarvesting.cs | Nearby-tree targeting, R-held chop progress, reach and obstacle checks. |
| HarvestableTree.cs | Falling, stump, regrowth timing/animation and collider safety. |
| SantaHealth.cs | Player health, hit feedback and return to start on knockout. |
| `BaseBuilding/BaseBuildingGame.cs` | Runtime building startup, site markers/clearings, selection and construction UI. |
| `BaseBuilding/FortBaseSite.cs` | Site prerequisites/state, jobs, wall layout, corner igloos and upgrades. |
| `BaseBuilding/ElfBuilder.cs` | Worker travel, facing, crafting state and hammer visibility. |
| `BaseBuilding/ConstructionReveal.cs` | Progressive visual assembly and collider activation. |
| `BaseBuilding/FortCannon.cs` | Automatic roof-cannon targeting and fire. |
| `BaseBuilding/NorthPoleBaseKit.cs` | ScriptableObject holding prefab/material references. |

## Editor generation tools

`Assets/Editor` contains the generation/migration history:

- `NorthPoleSetup.cs` â€” original pine, forest and lighting generation.
- `SnowmanLevelSetup.cs` â€” snowman and exploration scene generation.
- `SantaSetup.cs` â€” original Santa creation; decorative launcher generation was removed.
- `UpgradeRendering.cs` â€” URP assignment and material conversion.
- `SantaHumanAnimations.cs` â€” Humanoid conversion and imported animation hookup.
- `SantaRefinement.cs` â€” previous procedural mesh generation and preview rendering.
- `DarkElfIndustryAssets.cs` â€” explicit generation of source-rig generic idle/run/build clips, Animator/Avatar and the derived Dark Elf Resources prefab; preserves generated GUIDs.
- `BaseBuildingAssets.cs` â€” igloo, wall, cannon, elf, crafting controller, resource kit and starter scene generation.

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
- You can use the `computer-use:computer-use` skill to inspect and interact with the actual running game in Unity. Read its SKILL.md and required computer-use documentation first, then select the exact verification window through the supported APIs. Prefer a separate, current verification copy. Visually check bars, settings tabs/sliders/buttons and gameplay rather than relying only on headless tests; interact with controls to confirm they work. The installed skill is `C:\Users\Keith\.codex\plugins\cache\openai-bundled\computer-use\26.1123.101703\skills\computer-use\SKILL.md` (discover the current available version if this path changes).
- Run checks appropriate to the feature. For character/weapon changes, verify movement-facing, hand contact and barrel clearance through locomotion and aim extremes. For construction changes, play the full prerequisite chain and physically traverse doors/gates.
- Do not claim that a warning/error is fixed based only on edited source, or that tests were run today when citing the historical reports above.
- Update this file when behaviour, controls, assets, dependencies or known limitations change.

## Original chat artifacts (optional reference)

External previews and guides were saved under `C:\Users\Keith\Documents\Codex\2026-11-06\ca\outputs`, including tree/Santa-era character previews, `Santa-shoulder-mounted.png`, `North-Pole-fort.png`, `Elf-builder.png`, `Elf-crafting.png` and `Base-building-guide.txt`. These are previews/documentation, not imported runtime dependencies. Some earlier character images show superseded model/weapon arrangements; use the project assets as the current reference.
