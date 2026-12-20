# Defend the North Pole — ordered implementation plan

Created: 20 December 2026. Status: proposed roadmap; implementation has not started.

The aim is a Christmas strategy game where you can fight as your commander, build an economy and command an army. First make the current game accessible, finishable and reliable on two PCs. Then expand its strategy, worlds and stories. Every numbered step should leave a playable build.

This plan follows a source review of the current project, settings, player instructions and handoff. No new Unity play session, physical touchscreen test or two-PC test was performed for this review. Previous verification in `AGENTS.md` is historical evidence, not fresh validation. The reported main-menu touch failure is an acceptance requirement; its exact device-specific cause still needs reproduction.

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

## What the review found

| Area | Current evidence | Planning implication |
| --- | --- | --- |
| Match endings | [SantaHealth](Assets/Scripts/SantaHealth.cs) immediately restores Santa after zero health. [SnowRocket](Assets/Scripts/SnowRocket.cs) damages `SnowmanTarget`; [DarkElfIndustry](Assets/Scripts/DarkElfIndustry.cs) has no equivalent health/death path. | Both sides need explicit defeat rules, a damage path and a shared result screen. Simply removing dwarf protection is insufficient. |
| Host choice | [NorthPoleNetwork](Assets/Scripts/Networking/NorthPoleNetwork.cs) and [NorthPoleHome](Assets/Scripts/NorthPoleHome.cs) explicitly associate host with Santa and client with Evil Dwarf. Remote input and placement messages are dwarf-specific. | A character dropdown alone will not work. Player identity must be separated from faction and connection role. |
| Mirror matches | `DarkElfIndustry.Instance`, `BaseBuildingGame.Instance`, one Santa reference and character-specific enemy targeting assume one of each faction. | Two Santas/two dwarfs need separate owners, wallets, production, targeting and cameras. |
| Touch | Home uses IMGUI buttons. [NorthPoleInput](Assets/Scripts/NorthPoleInput.cs) polls primary touch for some world actions, but movement uses keys. Santa base selection in [BaseBuildingGame](Assets/Scripts/BaseBuilding/BaseBuildingGame.cs) checks mouse presses. | Repair the front door immediately, then verify the entire game without keyboard modifiers or a mouse. Keep Input System-only handling. |
| Dwarf wealth | [SantaResources](Assets/Scripts/SantaResources.cs) already draws a small wood/stone/coal panel for the dwarf, and networking sends those balances. Santa has a much larger styled wealth/workforce panel. | Improve the existing dwarf display and verify the joining PC; do not assume its data is wholly missing. |
| Workers | Gingerbread helpers already support wood gathering, building, dust collection and mixed gathering. The initial helper starts as a builder, but human plans do not automatically recruit a helper whose role was changed to gathering. | Add a clear automatic first-builder policy, then reuse job concepts for dwarf helpers. |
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
- Use `[ ]` for planned work and `[x]` only after implementation and the stated checks pass. Record build location, date, evidence and remaining limitations alongside completion.

## Step 1 — Preserve a working baseline and reproduce the critical problems

**Priority: immediate. Depends on: nothing. Keep this bounded; it must not delay the first fixes.**

- [ ] Preserve the existing multiplayer release and record the current source/build version without disturbing staged artwork.
- [ ] Establish a short repeatable smoke route: Home → start/host/join → movement → harvest → place/build → manufacture one unit → leave → start solo again.
- [ ] Reproduce the main-menu failure on the target touchscreen, recording Windows scaling, screen size, device and which controls respond. Include touch text entry into host address/port.
- [ ] Check the current worker/art changes in a current verification copy before treating old checks as a baseline. Reuse relevant `NetworkPeerChecks`, construction and input helpers rather than creating an unrelated test framework.

**Playable gate:** a known fallback build exists and the first touch failure has a reproducible description. Broader regression work continues alongside the next steps.

## Step 2 — Make the menus touchable and give Evil Dwarf a proper HUD

**Priority: immediate. Depends on: Step 1.**

- [ ] Make Home, character choice, Start/Continue/Restart, Host/Join, connection cancellation, Return/Leave, settings and showreel navigation usable by touch.
- [ ] Use a shared Unity UI input path. Recommended direction: migrate these screens in small slices to uGUI with `EventSystem` and `InputSystemUIInputModule`, using the packages already installed. Keep `activeInputHandler: 1`; enabling the legacy Input Manager is not the fix.
- [ ] Give buttons generous physical targets, responsive layout and visible pressed/disabled states. Start with at least 48 logical pixels at the chosen reference scale, then verify the actual device. Add software-keyboard support for connection fields.
- [ ] Replace the dwarf's small resource strip with a panel of equal prominence to Santa's: wood, stone, coal, selected job progress, unit count/cap and a clear owner/name. Add reserved spending and helpers when those features arrive.
- [ ] Check touch release, dragging off a button and rapid taps. One contact must cause at most one action; UI touches must never fire or place something behind the panel.

**Playable gate:** start, join, leave and recover from a failed join using fingers only. The remote dwarf's balances update after chopping, mining and buying a building, without overlap at the target screen sizes.

## Step 3 — Let Evil Dwarf be defeated and give matches a real ending

**Priority: immediate. Depends on: Steps 1–2.**

- [ ] Add a small shared damage/death contract, adapting existing Santa/snowman behaviour. Give Evil Dwarf health, readable damage feedback and a death state that stops movement, harvesting and new production commands.
- [ ] Route rockets, splash damage and cannon hits through it. Update touch targeting too: the current bazooka tap path recognises snowman targets. Dwarf must be targetable with a finger.
- [ ] Introduce **Commander Duel**: a defeated commander loses. Disable Santa's unconditional full-health recovery in this mode. Preserve the existing recovery behaviour in an explicitly named Sandbox mode.
- [ ] Give the player dwarf a short, telegraphed axe attack with range, cooldown and obstacle checks so he can directly fight Santa. Combat and chopping must be distinct actions; no damage from a harvesting animation alone.
- [ ] Rebalance the AI dwarf's 12 m/s evasion. Use a territory/leash and moments of commitment while working so he can be caught; immunity must not be replaced by endless running.
- [ ] Add host-owned match states: loading, playing, finished. Broadcast one result, winner and reason; stop combat/economy together. Show Victory/Defeat/Draw with Return Home and a two-player rematch agreement. Define simultaneous deaths as a draw.
- [ ] Resolve defeat before retiring the commander object, so snapshots, cameras and queued work cannot fail on a missing actor while the result is being sent.
- [ ] Distinguish surrender from connection failure. A dropped connection reports an interrupted match, rather than falsely claiming a combat victory.

**Playable gate:** complete a solo win and loss, and a network win and loss, with both PCs agreeing. No extra charges, spawns or damage occur after the result. Touch can hit the dwarf. A rematch starts cleanly.

## Step 4 — Prove the current two-player game on two physical PCs

**Priority: immediate. Depends on: Steps 2–3. Initially retains the existing faction assignments.**

- [ ] Run identical complete builds on two separate Windows PCs over LAN. Exercise hosting on PC A and then PC B, including different display scales and a touchscreen where available.
- [ ] Check harvesting, mining, rotated placement, construction, production, combat, result screens, independent cameras and resource displays. Test a sustained 30-minute session and several clean rematches.
- [ ] Add useful connection status: connecting/loading/ready, build identifier, host address, ping and a clear failure reason. Make copying/entering an address easy by touch.
- [ ] Measure initial sync size, ongoing traffic, queue growth and remote response during a representative forest/base/unit workload. Test controlled delay and connection interruption. Choose supported limits from evidence.
- [ ] Retain manual direct joining. Investigate firewall/address failures without changing the user's firewall/router automatically. Document the actual tested setup.

**Playable gate / Release A:** two people can start, finish and replay a LAN match on separate PCs. Local loopback or two processes on one PC does not satisfy this gate.

## Step 5 — Finish touch-only gameplay, not just touch menus

**Priority: immediate. Depends on: Steps 2–4.**

- [ ] Provide an on-screen movement stick or drag pad, attack, harvest/mine, run toggle, recenter, build, confirm and cancel. Let the player choose handedness and UI scale.
- [ ] Keep one-finger world drag for camera movement; support pinch zoom and two-finger orbit. Provide visible camera/rotation buttons as alternatives. No essential action should require Alt, Shift, right-click or a hardware keyboard.
- [ ] Create shared pointer ownership: UI, camera, targeting, selection and placement cannot all consume the same contact. Capture each finger until release; handle focus loss and cancelled touches.
- [ ] Support simultaneous movement plus an action. Replace single-primary-touch assumptions where necessary. Keep the familiar mouse/keyboard controls working.
- [ ] Migrate Santa's base/worker/house selection and the remaining gameplay panels to the shared input route. Include sliders, scrolling, minimap and showreels.
- [ ] Add a short touch training area: move, pan, shoot a target, gather, rotate a building and confirm/cancel it.

**Playable gate:** play a complete match as each character with keyboard and mouse disconnected. Verify UI touches do not shoot, drags do not place, and two-finger gestures do not generate taps.

## Step 6 — Automatically recruit the first gingerbread builder

**Priority: early quality-of-life fix. Depends on: Steps 2 and 5; can be delivered earlier if isolated.**

- [ ] Add **Auto builder: On** by default. When a confirmed build plan has an affordable next step, use an available builder first; otherwise temporarily assign the first eligible gingerbread helper to building.
- [ ] Prefer the original helper when available, then the nearest eligible helper. Respect explicit manual job locks and an active construction step. Show “Building automatically; returns to wood gathering afterwards.”
- [ ] When no plan needs him, let the initial helper gather wood. Check again when wood arrives, a new plan is accepted or a worker becomes available; the player must not need to toggle roles manually.
- [ ] Preserve the previous role and release tree/dust claims correctly. Reserve/deduct the current step's cost once. Unaffordable plans show what is missing and do not repeatedly steal workers.
- [ ] Show why building is waiting: resources, worker, blocked station or route. Provide an undo/role override.

**Playable gate / Release B:** switch the first cookie to gathering, queue a plan and watch him gather enough wood, build and return to his prior job without intervention. Repeat with multiple sites, manual locks, pause and a blocked approach.

## Step 7 — Separate player, faction, team and network role

**Priority: foundation for flexible matches. Depends on: Steps 3–6.**

- [ ] Introduce match-owned player records: player ID, team ID, faction, commander entity, wallet, roster, production and spawn point. Being the host must no longer imply being Santa.
- [ ] Give units, buildings, projectiles, jobs and deposits explicit ownership/claims. Use stable gameplay entity IDs distinct from the visual node IDs already used by world synchronisation.
- [ ] Add a relationship query for friendly/hostile/neutral. Update combat, targeting, splash damage, cannons, minimap, selection and construction access to use it.
- [ ] Adapt the current Santa/dwarf managers behind per-player services, one subsystem at a time. Replace authoritative uses of singleton actor/wallet references only as each subsystem migrates.
- [ ] Introduce small data definitions for factions, units, buildings and upgrades. Preserve existing costs and timings initially. Store definitions separately from mutable match state.
- [ ] Generalise commands to include owner, entity IDs, action and sequence. The host validates ownership, availability, costs and target legality, then returns an acknowledgement. Repeated commands must not spend twice.

**Playable gate:** the existing Santa-versus-dwarf match remains identical from the player's perspective. Both wallets and all production belong to the correct owner. Invalid ownership requests fail without changing the world.

## Step 8 — Host as either Santa or Evil Dwarf

**Priority: core multiplayer. Depends on: Step 7.**

- [ ] Add a two-player setup room with each player's name, faction, team colour, ready state and starting position. Host chooses map/rules; each person chooses their own faction.
- [ ] First support Santa versus dwarf in both connection arrangements. A remote Santa must be able to aim/fire, harvest, select helpers, set house jobs and submit/extend base plans through the host, not merely move.
- [ ] A hosting dwarf uses his own controls and economy. Local menus block only that player's commands. Cameras follow the local commander independently.
- [ ] Both sides see the agreed settings before starting. Changing a setting clears readiness. Prevent mid-loading faction changes and reject incompatible content.

**Playable gate:** on separate PCs, complete host-Santa/client-dwarf and host-dwarf/client-Santa matches, with full construction, combat and rematches in both.

## Step 9 — Santa versus Santa and Evil Dwarf versus Evil Dwarf

**Priority: core multiplayer. Depends on: Step 8.**

- [ ] Instantiate two independent faction instances, with their own commander, workforce, income, structures, population and research. Do not identify a side by a character class or object name.
- [ ] Add team-colour trim to coats/scarves/shields, flags on buildings and selection rings. Default to clearly separated blue/orange palettes, with selectable alternatives.
- [ ] Add redundant identification: player names, different banner emblems, ally/enemy outlines and minimap marker shapes. Never rely on red/green alone. Preserve the main character textures.
- [ ] Include team identity in projectiles, combat and production. Your cannon must not target the other Santa's units just because they share a model; it must target enemies by ownership.
- [ ] Offer mirrored starting resources and positions. Swap spawn sides during balance checks.

**Playable gate / Release C:** complete all four host/client faction combinations on two PCs, including both mirrors. No shared wallets, stolen helpers, cross-owned production or ambiguous commanders.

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

## Step 16 — Add attack upgrades that change tactics

**Depends on: Steps 12, 14–15. Numbers below are initial tuning proposals.**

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

No implementation steps are complete yet. When a step ships, add its completion date, actual scope, build path, checks performed and known limitations here, and tick only the work that passed.
