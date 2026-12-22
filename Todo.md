# Defend the North Pole — ordered implementation plan

Created: 20 December 2026. Updated: 21 December 2026. Status: implementation in progress; completed work is recorded below.

The aim is a Christmas strategy game where you can fight as your commander, build an economy and command an army. First make the current game accessible, finishable and reliable on two PCs. Then expand its strategy, worlds and stories. Every numbered step should leave a playable build.

The original plan followed a source review of the project, settings, player instructions and handoff. Subsequent implementation and local verification are recorded in the affected steps and completion record. Physical touchscreen and two-PC acceptance checks remain pending; simulated input and headless layout checks do not replace them.

## Decisions to clarify

Questions have been raised in the chat. The first new faction is now selected: **Option 2, the Snow Queen's Court, including a unicorn**. The other choices below remain provisional until answered.

| Decision | Current choice or working assumption | Affects |
| --- | --- | --- |
| Commander death | Ship a simple commander-defeat mode first; later add respawning while the headquarters survives. Keep both selectable. | Steps 3, 13, 23 |
| Multiplayer reach | First prove two physical Windows PCs on one LAN; make easier internet joining a separate milestone. | Steps 4, 27 |
| Touch platform | Windows touchscreen PC/tablet first. Android/iPad support would require its own builds, performance and device verification. | Steps 2, 5, 21 |
| Hero versus RTS control | Retain direct hero control; add an explicit Army mode for selection and orders. | Steps 5, 11, 12 |
| Campaign format | Begin with authored story missions; add a territory campaign after that works. | Steps 22, 23, 25 |
| First new faction | **Selected: Snow Queen's Court**, led by Queen Isolde. **A playable unicorn is required in its first release.** Toyroom Brigade becomes an optional later faction. | Steps 24–26 |

## What the original review found

| Area | Current evidence | Planning implication |
| --- | --- | --- |
| Match endings | [SantaHealth](Assets/Scripts/SantaHealth.cs) immediately restores Santa after zero health. [SnowRocket](Assets/Scripts/SnowRocket.cs) damages `SnowmanTarget`; [DarkElfIndustry](Assets/Scripts/DarkElfIndustry.cs) has no equivalent health/death path. | Both sides need explicit defeat rules, a damage path and a shared result screen. Simply removing dwarf protection is insufficient. |
| Host choice | [NorthPoleNetwork](Assets/Scripts/Networking/NorthPoleNetwork.cs) and [NorthPoleHome](Assets/Scripts/NorthPoleHome.cs) explicitly associate host with Santa and client with Evil Dwarf. Remote input and placement messages are dwarf-specific. | A character dropdown alone will not work. Player identity must be separated from faction and connection role. |
| Mirror matches | `DarkElfIndustry.Instance`, `BaseBuildingGame.Instance`, one Santa reference and character-specific enemy targeting assume one of each faction. | Two Santas/two dwarfs need separate owners, wallets, production, targeting and cameras. |
| Touch | Implemented runtime uGUI menus/gameplay controls, shared pointer ownership, touch movement/actions, software connection keyboard and camera gestures. Local simulated-input and headless checks passed; physical Yoga validation remains pending. | Finish handedness/training work and verify the full physical-device acceptance route. Keep Input System-only handling. |
| Dwarf wealth | [SantaResources](Assets/Scripts/SantaResources.cs) already draws a small wood/stone/coal panel for the dwarf, and networking sends those balances. Santa has a much larger styled wealth/workforce panel. | Improve the existing dwarf display and verify the joining PC; do not assume its data is wholly missing. |
| Workers | The initial helper now collects wood. Confirming a valid affordable plan with no builders recruits the nearest eligible helper; zero-igloo house-only plans work. | Automatic return to the previous role, a toggle, manual job locks and queued resource/availability retries remain Step 6 follow-ups. |
| Workshop | [FortBaseSite](Assets/Scripts/BaseBuilding/FortBaseSite.cs) constructs the workshop and records completion; it has no workshop production/research queue. | The workshop is an excellent place for new gameplay, but needs production systems. |
| Economy | Santa has wood and collectible pixie dust; stone/coal are present in the currency enum. Dwarf balances live separately in `DarkElfIndustry`. Dust currently has no recipe. | Give existing resources useful spending choices before adding many more. |
| Terrain | [NorthPoleLandscape](Assets/Scripts/NorthPoleLandscape.cs) generates a fixed 440-metre landscape. Clearings, dwarf industry sites, navigation bounds and minimap mapping contain fixed assumptions. The two enabled Santa scenes are not a general level system. | Introduce map definitions and remove coordinate assumptions before producing many terrains or a level designer. |
| Army control | Snowmen seek the encounter's Santa; cannons seek snowman targets. Helpers accept individual job roles. There is no complete army-selection/order system. | Build ownership-aware combat and individual orders before group commands. |
| Verification | Useful checks exist under `Tools/Art`, often intended for scratch projects. Several recent worker/art changes have limited or partial verification. | Reuse relevant checks, update old assumptions, and require actual touch/two-PC evidence for those claims. |

## How to keep the project playable

- Deliver one step at a time in a small change. A step can contain several small changes; each must keep the last supported game mode working.
- Retain the last verified complete Windows build. Add new systems behind explicit match modes or content options until their acceptance gate passes.
- Keep the original scenes, snowman character, showreels, supplied model files and Unity asset GUIDs. Do not rerun old scene generators as a shortcut.
- Extend the existing host-authoritative network. Adapt working systems incrementally; avoid replacing networking, UI, combat and construction together.
- Every gameplay feature must work for a remote owner as well as the host. Validate costs, ownership, cooldowns, targets and outcomes on the host.
- Test the relevant solo modes and both Santa scenes until the map system replaces that requirement. For networking changes, use both host/client assignments when available. For touch changes, use a real touchscreen as well as simulated input.
- A release gate includes a complete play session, readable UI, no blocking exceptions and a distributable build. Compilation alone does not pass it.
- Update `Instructions.md`, the relevant `AGENTS.md` sections and the construction guide when implemented behaviour changes. Keep proposals here until they are delivered.
- Update this file as work is completed. Use `Step N (done) — Title` for a fully completed step, and `Step N (partial) — Title` while any of its stated work or acceptance checks remain. Within a partial step, mark completed items `[x]` with `Step N.M (done)` labels; retain unfinished items as `[ ]`. Record date, actual checks, build location and limitations alongside completion. A local test result must not be recorded as physical-device or two-PC acceptance.

## Step 1 (partial) — Preserve a working baseline and reproduce the critical problems

**Priority: immediate. Depends on: nothing. Keep this bounded; it must not delay the first fixes.**

- [x] **Step 1.1 (done)** — Preserve the existing multiplayer release and record source/build versions without disturbing staged artwork.
- [x] **Step 1.2 (done)** — Establish the repeatable Home/start/host/join/movement/harvest/build/production/leave/solo smoke route in `Tools/Verification/SmokeRoute.md`.
- [x] **Step 1.3 (done)** — Reproduce the missing-EventSystem Start failure with simulated Input System touch in an untouched scratch copy.
- [ ] Reproduce the main-menu failure on the target touchscreen, recording Windows scaling, screen size, device and which controls respond. Include touch text entry into host address/port.
- [ ] Check the current worker/art changes in a current verification copy before treating old checks as a baseline. Reuse relevant `NetworkPeerChecks`, construction and input helpers rather than creating an unrelated test framework.

**Playable gate:** a known fallback build exists and the first touch failure has a reproducible description. Broader regression work continues alongside the next steps.

**Progress, 20 December 2026:** baseline manifests are in `baseline-before-menus` under the earlier touch evidence folder listed in the completion record. `BASELINE_TOUCH_HOME_FAILURE_REPRODUCED` records the simulated failure. Preserved fallback: `Builds/Windows-2026-12-19-Multiplayer`. Target-device reproduction/scaling and the complete current worker/art baseline remain open.

## Step 2 (partial) — Make the menus touchable and give Evil Dwarf a proper HUD

**Priority: immediate. Depends on: Step 1.**

- [x] **Step 2.1 (done)** — Implement native touch menus for Home, character choice, Start/Continue/Restart, Host/Join, connection cancellation, Return/Leave, settings and showreels; exercise them with queued touches.
- [x] **Step 2.2 (done)** — Use uGUI, `EventSystem` and `InputSystemUIInputModule` with shared input ownership and the existing Input System configuration.
- [x] **Step 2.3 (done)** — Add large controls, pressed/disabled states, scrolling, UI scaling and a built-in connection-field keyboard.
- [x] **Step 2.4 (done)** — Give Evil Dwarf a prominent wood/stone/coal, work-progress, owner and separate press/portal alive/cap display, including network snapshot fields. Add reserved spending/helpers when those later features arrive.
- [x] **Step 2.5 (done)** — Check simulated release, dragged-off cancellation, concurrent touch and UI/world separation through the existing touch suite.
- [x] **Step 2.6 (done)** — Fix Santa's clipped plan window with a pinned action footer and scrollbar; move the minimap top left and arrange Home/Settings/Camera/Follow in one top row.
- [ ] Verify physical target sizes, Windows scaling, rapid finger taps and the complete fingers-only host/join/failure/leave route on the Yoga. Recheck the remote HUD on two physical PCs.

**Playable gate:** start, join, leave and recover from a failed join using fingers only. The remote dwarf's balances update after chopping, mining and buying a building, without overlap at the target screen sizes.

**Progress, 20 December 2026:** implementation/local checks complete; the physical playable gate remains open. `TOUCH_MENU_ALL_OK` passed both Santa scenes, and `MENU_PLAYER_BUILD_OK` records the touch release build. `Builds/Windows-2026-12-20-Touch` predates the later HUD and worker refinements. The latest HUD refinement passed 288 headless layout cases at simulated sizes/scales; no physical screen result is claimed.

## Step 3 (partial) — Let Evil Dwarf be defeated and give matches a real ending

**Priority: immediate. Depends on: Steps 1–2.**

- [x] **Step 3.1 (done)** — Add a small shared damage/death contract, adapting existing Santa/snowman behaviour. Give Evil Dwarf health, readable damage feedback and a death state that stops movement, harvesting and new production commands.
- [x] **Step 3.2 (done)** — Route rockets, splash damage and cannon hits through it. Update touch targeting too: the current bazooka tap path recognises snowman targets. Dwarf must be targetable with a finger.
- [x] **Step 3.3 (done)** — Introduce **Commander Duel**: a defeated commander loses. Disable Santa's unconditional full-health recovery in this mode. Preserve the existing recovery behaviour in an explicitly named Sandbox mode.
- [x] **Step 3.4 (done)** — Give the player dwarf a short, telegraphed axe attack with range, cooldown and obstacle checks so he can directly fight Santa. Combat and chopping must be distinct actions; no damage from a harvesting animation alone.
- [x] **Step 3.5 (done)** — Rebalance the AI dwarf's 12 m/s evasion. Use a territory/leash and moments of commitment while working so he can be caught; immunity must not be replaced by endless running.
- [x] **Step 3.6 (done)** — Add host-owned match states: loading, playing, finished. Broadcast one result, winner and reason; stop combat/economy together. Show Victory/Defeat/Draw with Return Home and a two-player rematch agreement. Define simultaneous deaths as a draw.
- [x] **Step 3.7 (done)** — Resolve defeat before retiring the commander object, so snapshots, cameras and queued work cannot fail on a missing actor while the result is being sent.
- [x] **Step 3.8 (done)** — Distinguish surrender from connection failure. A dropped connection reports an interrupted match, rather than falsely claiming a combat victory.

- [ ] Complete the physical two-PC/finger acceptance route with this release, including readable result/factory controls and a full human-played win/loss/rematch.

**Playable gate:** complete a solo win and loss, and a network win and loss, with both PCs agreeing. No extra charges, spawns or damage occur after the result. Touch can hit the dwarf. A rematch starts cleanly.


**Progress, 21 December 2026:** all eight implementation substeps above are complete. Added Army helpers and per-house L1–L3 factory upgrades at the user's request, documented in Step 16.1 and `Instructions.md`. Unity 6000.6.8f1 compilation and standalone check/release builds passed. `DuelChecks` passed **192 assertions** across six headless process runs: 36 solo checks per scene, plus 39 host / 21 client checks per scene pair. Both Santa scenes passed solo victory/defeat/draw/replay/Sandbox, actual rocket and gumdrop hits, dwarf aim-ray targeting, exact upgrade costs/caps/newborn levels/retained existing levels, three volley sizes, axe windup/cooldown/cover/dodge, frozen results, network win/loss/draw/surrender, four rematches and interruption. The second network pair also loaded the host's base scene from the client's exploration startup. Final gameplay logs have no runtime exceptions. The test runner invokes gameplay entry points, uses configured combat positions and terminal damage in some outcome cases; it is not a complete human session or physical finger test.

Complete release: `Builds/Windows-2026-12-21-CommanderDuel`; distributable: `Builds/DefendTheNorthPole-CommanderDuel-Windows-2026-12-21.zip`. The packaged non-development executable passed a headless two-process start/handshake/disconnect smoke check; runtime test helpers are absent. Runtime sources match the verification copy. Prior release folders/ZIPs and staged artwork are preserved. Evidence: `C:/Users/Keith/.codex/visualizations/2026/12/21/01a298b7-c34d-7912-a31d-248018fc8ce7`, particularly `check-build-verified.log`, `solo-final.log`, `solo-base-final.log`, `network-*-final.log`, `release-build.log`, `release-smoke.json` and `release-files.json`. A known bindpose warning remains in client logs, also present in the prior touch-network baseline. No desktop control or rendered UI review was performed. Step 3 remains **partial solely at its physical two-PC/finger acceptance gate**; Step 4's LAN/performance/device work remains open.

## Step 4 — Prove the current two-player game on two physical PCs

**Priority: immediate. Depends on: Steps 2–3. Initially retains the existing faction assignments.**

- [ ] Run identical complete builds on two separate Windows PCs over LAN. Exercise hosting on PC A and then PC B, including different display scales and a touchscreen where available.
- [ ] Check harvesting, mining, rotated placement, construction, production, combat, result screens, independent cameras and resource displays. Test a sustained 30-minute session and several clean rematches.
- [ ] Add useful connection status: connecting/loading/ready, build identifier, host address, ping and a clear failure reason. Make copying/entering an address easy by touch.
- [ ] Measure initial sync size, ongoing traffic, queue growth and remote response during a representative forest/base/unit workload. Test controlled delay and connection interruption. Choose supported limits from evidence.
- [ ] Retain manual direct joining. Investigate firewall/address failures without changing the user's firewall/router automatically. Document the actual tested setup.

**Playable gate / Release A:** two people can start, finish and replay a LAN match on separate PCs. Local loopback or two processes on one PC does not satisfy this gate.

## Step 5 (partial) — Finish touch-only gameplay, not just touch menus

**Priority: immediate. Depends on: Steps 2–4.**

- [x] **Step 5.1 (done)** — Provide on-screen movement, attack/aim, held harvest/mine, run, jump, recenter and build/confirm/cancel controls, plus UI scale choices.
- [x] **Step 5.2 (done)** — Support world camera drag, pinch zoom, two-finger orbit and visible camera/placement rotation controls without keyboard modifiers.
- [x] **Step 5.3 (done)** — Capture each UI contact through release and share ownership with camera/targeting/selection/placement, including focus-loss cleanup.
- [x] **Step 5.4 (done)** — Support concurrent movement and a second-finger action through the existing gameplay/network input route.
- [x] **Step 5.5 (done)** — Move Santa base/worker/house controls, sliders, scrolling, minimap touch and showreels onto the native/shared input route.
- [ ] Add a handedness choice and verify the complete mouse/keyboard and physical multitouch routes on the target device.
- [ ] Add a short touch training area: move, pan, shoot a target, gather, rotate a building and confirm/cancel it.

**Playable gate:** play a complete match as each character with keyboard and mouse disconnected. Verify UI touches do not shoot, drags do not place, and two-finger gestures do not generate taps.

**Progress, 20 December 2026:** simulated touches passed movement/release, harvesting as both characters, helper/house roles, paid construction, aimed and second-finger shooting, camera gestures and accidental-placement guards. Latest panel layout checks passed separately. Handedness, the training area and complete physical-device/match acceptance remain open; match endings also depend on Step 3.

## Step 6 (partial) — Automatically recruit the first gingerbread builder

**Priority: early quality-of-life fix. Depends on: Steps 2 and 5; can be delivered earlier if isolated.**

- [x] **Step 6.1 (done)** — Start Santa's first gingerbread helper as a wood collector, including the empty-crew spawn retry.
- [x] **Step 6.2 (done)** — On accepted affordable plan confirmation, retain existing builders or convert exactly the nearest eligible available helper into a Builder and assign him to the site. The user's nearest-helper request supersedes the original-helper preference proposed here.
- [x] **Step 6.3 (done)** — Release the recruited helper's gathering target, skip workers assigned elsewhere or temporarily blocked from the site, and avoid charges/recruitment for invalid, unaffordable or completed plans. Repeated confirmation does not duplicate payment or crew.
- [x] **Step 6.4 (done)** — Add 0–4 igloo choices and house-only plans; zero igloos clears cannons and skips the first-igloo construction prerequisite. Existing manual role controls remain available.
- [ ] Add the explicit **Auto builder: On/Off** setting and temporary-role tracking so automatically recruited helpers return to their previous job after work finishes. Current recruited helpers remain Builders.
- [ ] Add explicit manual job locks and their status text. Existing active construction assignments are already protected from recruitment.
- [ ] Reevaluate automatic recruitment when resources arrive or a helper becomes available, beyond the current accepted-plan trigger. Unaffordable house plans currently require resources and confirmation again.
- [ ] Complete waiting explanations for resources, worker, blocked station/route, and an undo policy beyond the existing manual role override.

**Playable gate / Release B:** switch the first cookie to gathering, queue a plan and watch him gather enough wood, build and return to his prior job without intervention. Repeat with multiple sites, manual locks, pause and a blocked approach.

**Progress, 20 December 2026:** the user-requested startup, nearest-builder and zero-igloo behaviours are implemented. `HOUSE_PLAN_ALL_OK` passed 21 checks with simple test geometry, actual navigator/CharacterController travel and explicit scheduler ticks; the zero-choice UI check and 288 layout cases passed too. `wood-start-build.log` and `wood-start-checks.log` record the final startup refinement compile/build and retained recruitment checks. Full authored-scene startup and this broader automatic-return/queued-plan playable gate have not been run/passed.

## Step 7 (partial) — Separate player, faction, team and network role

**Priority: foundation for flexible matches. Depends on: Steps 3–6.**

- [x] **Step 7.1 (done)** — Introduce two match-owned player/team slots with independent faction, commander, wallet, workforce, production and starting position. Connection role no longer determines faction.
- [x] **Step 7.2 (done)** — Route Santa construction/helper/factory services and dwarf industry/press/portal services through their owning team. Keep local UI/camera entry points separate from authoritative service references.
- [x] **Step 7.3 (done)** — Use ownership for hostility, rockets/splash, gumdrops, carrots/hats, axes, cannons, helper selection and construction reservations. Replicate owner-aware minimap data.
- [x] **Step 7.4 (done)** — Add host-validated remote Santa firing, plans/extensions, helper jobs, house jobs/heating and factory upgrade requests, with a pending-request guard and acknowledgements. Preserve existing dwarf placement sequencing.
- [ ] Introduce stable gameplay entity IDs distinct from presentation graph IDs; current prototype Santa requests resolve live graph IDs and validate their owner.
- [ ] Introduce small faction/unit/building/upgrade definitions, separating static definitions from mutable match state.
- [ ] Generalise command sequencing/retry handling across future factions and perform the broader ownership/deposit regression and physical acceptance gate.

**Playable gate:** correct separate wallets, production and owner validation on both PCs. Local checks/build evidence is recorded with Steps 8–9 below; physical two-PC acceptance remains pending.

## Step 8 (partial) — Host as either Santa or Evil Dwarf

**Priority: core multiplayer. Depends on: Step 7.**

- [x] **Step 8.1 (done)** — Each PC chooses Santa or Evil Dwarf before Host/Join; negotiate immutable choices in the versioned handshake and retain them for rematches.
- [x] **Step 8.2 (done)** — Support a remote Santa's movement, jumping, aiming/firing, harvesting, helper selection/jobs, house jobs/heating, base plans/extensions and factory upgrades through the host.
- [x] **Step 8.3 (done)** — A hosting dwarf uses his own controls/economy. Both cameras and HUDs follow their local owner; construction continues while a local online Home menu is open.
- [ ] Add the broader setup room with player names, explicit ready states, spawn previews and agreed map/rules; changing rules clears readiness.
- [ ] Complete full human-played matches, construction, combat and rematches on two physical PCs, including touch input.

**Playable gate:** host-Santa/client-dwarf and host-dwarf/client-Santa work on separate PCs with full construction/combat/rematches.

## Step 9 (partial) — Santa versus Santa and Evil Dwarf versus Evil Dwarf

**Priority: core multiplayer. Depends on: Step 8.**

- [x] **Step 9.1 (done)** — Instantiate independent commanders, economies, workforces, buildings, press/portal populations and house upgrades for both current factions.
- [x] **Step 9.2 (done)** — Implement the user's requested screen-relative mirror palettes: own team original; opposing Santa dark grey including trousers, with grey beard/trim; opposing gingerbread much darker; opposing dwarf cloth/shield strongly red; opposing snowman hats/scarves black, including all normal-snowman green hat stripes and dark buttons. Each screen reverses ownership correctly. Mixed-faction and solo palettes remain original. This supersedes the proposed default blue/orange palette for this slice.
- [x] **Step 9.3 (done)** — Resolve attacks and match outcomes by owning player, including same-faction enemies; preserve choices and rebuild ownership on rematch. Show both commanders on the local minimap.
- [x] **Step 9.4 (done)** — Start both owners at zero resources in opposing spawn slots, with no free dwarf portals. Existing helpers belong to their Santa.
- [x] **Step 9.5 (done)** — Brighten gameplay illumination and add a screen-local OPPONENT badge/red foot ring for the opposing mirror-match dwarf, independent of model colour and without changing collision.
- [ ] Add optional player names, distinct banner emblems, selection/outlining options and minimap shapes for redundant identification; custom palettes/building flags remain later work.
- [x] **Step 9.6 (done)** — Inspect and save rendered host/client mirror views, including the final accessory corrections, for user review.
- [x] **Step 9.7 (done)** — Make both opposing normal-snowman buttons black, plus the opposing top-hat snowman's coat/sleeves and buttons. Completed 21 December 2026 using calibrated atlas masks and UV seam coverage. All 3,818 coat/button sample checks, Unity verification/release builds and all four packaged faction handshake/disconnect pairs passed. New release: `Builds/Windows-2026-12-21-SnowmanColours`; ZIP `Builds/DefendTheNorthPole-SnowmanColours-Windows-2026-12-21.zip`. Evidence: the `snowman-colours` subfolder under this session's evidence root. This follow-up has no fresh rendered/device acceptance; existing own/opponent gating is unchanged and user colour acceptance remains open.
- [ ] Complete user colour acceptance, a full human session and physical two-PC/touch checks for all four pairings; swap spawn sides for balance checks.

**Playable gate / Release C:** all four combinations on two PCs, including both mirrors, without shared wallets, stolen helpers, cross-owned production or ambiguous commanders.

**Progress, 21 December 2026:** the requested faction-choice/mirror slice and brighter illumination are implemented. `MirrorChecks` passed **312 network assertions** across all four pairings in both Santa scenes; the existing `DuelChecks` solo regression passed **72 assertions**, 36 per scene. Checks cover independent slots/wallets/cameras, no free portals, host-owned remote movement and construction costs, remote Santa factory upgrades, owner-aware splash, actual remote bazooka/axe attacks, input ownership, surrender outcomes and eight mutual rematches. Null graphics cannot validate Lit material pixels, so unavailable shader properties are excluded from those checks. Native rendered host/client views separately confirmed reciprocal palettes, grey Santa trousers/beard/trim, darker helpers, stronger red dwarf cloth/shield, black snowman accessories and the corrected opponent badge/ring. The final normal-snowman scarf/stripe/button correction was recaptured for review. Screenshots use controlled posed actors; they are not a complete human-played match.

Complete non-development release: `Builds/Windows-2026-12-21-FactionChoice-Final`; ZIP: `Builds/DefendTheNorthPole-FactionChoice-Final-Windows-2026-12-21.zip`. The final packaged release passed headless start/handshake/disconnect smoke checks for all four faction combinations. Runtime helpers are excluded, and runtime source/derived-texture hashes match the verification copy. Existing earlier releases and user-staged artwork are preserved. Evidence: `C:/Users/Keith/.codex/visualizations/2026/12/21/01a29908-8754-7ec0-9caf-00286806bf73`, including `pair-results-1797866859.json`, `solo-results.json`, `runtime-source-manifest-final.json`, `release-build-final.log`, `release-smoke.json`, `release-files.json` and the four `review-*` screenshot folders. A pre-existing client bindpose warning remains; no runtime exceptions appeared in the passing final gameplay/smoke runs. Physical two-PC/LAN, finger input, full human sessions, balance and broader lobby/identity work remain open. Steps 7–9 therefore remain partial at their broader roadmap/acceptance gates.

## Step 10 — Give Evil Dwarf a workforce and a useful opening

**Depends on: Steps 6–9.**

- [ ] Start with one **Coalcap Gnome**, a small soot-faced worker with a lantern helmet and oversized mittens. He chops, mines and builds; his active tool makes the job readable.
- [ ] Build the **Bunkhouse Kiln**, a crooked brick dormitory with glowing bunks, to recruit more workers. Give it a paid queue, population cap and output-clearance checks.
- [ ] Specialise later workers through equipment: **Pickpocket Prospector** carries a double-ended pick and works mines faster; **Boltbeard Mechanic** carries a huge spanner and repairs presses/turrets. These are trained roles, not three unrelated worker systems.
- [ ] Reuse job claims, travel, station arrival and auto-builder rules. Workers must physically arrive before producing resources or construction progress.
- [ ] Transition dwarf buildings to worker construction in the new skirmish rules. Preserve their current automatic emergence in Sandbox until the worker version passes. Put costs, timing and the starter worker in the match rules so openings remain reproducible.
- [ ] Give both sides idle-worker buttons, role counts, production queues and rally points. Tune the early economies using actual Santa/dwarf and mirror matches.

**Playable gate:** the dwarf can establish wood → stone/coal → press production through helpers while his commander fights elsewhere. No worker duplication, double collection or production without paid fuel.

## Step 11 — Select units and issue individual orders

**Depends on: Steps 7–10 and the touch input work.**

- [ ] Introduce explicit **Hero / Army** modes, with a visible indicator and a touch button. Army clicks/taps select and order; they must not also fire the hero's weapon.
- [ ] Start with select, move, stop, hold position, attack a target and gather/build for suitable workers. Add contextual action previews and clear “can't do that” feedback.
- [ ] Make gingerbread men damageable, with a working/combat state split. Keep a basic worker inexpensive; training as a guard must be an explicit choice.
- [ ] Give snowmen player orders that take priority over wandering/pursuit. Resolve targets by hostility rather than the encounter's single Santa reference.
- [ ] Reserve reachable destination space and react to newly built obstacles. Stop/replan blocked orders; show failures instead of silently losing commands.

**Playable gate:** on both host and client, select one owned unit, move it around a fort, attack an enemy and stop it. A worker can resume its job. Enemy units cannot be ordered.

## Step 12 — Command groups of snowmen and gingerbread men

**Depends on: Step 11.**

- [ ] Add mouse drag-box selection, Shift add/remove and numbered control groups. For touch, provide a **Select group** mode with drag rectangle, unit-type selection and visible group slots; dragging normally still pans the camera.
- [ ] Support mixed groups, squad names and a selected-unit strip. Save/recall groups with touch buttons as well as keyboard shortcuts. Remove dead units cleanly.
- [ ] Add move, attack-move, focus fire, defend an area, escort, retreat and stance controls. Queue waypoints with a key or a visible touch toggle.
- [ ] Give destinations formation slots: line for ranged snowmen, loose formation against splash, column through gates. Use shared route information where useful, plus local avoidance. Do not send twenty units to the same coordinate.
- [ ] Prevent automatic work/AI from stealing a manual combat order. Provide **Resume work** for worker squads and an optional keep-formation toggle.

**Playable gate / Release D:** command a mixed group of roughly twenty units on two PCs through a narrow gate, around a new building and into combat. Verify selection, orders and group recall entirely by touch.

## Step 13 — Add destroyable headquarters and a deeper victory rule

**Depends on: Steps 3, 7 and 10–12.**

- [ ] Add a **Hearth Lodge** for Santa and **Dragon Furnace** for Evil Dwarf. Start with simple art using existing buildings/attachments. Each is a clear, damageable headquarters with team flags.
- [ ] Add **Fortress** rules: a defeated hero respawns after a visible delay while their headquarters survives; destroying the headquarters wins. Keep Commander Duel as the shorter mode. Give both sides a headquarters from the opening so death cannot cause an accidental no-base dead end.
- [ ] Add health, repair and destruction to economic/production buildings. Cancel attached jobs and release their claims/reservations safely. Define partial-construction refunds and queue refunds in one rule.
- [ ] Preserve safe, blocked-courtyard respawn handling. Remove unlimited fallback resurrection in competitive rules; show the exact respawn source/protection time.
- [ ] Prevent spawn camping with short protection and safe exits, not unlimited invulnerability. Test an inexpensive siege option so defended bases can eventually fall.

**Playable gate:** win by headquarters destruction, lose the commander repeatedly, destroy a busy press/house and repair a damaged building. Both PCs agree on health, refunds, respawns and the final outcome.

## Step 14 — Make the economy meaningful, including pixie dust and money

**Depends on: Steps 7, 10 and 13.**

- [ ] Consolidate transactions behind each player's wallet. Define multi-resource recipes, reserved versus available resources and exactly-once payment/refund.
- [ ] Keep **wood, stone and coal** as ordinary materials, and **pixie dust** as a scarce upgrade ingredient. Add Santa access to stone/coal through a quarry and charcoal kiln or trade; do not create recipes he cannot fund.
- [ ] Spend dust first on useful choices: lantern scouting, one equipment upgrade or repair supplies. Pixies remain roaming neutral resource sources; workers from either side can contest deposits.
- [ ] Introduce **Jingle Coins** as optional earned money from parcel deliveries and trade contracts. Spend coins on mercenaries, emergency supplies and special purchases. They are earned during a match, with no real-money purchases.
- [ ] Treat coffee, cookies, springs and ammunition as produced stock/charges rather than four more universal currencies. Show only relevant resources in the main HUD and a breakdown on demand.
- [ ] Add rates, shortage warnings and a transaction history. Start with conservative population/resource limits; tune costs from recorded opening times and combat outcomes.

**Playable gate:** every recipe has an obtainable input path, both factions can recover from a shortage, and no transaction grants or spends resources twice after a repeated network request.

## Step 15 — Turn Santa's Workshop into a production centre

**Depends on: Steps 11, 13–14.**

- [ ] Add a touch-friendly queue with recipes, costs, progress, cancel/refund, output capacity and rally point. Distinguish **Make equipment**, **Train unit**, **Build kit** and **Research**.
- [ ] Deliver these first recipes; unlock additional recipes one at a time:

| Product | Concrete use | Tradeoff |
| --- | --- | --- |
| Carpenter's Toolbelt | Faster construction/repair for a trained gingerbread builder | Worker remains a noncombat specialist |
| Peppermint Guard kit | Rolling-pin weapon and mint shield; trains a Gingerbread Guard | Uses a worker and production time |
| Parcel Mortar sled | Slow crewed artillery that throws bursting present boxes | Vulnerable at short range; limited sight |
| Lantern Backpack | Reveals a larger area and marks nearby dust | Utility choice instead of damage |
| Repair Cart | Carries a limited supply of patches for units/buildings | Must return to refill; can be intercepted |
| Coffee Shop kit | A handcart delivers materials for a placeable support building | Uses resources and builder time |
| Jinglebell Beacon | A deployable rally marker that broadcasts an ally-only warning | Visible and destroyable |

- [ ] Use the normal placement/worker system for building kits; a complete shop does not pop out of the workshop door. Equipment changes should be visible on the character.
- [ ] Give the dwarf an equivalent **Blackbell Forge** for snowman equipment, mechanics and siege tools. Different recipes, shared production plumbing.

**Playable gate:** make, cancel, equip and use one product from each supported category on either PC. A blocked doorway holds output without charging again or creating duplicates.

## Step 16 (partial) — Add attack upgrades that change tactics

**Depends on: Steps 12, 14–15. Numbers below are initial tuning proposals.**

- [x] **Step 16.1 (done)** — User-requested early slice (21 December 2026): Army gingerbread role, 1/2/3 gumdrop volleys and per-house factory upgrades for future helpers, with 100/150/200-percent wood/dust work rate. L2 costs 40 wood + 10 dust; L3 costs 80 wood + 25 dust. Broader research branches below remain planned. Verification is recorded under Step 3.

- [ ] Add two research tiers and a small choice of unit specialisations. Cap stacking, display exact effects and show research to the owning remote player. Decide whether each upgrade is faction-wide or per-unit in its definition.

| Unit | Upgrade or branch | Battlefield role and counterplay |
| --- | --- | --- |
| Carrot Snowman | **Packed Snow** armour or **Long Carrot** range | Durable line-holder or fragile ranged fighter; never both for free |
| Carrot Snowman | **Frostbite Nose** | Brief slowing hit with a reapply limit; no permanent stun chain |
| Top Hat Snowman | **Boomerang Brim** or **Hat Trick** | Returning piercing throw or three weaker hats; readable windup and lower single-target efficiency |
| Gingerbread Guard | **Peppermint Shield** | Blocks some frontal projectiles; flanking and splash still work |
| Gingerbread Slinger | **Gumdrop Scattershot** or **Icing Bolts** | Short-range crowd damage or slower long-range precision |
| Parcel Mortar crew | **Cracker Burst** | Stronger against structures, weak against moving units |
| Builder/Mechanic | **Field Repairs** | Repairs out of combat at a resource cost; cannot outheal concentrated fire |

- [ ] Add a **Frost Guard** as an optional Santa workshop unit: a friendly snowman with a mint-striped scarf and a defensive snowball attack. Dwarf snowmen keep the cheaper offensive production identity.
- [ ] Start with one upgrade per existing core unit, then add branches after useful counterplay appears. Keep the existing roof-cannon levels and show their combined damage/cost clearly.
- [ ] Add attack range indicators, hit feedback, ability cooldowns and a small combat sandbox for tuning equal-cost armies.

**Playable gate:** each upgrade has a visible, measurable effect and at least one practical counter. Basic unupgraded units remain useful; both peers agree on research and damage.

## Step 17 — Build the coffee-and-cookie support loop

**Depends on: Steps 13–16.**

- [ ] The Workshop makes a **Cocoa & Crumbs Café** construction kit. A gingerbread builder assembles a steaming coffee-pot-shaped kiosk with a biscuit awning, serving counter and team flag.
- [ ] The café makes limited batches using ordinary supplies/fuel. Keep ingredients abstract at first; show batch costs and remaining servings rather than adding a coffee-bean harvesting chain.
- [ ] **Coffee:** a temporary work/movement bonus, initially around +15% for 40 seconds. **Cookies:** a small out-of-combat repair/heal over time, with a separate icon. Tune both from play.
- [ ] Workers visit during idle time or on a **Take a break** order. A designated **Biscuit Butler** pushes a trolley to a squad rally point, making support mobile but vulnerable.
- [ ] One coffee effect and one cookie effect per unit; repeated visits refresh rather than multiply. No hidden permanent upgrades and no forced breaks during a player's urgent order.
- [ ] Give the dwarf **The Sooty Mug**, serving smoky espresso and rock buns to his workforce/snowmen, using the same bounded support system.

**Playable gate:** the shop materially helps a working or fighting group, reports consumption/buffs correctly on both PCs, and units do not abandon combat or clog the doorway endlessly.

## Step 18 — Add strategic opponents, scouting and alternative objectives

**Depends on: Steps 10–17.**

- [ ] Replace the current fixed build-chain/three-base-only AI with a small goal controller using the same legal commands as players: expand, gather, train, scout, defend, raid and attack headquarters.
- [ ] Add difficulty through decision speed, aggression and composition. Keep resource bonuses explicit if used. AI should not receive secret infinite currency.
- [ ] Add explored terrain and current visibility. Scouts and lanterns reveal enemies; last-seen buildings remain marked. Filter enemy state sent to a peer if hidden-information fairness is part of the mode; drawing fog alone is insufficient.
- [ ] Begin with vision blocked by range/terrain rules that are understandable and tested. Buildings, forests and weather can gain more detailed visibility effects later.
- [ ] Add **Parcel Run**: deliver three gift carts to a sleigh depot, and **Aurora Beacons**: hold two of three sites to fill a visible victory meter. All factions use identical objective rules in competitive play.
- [ ] Add under-attack/idle-worker alerts, location pings, rally flags, production hotkeys and a readable post-match summary.

**Playable gate / Release E:** solo opponents can actually win and lose on existing terrain. Two players can finish both objective modes. Hidden enemies cannot be selected/targeted from stale information.

## Step 19 — Introduce real map definitions and distinct terrains

**Depends on: Steps 7, 12–13 and 18.**

- [ ] Define maps with ID/version, bounds, terrain, walkability, spawn slots, build areas, resource deposits, neutral objectives, lighting and camera limits. Match setup selects a map; it does not assume the currently open scene is the level.
- [ ] Move fixed industry coordinates, `FortClearings`, navigation limits, minimap conversion and terrain queries behind the chosen map. Convert the existing landscape first and verify equivalent behaviour.
- [ ] Distribute the agreed map/seed from the host. Separate executable/content compatibility from a custom map's identity; reject a mismatch before playing. Keep simulation authoritative on the host rather than assuming independent terrain generation will agree.
- [ ] Build three maps first, then expand from this shortlist:

| Map | Terrain and strategic identity | Initial scope |
| --- | --- | --- |
| **Hearthwood Basin** | Existing rolling forest, two clear home areas, broad centre | Conversion and safest competitive baseline |
| **Frozen Ribbon River** | Winding frozen river, two crossings, rich resources on opposite banks | Fixed crossings first; breakable ice later |
| **Blackbell Quarry** | Dark stone terraces, snow ramps and coal-rich exposed centre | Clear ramps and several routes, not one siege bottleneck |
| **Gingerbread Vale** | Biscuit cliffs, icing streams and candy-cane groves | Later art expansion; ordinary materials retain familiar icons |
| **Moonveil Glade** | Moonlit pines, crystal outcrops, sheltered paths and a central moonwell | Built alongside the Snow Queen's Court |
| **Toyroom After Midnight** | Giant rug, block forts, railway bridges and a castle under a bed | Optional later toy-faction expansion |
| **Aurora Archipelago** | Small snowy islands linked by gift bridges | Later logistics map; avoid requiring boats initially |

**Playable gate:** both original faction pairings and mirrors work on the first three maps, including group navigation, placement foundations, respawn, AI and minimap alignment. Check starting resource access from both spawn slots.

## Step 20 — Make a Unity level-design tool and validate maps

**Depends on: Step 19. This is the authoring foundation for the player-facing designer in Step 21.**

- [ ] Add **Tools → Defend the North Pole → Level Designer** with map creation, terrain/prop brushes, spawn slots, resource patches, objective markers and build-zone previews.
- [ ] Show routes, slope/buildability, collision footprints and production exits. Provide copy/mirror placement, snapping, undo/redo and play-from-here.
- [ ] Validate reachable headquarters, at least two viable exits, mine access, initial resource fairness, legal spawn capsules, disconnected objectives and trees in reserved routes. Return warnings with clickable locations.
- [ ] Save versioned map data and thumbnails, preserving existing scenes. Publish three internal templates: balanced duel, valley escort and wave defence.

**Playable gate:** create a new balanced two-player map without changing C#; save, reopen and play it on two PCs. A deliberately blocked/unfair map produces useful validation feedback.

## Step 21 — Deliver a level designer inside the game

**Depends on: Steps 2, 5 and 19–20.**

- [ ] Add Home → **Create a Level**, usable with touch or mouse. First release uses terrain presets plus stamp/erase tools for hills, trees, rocks, mines, bridges, buildings and spawn/objective markers.
- [ ] Include drag rotation, scale limits, brush size, visible undo/redo, save-as, preview and a **Test level** button that returns to editing with the design intact.
- [ ] Start with allowlisted project assets; custom images/GLBs go through the developer art pipeline rather than arbitrary runtime asset imports. Use a small versioned data file with size/object limits, not executable scripts.
- [ ] Save locally and support manual map export/import. Show a thumbnail, author name if supplied, player count and validation status. Joining players must receive or explicitly import the exact map and acknowledge it before starting.
- [ ] Reuse the map validator and add touch placement precision tools. Keep the first designer focused on playable terrain and skirmishes; advanced sculpting and mission scripting follow after it is reliable.

**Playable gate / Release F:** create, edit, save, reopen and play a custom map, then share it with the second PC and finish a match. Editing and play-testing must not corrupt either the map or the existing game session.

## Step 22 — Add saves, checkpoints and a mission framework

**Depends on: Steps 7, 13, 18–20. Scheduled after Step 21 by default, but single-player saves and campaigns do not require the in-game designer.**

- [ ] Save single-player state using stable IDs: map version, ownership, health, resources, queues, research, worker jobs, groups, objectives and mission variables. Define compatibility/migration rules and a clear unsupported-save message.
- [ ] Add quicksave/autosave and checkpoints with safe atomic replacement and a previous-save fallback. Test loading while jobs are active, not just an empty map.
- [ ] Build declarative mission objectives and triggers: visit, build, escort, survive, capture, destroy, timed choice and dialogue. Use validated actions, not arbitrary code in imported maps.
- [ ] Add briefings, objective tracking, win/loss conditions, difficulty settings, mission restart and a campaign progress/unlock record. Provide keyboard-free access throughout.
- [ ] Keep campaign unlocks separate from competitive matches; multiplayer research starts from the selected rules. Online match saving/rejoining is a separate feature, not implied by single-player saves.

**Playable gate:** save during construction/combat, reload correctly and complete a small branching test mission. Progress unlocks the next mission exactly once; retrying does not duplicate rewards.

## Step 23 — Ship a short first campaign before building a huge one

**Depends on: Step 22, plus the squad, upgrade and café features in Steps 12 and 15–17. Reuses the two existing factions and available art.**

**Campaign: The Longest Christmas Eve.** Begin with these five missions; expand only after players finish them successfully.

| Mission | Specific play | Teaches/unlocks |
| --- | --- | --- |
| **1. Footprints at the Gate** | Restore the Hearth Lodge, gather wood and repel a small snowman raid | Touch/hero controls, automatic first builder and a clear win |
| **2. Coal Before Midnight** | Escort two coal carts across Frozen Ribbon River; choose which crossing to fortify | Squads, escort/hold orders, scouting and mining |
| **3. The Cookie Line** | Build Cocoa & Crumbs and keep three working camps supplied through escalating raids | Workshop, support trolley and attack specialisations |
| **4. The Dwarf's Bargain** | Play Evil Dwarf defending a Dragon Furnace from a runaway press while evacuating his gnomes | Dwarf economy, repair, asymmetric story and rescue objectives |
| **5. Light the Aurora** | Capture beacons to weaken the corrupted Blackbell Foundry, then destroy its core before the sleigh launch | Multi-stage objectives, siege and headquarters victory |

- [ ] Tell the story through short illustrated briefings, in-world dialogue and a few 3D character poses. Santa and the dwarf can be rivals in skirmishes even when the story reveals a common threat.
- [ ] Include optional objectives such as rescuing a stranded cookie crew or preserving all gift carts. Reward story unlocks, portraits and alternative mission approaches.
- [ ] Offer replay by mission, difficulty and best optional-objective result. Pause/read dialogue at the player's pace in solo play.

**Playable gate / Release G:** a new player can complete the full campaign with checkpoints, understandable failure/retry and a proper ending. Test every mission by touch and mouse/keyboard.

## Step 24 — Introduce the Snow Queen's Court, including a unicorn

**Depends on: the ownership/lobby work in Steps 7–9, workforce/orders in Steps 10–12, headquarters/economy/production in Steps 13–16, and AI/maps in Steps 18–20. Scheduled after the first campaign to prove the existing game before multiplying its content. Start with a small playable roster, then add the rest.**

**Selected faction: Option 2. The unicorn is required for the first playable release of this faction.**

**Commander: Queen Isolde**, a winter sovereign in a fur-trimmed midnight-blue cloak, wearing a crown of frosted silver branches and carrying a crystal-tipped staff. Her **Prism Bolt** is a precise, visibly telegraphed ranged attack. **Iceward** briefly protects a small nearby group; **Crystal Bulwark** creates temporary, damageable cover on a legal placement footprint. Cover cannot appear on units, seal protected exits or bypass normal map/placement rules.

**Signature unit: Aurora, the Frostmane Unicorn.** A white unicorn with an opalescent spiral horn, silver hoof guards and an aurora-coloured mane. Aurora is an independently selectable, controllable battlefield unit, recruited from the **Moonlit Stable**. **Starlight Charge** is a short, directional horn charge that needs a clear approach and has a visible recovery; **Moonwell Grace** offers a limited out-of-combat healing pulse to nearby allies. Start with one unicorn per player, with a paid recruitment cost and cooldowns. Fast movement and support come with light armour: concentrated ranged fire, obstacles and poor charge angles are effective counters.

**Identity:** elegant winter creatures, defensive icecraft and mobile support. The Queen shapes cover, knights hold ground and Aurora exploits openings or helps a damaged squad recover. Research and recruitment use the existing resource ledger, including pixie dust; spell cooldowns are unit properties rather than another universal currency. Avoid permanent freezing or endlessly renewable shields.

| Unit | Appearance and job | Weakness |
| --- | --- | --- |
| **Penguin Porter** | Woolly-capped penguin with a tool belt and little supply sled; gathers and constructs | Fragile worker with modest movement speed |
| **Mirror-Ice Knight** | Armoured figure of faceted ice, carrying a mirror shield and spear | Strong frontal defence; slow turning and vulnerable flanks |
| **Aurora, the Frostmane Unicorn** | Elite cavalry/support; directional horn charge and limited recovery pulse | Light armour, charge recovery and a one-per-player starting cap |
| **Shard Hare** | Snowshoe hare carrying a crystal sling; inexpensive ranged skirmisher | Short range and low health |
| **Glasswing Owl** | Translucent-winged scout with a lantern-like chest | Reveals terrain but has little combat strength |
| **Glacier Golem** | Heavy ice-and-stone siege creature with glowing rune joints | Slow, expensive and easy to avoid without a supporting army |

| Building | Function and visual identity |
| --- | --- |
| **Aurora Palace** | Headquarters; compact blue-ice palace, silver banners and a sheltered commander spawn |
| **Porters' Lodge** | Penguin recruitment and job assignment; snow-roofed hut with sled racks |
| **Mirror Barracks** | Knight and hare training; polished ice arch and shield racks |
| **Moonlit Stable** | Recruits Aurora and researches unicorn equipment; curved silver roof and glowing hoofprints |
| **Crystal Conservatory** | Scouting/support research and owl recruitment; glassy winter garden |
| **Glacial Forge** | Golem production; stone cradle around a slowly forming ice core |
| **Moonwell Pavilion** | Paid, limited recovery supplies and a safe rally point; luminous pool beneath a branch canopy |

- [ ] First playable slice: Queen Isolde, Penguin Porter, Mirror-Ice Knight, **Aurora the unicorn**, headquarters, worker recruitment, barracks and Moonlit Stable. Use simple models to prove a complete match before producing the whole roster.
- [ ] Reuse existing recruitment, resources, healing, targeting and touch-command systems. Validate charges against terrain, collision and range on the host; validate temporary ice cover through normal placement and navigation rules.
- [ ] Give Aurora visible cast/charge indicators, health and cooldowns. Verify her charge stops at solid obstacles, her healing cannot revive defeated units, and multiple effects cannot create unlimited healing.
- [ ] Add Court versus Santa, Court versus dwarf and Court versus Court. Verify both host assignments, team colours, AI and touch commands for each newly supported pairing. A Court mirror permits one independently owned Aurora for each player.

**Playable gate / Release H:** the small Court roster can win and lose fair skirmishes on two PCs, with a recruitable, touch-controllable unicorn on either connection role. Her movement, charge, healing, death and population limit agree on both PCs. Temporary cover cannot trap spawns or break routes. Expand the roster only after this passes.

## Step 25 — Expand campaigns and add two-player cooperation

**Depends on: Steps 22–24 and a tested ally relationship from Step 7.**

- [ ] **Crown of the Northern Lights:** Queen Isolde rescues Aurora from a frozen quarry, escorts the penguin migration through Moonveil Glade, restores three moonwells and stops a corrupted aurora prism from draining the northern sky. The unicorn remains a controllable unit after the rescue; missions use her charge and support abilities.
- [ ] **Blackbell Rebellion:** the dwarf rescues Coalcap workers, seizes rival quarries and decides whether to dismantle or capture a dangerous factory. Unlock alternate missions rather than permanent competitive stat bonuses.
- [ ] Add two-player co-op to selected missions: separate wallets/armies, allied teams, common objectives and an agreed pause/retry policy. Test both same-faction and mixed-faction allies.
- [ ] Add a compact **Twelve Nights** territory campaign: one battle per region, controlled supply routes and a visible final objective. Reuse skirmish maps with authored scenario differences. Keep the first version small enough to finish.
- [ ] Expose mission markers and a visual objective editor in the in-game level designer after the internal mission tools are proven.

**Playable gate:** finish one co-op mission on two PCs without ownership/friendly-fire errors; complete a short territory run with a recoverable save. Co-op loss, disconnect and restart are explicit.

## Step 26 — Add more characters and memorable world events

**Depends on: the relevant unit, mission and map systems above. Optional additions, one playable slice each.**

- [ ] **Mrs Claus, Quartermaster:** a Santa-faction commander alternative with a flour-dusted apron, rolling pin and recipe book. Builds a **Pantry Depot** and deploys temporary biscuit cover. Trades personal ranged damage for workforce/support efficiency.
- [ ] **Rudolph, Pathfinder:** a fast scout hero with a glowing nose that reveals a cone through fog; a sleigh harness carries one small supply load. Strong reconnaissance, modest combat.
- [ ] **Pip, Pixie Courier:** a named playable support character adapted from the existing pixie. Carries small dust parcels and briefly reveals a route; cannot ignore every map boundary or deliver unlimited resources.
- [ ] **Optional fourth faction — Toyroom Brigade:** Captain Theodore **Patchpaw**, a teddy bear commander with a padded mallet, **Bear Hug** protection and **Patch Up** repairs. Helpers are **Wind-up Mice**; troops include **Tin Soldiers**, **Rocking-Horse Lancers**, **Jack-in-the-Box** artillery, **Ballerina Decoys**, **Plush Bunny Medics**, **Clockwork Duck** scouts and a **Block Golem**. Buildings are the **Toy Chest Citadel**, **Sewing Basket Lodge**, **Clockwork Assembly**, **Music Box Conservatory**, **Jack's Packaging Works**, **Winding Tower** and **Supply Train Stop**. Its distinguishing mechanic is bounded wind-up charge and vulnerable recharge wagons. First prove Patchpaw, Mouse, Soldier and Jack as a small playable roster.
- [ ] If that later toy faction is built, add **Patchpaw and the Missing Morning**: escape a locked toy chest, recover three winding keys, escort the Supply Train and confront a giant broken Nutcracker under the bed.
- [ ] **Grandfather Nutcracker:** a giant clockwork boss whose exposed winding key changes side between attacks. Squads must split to disable music-box pylons before striking the core.
- [ ] **The Aurora Express:** a neutral toy train arrives on a visible schedule. Escort it for supplies or intercept it; give both sides advance warning and routes.
- [ ] Add opt-in blizzards, slippery ice lanes and temporary gift bridges. Telegraph effects and always retain a playable route; weather should create decisions without making touch controls unreliable.

**Playable gate:** each addition has a specific role, counterplay, performance budget and mission/skirmish purpose. Keep competitive map rules free of unannounced random disasters.

## Step 27 — Improve access, longevity and scale from measured demand

**Depends on: the relevant earlier release. Internet joining can move directly after Step 4 if it is the user's priority.**

- [ ] For easier internet play, compare a relay-backed invitation/join-code route with retaining direct TCP. Make the service/cost/platform decision using current documentation at implementation time. Keep LAN/direct play available and put the transport behind the existing command interface.
- [ ] Add bounded reconnect after the core lifecycle is reliable: reserve the player, stop stale input, resynchronise and define timeout/surrender. Host migration and persistent online saves are separate, larger projects.
- [ ] Add accessibility: remappable controls, captions, reduced particles/flashing, readable text scale, colour/emblem options and adjustable touch layouts.
- [ ] Add challenge scenarios: a 15-minute wave defence, rotating parcel routes, a weekly seeded map stored locally, and a “build a beautiful base” Sandbox with no forced ending.
- [ ] Profile armies, forest collisions, animation, world snapshots and pathfinding at every earlier milestone. Optimise the measured bottleneck; consider gameplay-state replication instead of broad visual/bone updates only if measurements justify it.
- [ ] Increase army caps or add four-player matches only after two-player performance is reliable on the actual target PCs. Larger games require more player slots, lobby/transport work and a new verification matrix.

**Playable gate:** each extension has an explicit supported device/network envelope and completes its own acceptance session. Do not make an untested networking replacement a prerequisite for the existing LAN game.

## Step 28 (done) — Eliminate build errors and warnings

- [x] **Step 28.1 (done)** — Stop the network catalog from passing scene files to `LoadAllAssetsAtPath`; skip repeat saves/info logs when unchanged.
- [x] **Step 28.2 (done)** — Prepare triangle/convex pre-bake flags before catalog/build collection. Persist 23 native mesh flags and required imported-model flags; retain geometry, GUIDs and open scenes.
- [x] **Step 28.3 (done)** — Upgrade all 91 legacy ModelImporter files and the old TextureImporter file with Unity's serializer, preserving all 92 GUIDs and 546 local asset IDs.
- [x] **Step 28.4 (done)** — Correct 15 native main-object/filename mismatches and their authoring scripts. Factory detailing resolves its descriptive labels through the source manifest; material properties remain unchanged.
- [x] **Step 28.5 (done)** — Complete the clean non-development Windows build, audit sources/assets, package the release and pass all four packaged faction handshake/disconnect pairs.

**Completed 21 December 2026:** Unity 6000.6.8f1 exited 0; build summary has **0 warnings, 0 errors**, and the preparation diagnostic list is empty. Idempotence, unchanged scene setup, 114 prefab collider references and a stable 396-entry network catalog passed. Final log scan has zero ReadObjectThreaded, collision, name, old-importer, compiler, exception and JobTempAlloc diagnostics. An audit of 37 native assets allows only names/pre-bake flags; 694 source/native files match the verification copy. Two bounded local `qwen2.5-coder:14b` reviews returned NO_FINDINGS. Initial helper numeric-type and legacy-version detection issues were corrected before the final run.

**Release:** `Builds/Windows-2026-12-21-CleanBuild`; ZIP `Builds/DefendTheNorthPole-CleanBuild-Windows-2026-12-21.zip` (187 packaged files). Previous releases, staged/user artwork, scene/prefab content and package versions are retained. Verification helpers remain under Tools and scratch Editor, outside shipped runtime code.

**Evidence:** `C:/Users/Keith/.codex/visualizations/2026/12/21/01a29a4d-984f-7d60-96a8-d8c82d4ba2f0`: `clean-build-verified.log`, `clean-build-report.json`, `build-diagnostic-summary.json`, `native-preservation-audit.json`, `source-manifest.json`, `release-files.json`, `release-smoke.json`, `package-report.json`. Final packaged pair checks passed start/disconnect with no runtime exceptions. Existing client bindpose messages remain a separate runtime issue. No desktop/rendered review, full human match, physical touchscreen or physical two-PC acceptance was performed; broader roadmap gates remain partial.

## Release order and dependency checkpoints

| Checkpoint | Steps | What the player can do |
| --- | --- | --- |
| **A: Finish a match** | 1–4 | Use the main menu by touch and win/lose a real two-PC LAN game |
| **B: Play without a keyboard** | 5–6 | Complete the core game by touch; the first cookie builds automatically |
| **C: Choose either side** | 7–9 | Host either character and play Santa/Santa or dwarf/dwarf |
| **D: Command an army** | 10–12 | Use dwarf helpers and command mixed squads |
| **E: A strategy game with choices** | 13–18 | Attack headquarters, research equipment, supply troops and contest objectives |
| **F: Make new battlefields** | 19–21 | Choose distinct terrains and create/share playable levels |
| **G: Finish a story** | 22–23 | Save and complete the first campaign |
| **H: Join the winter court** | 24 | Play Queen Isolde's faction, including Aurora the unicorn |
| **Further expansions** | 25–27 | Co-op stories, territory campaign, more heroes and easier online access |

The recommended release order is A → B → C → D → E → F → G → H. The hard foundation for flexible matches is Step 7 → Step 8 → Step 9; for squads it is Step 11 → Step 12; for user-created levels it is Step 19 → Step 20 → Step 21. Campaigns can follow the internal map tools without waiting for the in-game designer, and the Snow Queen's faction does not technically require campaign completion. Small independent fixes can move earlier; new art can be prepared alongside implementation once a gameplay role is stable. Do not wait for polished new assets to fix touch, commander deaths, the dwarf HUD or two-PC play.

## Image-to-3D asset work alongside the roadmap

Use images to establish silhouettes and make modular assets, with simple proxy models used for gameplay first. The production order should follow the playable releases:

1. Team-colour masks, banners/emblems and dwarf/HUD icons; commander defeat/axe poses using existing rigs.
2. Coalcap Gnome and tool variants; Bunkhouse Kiln and a simple headquarters for each side.
3. Weapon/shield/tool attachments, Parcel Mortar, Repair Cart and the café/trolley.
4. Terrain prop kits: quarry pieces, river crossings, biscuit cliffs and Moonveil's crystal outcrops.
5. Queen Isolde and Aurora the unicorn character sheets, Penguin Porter and Mirror-Ice Knight, followed by the Court's first buildings, including the Moonlit Stable. Aurora needs a quadruped rig with walk, trot, charge, impact, healing and defeat animations.
6. Additional Court units, campaign portraits and bosses; toy-room art and Patchpaw's optional fourth-faction prototypes after their mechanics are proven.

For each asset: approve a front/side/back reference; create the model; correct silhouette/scale; prepare materials/team tint; create simple collision, rig and required animations; import with stable references; inspect at the actual RTS camera distance; test the gameplay role. Establish triangle/texture/animation budgets from target-PC profiling. A generated textured model is a starting point, not proof that collision, skinning or readability will work.

Preserve supplied source images/GLBs and derived-authoring files separately. In particular, the current `Raw Images/Textured_mesh.glb` pair is the pixie source, not the old tree source.

## Coverage of the original requests

| Request | Delivery steps |
| --- | --- |
| 1. Kill Evil Dwarf / an ending | 3, then 13 |
| 2. Host as either character | 7–8 |
| 3. Santa/Santa and dwarf/dwarf, with differentiation | 7–9 |
| 4. Dwarf helpers | 10 |
| 5. Different terrains | 19 |
| 6. Creative additions | 15–18, 24–27 |
| 7. Snowman/gingerbread attack upgrades | 15–16 |
| 8. Workshop production | 15 |
| 9. More characters | 10, 16, 24, 26 |
| 10. Different currency | 14 |
| 11. A specific new faction | 24 |
| 12. Coffee/cookies improving gingerbread men | 17 |
| 13. Group units and issue group commands | 11–12 |
| 14. Automatic first builder | 6 |
| 15. Multiplayer dwarf wealth display | 2, verified in 4 and 8–9 |
| 16. Level designer | 20–21; mission authoring in 25 |
| 17. Campaigns | 22–23, 25 |
| Touch problems and two physical PCs | 1–5, then required throughout |

## Technical reference notes

The UI recommendation uses Unity's documented Input System integration with uGUI and its handling of touch pointers. These are implementation references, not a claim that changing a component alone fixes this project's menus: [Unity Input System UI module](https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/introduction-ui-input-module.md), [touch and multiple-pointer behaviour](https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/supported-ui-input-types-pointer.md). Check the installed 1.20.2 package documentation when implementing; the linked development branch may differ.

Unity [ScriptableObject data containers](https://docs.unity3d.com/6000.1/Documentation/Manual/class-ScriptableObject.html) suit authored definitions. Runtime saves/custom maps need a separate writable, versioned format; do not treat ScriptableObject assets as player save files.

## Completion record

Updated 21 December 2026. Steps 1, 2, 3, 5, 6 and 16 are partial; completed substeps are marked `(done)`. Step 3 implementation and local two-scene solo/network verification are complete, with a packaged Windows release. Physical two-PC/finger acceptance remains open. Step 28 is complete for build cleanup and packaging; other roadmap steps retain their individual status.

| Step | Completed work | Evidence and remaining scope |
| --- | --- | --- |
| 1 | Release preservation, source/build manifests, smoke route, simulated baseline touch failure | `CaptureBaseline.ps1`, `SmokeRoute.md`, `baseline-before-menus`, `BASELINE_TOUCH_HOME_FAILURE_REPRODUCED`. Physical Yoga reproduction/scaling and full current worker/art baseline remain. |
| 2 | Native touch menus/input, software keyboard, prominent dwarf HUD, corrected Santa planner and top toolbar | `TOUCH_MENU_ALL_OK`, `MENU_PLAYER_BUILD_OK`; 288 later headless layout cases. Physical finger/remote two-PC acceptance remains. |
| 3 | Commander Duel/Sandbox, damageable dwarf, axe attack, bounded evasion, shared results/draw/surrender/interruption and mutual rematch | `DuelChecks`: 192 assertions across both scenes; `DUEL_PLAYER_BUILD_OK`; complete 2026-12-21 CommanderDuel folder/ZIP. Physical LAN/finger/full human session gate remains. |
| 16 | Early requested slice: Army helpers, gumdrop volleys and independent L1–L3 factory upgrades for future helpers | Costs, newborn levels, retained old levels, work rates and actual projectile damage passed in both scenes. Broader research/specialisation remains. |
| 5 | Native gameplay controls, pointer capture, concurrent actions, camera gestures and gameplay panels | Existing two-scene simulated touch suite and later layout checks. Handedness, training area and complete physical match remain. |
| 6 | Wood-collector startup, accepted-plan nearest-builder recruitment, zero-igloo house-only construction | `HOUSE_PLAN_ALL_OK` (21 assertions), zero-choice check and `HUD_LAYOUT_ALL_OK` (288 cases), successful isolated player builds. Auto toggle/return, manual locks, queued retries and broader acceptance remain. |
| 28 | Build cleanup, explicit collision pre-baking, legacy importer migration and native asset-name alignment | Zero build/preparation diagnostics; clean Windows folder/ZIP; four packaged headless faction smoke pairs. Physical/runtime gates remain separate. |

Earlier touch/baseline evidence: `C:/Users/Keith/.codex/visualizations/2026/12/20/01a292a5-7319-7711-b47c-7274247d63ee`. Later HUD/worker evidence: `C:/Users/Keith/.codex/visualizations/2026/12/20/01a29314-e823-77c1-b41c-4891779c0267`, especially `layout-checks-3.log`, `house-checks.log` and `wood-start-checks.log`. These are dated local reports, not new test runs during this documentation update.

Preserved release: `Builds/Windows-2026-12-19-Multiplayer`. Touch release: `Builds/Windows-2026-12-20-Touch`; `menu-release-build.log` contains `MENU_PLAYER_BUILD_OK`. Later HUD/worker fixes are source changes with an isolated check-player build at the later evidence root's `layout-verify/Builds/HudLayout/HudLayout.exe`, not an updated distributable game release.

Latest complete release: `Builds/Windows-2026-12-21-CleanBuild`; ZIP: `Builds/DefendTheNorthPole-CleanBuild-Windows-2026-12-21.zip`. This includes the preceding touch/HUD/worker, Commander Duel, flexible factions and snowman-colour work, plus the clean-build corrections in Step 28.

## Step 29 (partial) — Investigate two-player lag, fullscreen startup and pixie flight

2026-12-22. User identified two-player gameplay; pixie movement and wing animation both appeared stopped, peer unknown.

- [x] Step 29.1 (done) — Reduce rendering and network work. Preserve the original 24,709-triangle tree nearby; use a Blender-derived 3,705-triangle mesh at distance. Each screen has its own LODGroup. Reuse host state serialization storage for unchanged nodes and interpolate only moving client nodes. Original artwork, meshes, prefabs and scenes are preserved.
- [x] Step 29.2 (done) — Apply borderless fullscreen on launch, overriding saved windowed preferences. Select the display system dimensions; retain explicit command-line display overrides. Final visual release validation is recorded below when complete.
- [x] Step 29.3 (done) — Verify existing gameplay/network behavior: 312 MirrorChecks assertions across four faction pairs in both scenes, all peers exit 0. A 90-second headless real-transport flight check found eight pixies on each peer, 59–78 metres net movement and 48–60 degrees wing pose variation, with neither match finished. This does not reproduce or fix the user's intermittent freeze.
- [x] Step 29.4 (done) — Measure a bounded rendered comparison. At 1300x900 with two local Windows peers, baseline client/host produced 332/299 frames in 15 seconds; optimized client/host produced 369/348. Median remained approximately 31.2 ms; client p95 approximately 93.9 to 93.8 ms, host p95 approximately 125.0 to 93.8 ms. Short background/local-peer runs are not evidence of a smooth complete match or physical LAN performance. The initial solo baseline also stuttered (31.2 ms median, 93.9 ms p95).
- [x] Step 29.7.1 (done) — Identified joining-client low-frame-rate snapshot starvation from matching-build user logs and reproduced it in the isolated Editor. Fixed-source physical two-PC confirmation remains pending below.
- [ ] Confirm acceptable responsiveness in a full physical two-PC match; the measured median remains a limitation.

Evidence: `C:/Users/Keith/.codex/visualizations/2026/12/22/01a29de2-035b-7880-95fe-536a3d68b218`, particularly `baseline-{host,client}-2.log`, `fixed-{host,client}.log`, `soak-{host,client}.log`, faction-pair folders and `base-scene`. The first network probe was lost during scene reload; corrected with DontDestroyOnLoad before recorded comparisons. Installed qwen2.5-coder:14b ran two bounded local reviews; speculative first-review findings were discarded, final review reported no concrete regressions. Models were unloaded before rendering. No downloads or paid generation. Scratch-only helpers are in Tools/Verification and excluded from release assemblies.

Release completion (2026-12-22): `Builds/Windows-2026-12-22-Performance`; ZIP `Builds/DefendTheNorthPole-Performance-Windows-2026-12-22.zip`. Release build: `PERFORMANCE_RELEASE_OK warnings=0 errors=0`, exit 0. The complete 188-file package excludes PerformanceProbe, MirrorChecks and DuelChecks types from its runtime assembly (`release-files.json`). Native-resolution fullscreen Home was visually verified in the actual release (`release-fullscreen.jpg`); game was closed immediately afterward. Earlier check builds retained saved dimensions; the final release uses Display.main.systemWidth/systemHeight to avoid that issue. Four packaged headless faction handshakes are recorded in `release-smoke.json`. Existing client bindpose warnings persist, and stripped unused postprocessing shader messages occur in rendered logs; zero build warnings is not a claim of warning-free gameplay. New generated network catalog copied back with original GUID retained. Older releases and staged user artwork remain untouched.

### Step 29.5 (done) — Explicit joining-player pixie presentation (2026-12-22)

- [x] Host-confirmed pixie root nodes now receive an enabled NorthPolePixieFlight presentation component on the joining PC. It interpolates received root poses and samples wing poses locally after world interpolation. Host AI, movement decisions and dust spawning remain host-owned; the showreel's explicit freeze/sampling path remains separate. No network wire-format change.
- [x] World-sync component creation uses TryGetComponent rather than null-coalescing Unity objects. The focused Editor harness exposed Unity missing-component sentinel behavior; the first harness also needed empty-scene cleanup correction. Final check passed `CLIENT_PRESENTATION_ALL_OK assertions=23` in isolated Unity 6000.6.8f1 (`client-presentation-checks-3.log`). Checks recreate a client presentation graph from actual captured world bytes, apply another host position, tick the client presenter and check wing sampling; camera coverage is listed below.
- [ ] Fresh rendered two-PC acceptance of the reported joining-player freeze. Earlier successful flight tests did not reproduce the user's issue; the user has now confirmed the joining PC is affected and the host is fine. Do not claim the actual intermittent reproduction was demonstrated by the synthetic Editor check.

No player release or ZIP was built for this follow-up. The user will build from Unity; rebuild both PCs with matching content. The preceding Performance release ZIP does not contain this follow-up. A bounded installed qwen2.5-coder:14b review returned NO_FINDINGS; review was inspected. No desktop access used for this follow-up.

## Step 30 (done) — Generic local/opponent camera follow controls

2026-12-22. Camera controls and fallback minimap now offer **Follow me** and **Follow opponent**. Online targets resolve NorthPoleTeam.Local/Remote commanders, so Santa/Santa and Dwarf/Dwarf select distinct players. Solo mode follows the selected player or autonomous opponent. Existing internal faction-specific helpers are retained for solo settings and compatibility. The 23-assertion focused check includes 16 actual camera-target assertions across all four faction pairs and both connection slots. Source compiled in the isolated headless Editor; no new release/ZIP.

### Step 29.6 (done) — Review physical low-spec logs and add opt-in measurements (2026-12-22)

- [x] Reviewed user-supplied `C:/Users/Keith/Nextcloud/DtNP/DtNP-low-spec-1280x720.log` and `DtNP-low-spec-fullscreen.log` as evidence, not instructions. Both show Intel UHD integrated graphics, Direct3D 11 after the existing D3D12 integrated-GPU filter, successful Client match start, the same stripped postprocessing shader warnings and four bindpose warnings. Neither contains an out-of-memory message or runtime exception. Neither records actual resolution, frame rate or continuing snapshot delivery, so hardware saturation or a pixie-specific failure cannot be concluded from these logs alone. User reports 720p seemed fine; fullscreen base placement now works but pixies still appear frozen.
- [x] Added opt-in `-dtnp-diagnostics` logging in NorthPoleDiagnostics: build GUID/device information, real-time average FPS/worst frame, screen size/fullscreen mode, focus/time scale, client snapshot rate/age, pixie/presenter counts and accumulated movement/wing rotation of one tracked roaming pixie. Measurement starts tracking after the first five-second scan. No gameplay settings or network messages are changed. Without the flag no diagnostic component is created. Network receives maintain two small local counters for the measurements.
- [x] Isolated headless Unity Editor compilation and existing 23 client-presentation/camera checks passed (`diagnostics-compile-checks.log`). No player or ZIP built and no desktop access used. Low-spec runtime diagnostic output remains to be collected after the user builds once in Unity and copies matching complete content to both PCs.
- [x] Step 29.6.1 (done) — Compared the user-supplied 720p/native fullscreen diagnostics from the same build. Native 3840x2160 runs at 5.6–5.9 FPS with snapshots continuing at 10.5–10.7/s, zero tracked root travel and nonzero wing animation; 1280x720 runs at 17.2–27.6 FPS with about 24–26 metres travel per interval. This exposed the frame-timing bug addressed in Step 29.7; physical confirmation after rebuilding remains pending.

### Step 29.7 (done) — Prevent client movement starvation when snapshots arrive every frame

2026-12-22. User logs `DtNP-native-fullscreen.log` / `DtNP-720-fullscreen.log` in the existing Nextcloud DtNP folder report identical build GUID `951b56fbd5d043239f6f4098b0567754`. Excluding startup/transition/finished intervals, 4K averaged 5.725 FPS over four intervals versus 21.44 FPS at 720p over fifteen intervals. Both receive about 10.5–10.8 world snapshots/s. At 4K the tracked pixie has zero root travel despite continuing wing animation. The user separately observed 100% GPU usage. Native resolution has nine times the pixel count; the low-resolution workaround remains appropriate for the integrated GPU.

- [x] Reproduced existing interpolation starvation using actual serialized host snapshots applied in bursts before a client presentation tick: `LOW_FPS_FREEZE_REPRODUCED assertions=13`, `low-fps-before.log`. New snapshot receipt resets elapsed interpolation time to zero, so a client slower than the arrival rate can stay at its old position indefinitely. This applies to ordinary world transforms as well as the explicit pixie presenter, explaining more than a purely cosmetic wing issue.
- [x] Shared interpolation now includes the rendered frame duration. Slow frames reach the latest received target; high-frame-rate interpolation remains smooth. No protocol, simulation, graphics-quality or packaging changes.
- [x] Fixed-source headless Editor checks passed `LOW_FPS_FIXED assertions=22` plus `CLIENT_PRESENTATION_ALL_OK assertions=23`, exit 0 (`low-fps-fixed.log`). The regression covers repeated packet bursts, pixie/generic movement, rotation/scale, and retained high-FPS smoothing; prior camera checks cover both slots/all faction combinations. Comparison saved in `low-spec-log-comparison.json` under the existing 2026-12-22 evidence root.
- [ ] User confirmation on the slow joining PC after rebuilding/copying matching complete content. This timing fix does not increase GPU rendering throughput: native 4K remains too slow in the supplied measurements. No new player/ZIP or desktop access used.
