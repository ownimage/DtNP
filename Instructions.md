# Defend the North Pole — player instructions

## Starting the game

Updated: 2026-12-21. Open `Assets/Scenes/SantaExploration.unity` or `Assets/Scenes/NorthPoleBaseBuilding.unity` in Unity. Wait for imports and compilation, press Play, then click inside the Game view to give it focus. Both Santa scenes start on the home page with the level paused. Choose **Start level** to begin. **Continue level** becomes available once you have started. Stop and restart Play after changing runtime gameplay scripts. Input handling remains Input System-only. Menus, connection fields, settings, worker jobs and construction controls accept touch or mouse. Only Santa and the Dark Elf are present at the start; in Santa mode, top hat snowmen appear after the Dark Elf completes and fuels his factory. In Santa mode, regular carrot snowmen start arriving from three independent stone snowman spawners after 20 seconds. Evil Dwarf mode starts with no spawners; you must pay to place them. The preserved `SnowmanExploration` scene retains its original keyboard/mouse controls; the new touch interface applies to the two Santa gameplay scenes.

## Commander Duel and match endings

**Commander Duel** is the default solo mode and the two-player match mode. Defeat the opposing commander to win; losing your own commander is defeat. Both commanders falling in the same simulation frame is a draw. Combat, harvesting, construction and production stop at the result. Commanders remain present so the final world and cameras stay valid.

Santa has 100 health and his normal one-second protection between hits. Commander Duel removes his full-health recovery. Choose **Mode: Sandbox** on Home before starting solo play to retain the old recovery rules. Network games always use Commander Duel.

Evil Dwarf uses **Q** or the on-screen **Axe attack** button for a deliberate melee strike. An orange danger circle announces the 0.45-second windup. It deals 18 damage within 3.2 metres, checks cover again at impact, and has a 1.25-second cooldown. Move away or take cover to avoid it. Holding **Work / R** only chops/mines; it does not attack. In solo dwarf play Santa fires back automatically.

## Gingerbread Army and factory upgrades

The **Gingerbread House is the helper factory**. Tap a house and open **Manage house / new helper roles**. Choose **Army** to produce soldiers, or tap an existing helper and change his role to Army. Soldiers follow Santa, seek enemies within 35 metres and fire within 12 metres when they have a clear shot. Gumdrop buttons deal 8 damage each, every 1.6 seconds; scenery blocks them. Army helpers have 60 health and are excluded from automatic builder recruitment.

Factory upgrades apply to helpers born after the upgrade, including the next helper already warming in that house. Existing helpers keep their level, even when changing roles. Each house upgrades independently.

| Factory level | Gumdrop buttons per volley | Wood/dust work rate | Upgrade cost |
| --- | --- | --- | --- |
| 1 | 1 | 100% | Starting level |
| 2 | 2 | 150% | 40 wood + 10 pixie dust |
| 3 | 3 | 200% | 80 wood + 25 pixie dust |

Use **Pixie dust collector** or **Gatherer** helpers to obtain dust. Upgrades spend both resources once and stop at level three. Gathering bonuses affect work time for both wood and pixie dust; movement speed stays the same. Heating still costs 10 wood per helper and takes 30 seconds, with no charge while the doorway is blocked.

## Playing with a touchscreen

- Move Santa or Evil Dwarf with the **MOVE** pad at the lower right. Drag from its centre in the direction you want, relative to the camera. Release to stop. **Run** toggles running; **Jump** is available for Santa.
- Stand still near a reachable tree or completed mine and hold **Work**. Releasing Work, leaving the button or moving interrupts the job. A tree yields 10 wood; dwarf mines yield 10 stone or 5 coal after five seconds.
- As Santa, tap a snowman to aim and fire one shot. **Ground aim: ON** lets you tap a world position to fire there; turn it off to select workers, buildings and base locations. A separate finger can aim while the movement pad is held.
- Tap a gingerbread man to choose **Wood collector**, **Builder**, **Pixie dust collector**, **Gatherer** or **Army**. Tap a house, or select its base and choose **Manage house / new helper roles**, to set the jobs of future helpers and control heating. The four workforce buttons beside Santa's wealth cycle through workers in each role.
- Tap clear snow to choose a base location. Scroll its plan panel by dragging, choose the buildings/counts/cannon levels, then **Create base and build plan**. Use **Cancel placement** to dismiss an unconfirmed location. Dragging the world moves the camera and does not place a base.
- As Evil Dwarf, tap snow, choose a building and inspect its preview. **Rotate −15° / Rotate +15°** turn it at a fixed location without a keyboard. **Move preview** returns to positioning. Tap snow to confirm, or choose **Build at preview**. **Cancel** charges nothing. Options show costs and insufficient balances.
- Drag the world with one finger to pan. Pinch two fingers to zoom; drag two fingers together to orbit/tilt. **Camera** also provides Follow Santa, Follow dwarf, Zoom in/out, Rotate left/right, Tilt up/down, minimap visibility and the one-finger Move/Orbit choice. **Follow me** follows the playable character. Tap or drag the minimap to change the camera focus.
- Use **Home** to pause solo play or open the local Return/Leave menu online. **Settings** opens the settings screen in solo play; the world continues running there while your direct gameplay input stops. Settings starts closed. From **General**, choose UI size **85%, 100%, 125% or 150%**. Menus and long control panels scroll by dragging.
- In Host/Join, select a field for normal typing or tap its **Keyboard** button for the built-in address/number keyboard. It includes Backspace, Clear and caret arrows; tap **Done** to close it. This works without relying on Windows automatically opening its keyboard.

The dwarf's upper-right panel shows his wood, stone, coal, press/portal populations and work progress, including on the joining PC. Buttons show pressed/disabled states; dragging away cancels a button. Interface contacts remain separate from world taps through release. The intended touchscreen setup is a Lenovo Yoga C930 with a 4K screen; use the UI-size choices to find a comfortable size.

## Two players on different PCs

Use the same Windows game build on both PCs. From Home choose **Two players — Host / Join**. Exactly two players are supported. **Each PC independently chooses Santa or Evil Dwarf** before hosting or joining. All four pairings work, including Santa versus Santa and Evil Dwarf versus Evil Dwarf.

1. On the hosting PC, choose **Santa** or **Evil Dwarf**, leave the port at **7777** and choose **Host game**. Hosting starts a fresh match and displays that PC's LAN address.
2. On the other PC, choose your own **Santa** or **Evil Dwarf**, enter that address under **Host address**, use the same port and choose **Join game**. The default `127.0.0.1` connects to the same PC and is useful for local testing.
3. Allow the host game through Windows Firewall on your private network if Windows asks. The match begins after both games have loaded and synchronised.

There is no account, lobby service, relay or dedicated server. For PCs on different internet connections, the host needs a reachable public address and a **TCP** port forward to the chosen port; some connections cannot accept incoming connections. LAN play needs no router port forward.

In a mirror match, your own team retains its original colours on your screen. Only your opponent changes: opposing Santa's red clothing and trousers become dark grey, with a greyer beard and coat trim; opposing gingerbread helpers become much darker. Opposing Evil Dwarf cloth/shield is strongly red, with an **OPPONENT** badge and red foot ring. Opposing snowmen have black hat/scarf fabric; the normal snowman's green hat stripes and buttons become black/dark grey too. The other PC reverses this presentation: its own team is original and yours is alternate. Different-faction matches and single-player keep the original palettes. These are local texture/colour overrides; supplied textures and shared faction materials are preserved. Brighter ambient light, a stronger warm key light and lighter fog improve visibility in both gameplay scenes.

Each player has an independent camera, minimap and controls. Santa moves, shoots, harvests and builds his bases. Evil Dwarf moves, chops, mines and places paid spawn points, mines and presses with the existing preview/rotation controls. There are no free starting enemy spawn points in a two-player match. Both economies begin at their normal zero balances. Santa's and Evil Dwarf's automatic player-character orders are replaced by the two humans; helper workers and manufactured enemies still act automatically.

The host runs the shared world, validates building locations and costs, and sends changes to the other PC. Placement outlines on the joining PC wait for the host's clearance check; a confirmed placement is charged only when the host accepts it. During a match, **Home** opens a local menu and stops your character's input while the world keeps running. Choose **Return to match** to continue. Global F2 gameplay settings and showreels are available in single-player only.

**Home > Surrender** concedes the match. A lost connection or closing a game reports **Match interrupted**, without awarding a combat victory. On the result screen, choose **Return Home** or **Request rematch**; both players must request a rematch before a fresh match starts. There is no reconnect, host migration, saved network match or prediction. Use it for casual matches; a slow connection can make movement appear delayed. Keep the complete build folder together when copying it to the other PC, including the `_Data` folder and Unity runtime files.

## Choose your character

On the home page choose **Play as Santa** or **Play as Evil Dwarf**, then **Start level**. A new choice takes effect with **Restart level**; **Continue level** resumes your existing character and progress.

As **Evil Dwarf**, use WASD or the arrow keys to move relative to the camera, and hold Left Shift to run. Stand still within 4.5 units of a reachable tree and hold **R** for 2.5 seconds to chop it for 10 dwarf wood. The existing axe animation, falling trees and regrowth are used. **Home** follows the dwarf. Camera pan, rotation and zoom remain available. His automatic industry stops in this mode. Use the construction menu below to build; hold R near a completed mine to work it. Press **Q** or **Axe attack** for a short, visible axe windup; Work/R remains harvesting and mining.

In single-player Evil Dwarf mode, **Santa acts on these orders automatically**: find a site for the first base and start a full build, then find a second site and start a full build, then do the same for a third. He walks to each clear, level site, waits for 20 wood from his helpers and commissions a gingerbread man to build walls, four igloos, four roof cannons, one Gingerbread House and one Santa's Workshop. Construction can overlap between sites. He skips blocked routes and searches again if no suitable site is available.

When playing **Santa**, follow the same three-base objective yourself. Click clear snow, select circular walls, **4** igloos and **4** roof cannons, leave **Gingerbread House** and **Santa's Workshop** selected, then **Create base and build plan**. Repeat at a second and third valid site. Each house costs 20 wood. Your starting helper collects wood automatically. Hold R beside a tree to gather wood yourself too. When you confirm a construction plan with no builders, the nearest available helper becomes a Builder and starts work.

## Evil Dwarf construction

Evil Dwarf mode starts with **no snowman spawn points** and zero resources. Each chopped tree gives **10 wood**. Click or tap empty snow to open the construction menu. Every option shows its cost and whether your balance is sufficient.

| Building | Cost | Construction / output |
| --- | --- | --- |
| Snowman spawn point | **20 wood** (two trees) | Placed immediately; regular carrot snowmen begin after the configured interval (20 seconds by default). Maximum 12 points. |
| Stone Mine | **30 wood** | Eight seconds to emerge. Stand near its working face and hold R for five seconds to gain 10 stone. |
| Coal Mine | **40 wood** | Eight seconds to emerge. Stand near its working face and hold R for five seconds to gain 5 coal. |
| Snowman Press | **40 stone + 20 coal** | Twelve seconds to emerge. Each Top Hat Snowman then consumes 2 coal from your balance. |

Choose a building, then move the pointer or touch a proposed location. The full textured building appears in its final pose alongside the footprint. The main outline follows the model’s rectangular footprint with a 0.15-metre edge margin (Stone Mine about 3.4 × 3.1 metres, Coal Mine 5.3 × 5.2, Snowman Press 9.1 × 7.0); the thinner outline marks the mining access or snowman exit corridor. **Green** means both areas have room; **red** means one is blocked or unsuitable. Click or tap the location to confirm. On touch, drag to inspect the world without placing; a separate tap confirms. **Right-click** to lock the position and enter rotation mode; move the mouse left/right to turn the preview, then **left-click** to build at that position and rotation. Right-click again or choose **Move preview** to reposition it while keeping its angle. Touch users can **hold either Alt key and drag a finger left/right over the world** to rotate the building at its fixed location. The camera stays still during that gesture. Release the finger and Alt, then tap separately to build. Releasing Alt midway stops turning but consumes the rest of that touch, so it cannot accidentally build or pan. The gesture must start outside UI panels. **Rotate −15° / Rotate +15°** buttons remain available. Choose **Cancel** or press Escape to cancel. Selecting an unaffordable option still lets you inspect its footprint; it cannot be placed until you have enough resources. The panel separately shows affordability: outline colour describes space only. Nothing is charged on failure or cancellation. Resources are deducted once when construction starts.

Keep the building outline on reasonably level snow and all outlines clear of trees, characters, other buildings and Santa's planned forts. The Snowman Press automatically adds a **white cylindrical levelling base** when snow varies by more than 0.12 metres from the centre. Its preview shows the raised press, white base and circular base outline. The base is included in the existing price, supports a total height up to **1.5 metres**, and reserves its own actual space. The press stays upright on the level top; the snow is not flattened. Its outlet moves beyond the base and follows the chosen rotation. Steeper ground is rejected with the required height shown. Other buildings retain the 0.35-metre terrain-variation limit, with the reason displayed live. Felled trees reserve their regrowth space. Buildings emerge automatically; the dwarf does not need to remain beside the site. Several mines and presses can be built. Presses share the press population cap and your coal balance; spawn points share their separate population cap. In single-player, enemy pause freezes construction and production and Home pauses the session. In network play, Home leaves the match running. Settings cannot grant free spawn points in Evil Dwarf mode. The resource panel shows the playable dwarf's balances.

## Home and showreels

In single-player, click **Home** at the upper left in either Santa scene. The level and its audio pause while you browse. During a network match this opens the local **Return to match / Leave match** menu, and the shared world keeps running.

| Button | Action |
| --- | --- |
| Start level | Begin the first run. |
| Continue level | Resume a level you have already started. |
| Restart level | Start the current scene again, resetting progress and session settings. |
| Two players — Host / Join | Start a fresh two-player match as the Santa host or join as Evil Dwarf. |
| Exit to Windows | Close the standalone game or stop Play mode in Unity. |
| Showreels | Browse characters including Pixie, Gingerbread_house, Gingerbread_man, Santas_Workshop, the Coal Mine, the Stone Mine, the Snow Press, Stone Snowman Spawn, Tree Harvesting and Igloo Base. Click a tile to open its snowy 3D viewer. |

In the viewer, tap **Zoom in**, **Zoom out** or **Recenter**. Drag the scene with one finger to move the view. Tap **Touch drag: Move** to switch finger dragging to orbit and tilt. The keyboard and mouse camera controls below also work in the viewer. Click **Back to showreels** to return to the tiles, then **Back to home** to leave the gallery. The snowmen start about seven metres from Santa and repeat their attacks automatically. Snowman fires its carrot nose, and Top Hat Snowman grows a second hat and launches it. Santa recoils on impact. The level stays paused throughout.

**Pixie** shows the supplied pixie with fitted knickers painted in the same olive green as her leaf dress. Her wings beat while she gently hovers, bobs and sways above the snow. Choose **Freeze pixie** to hold her exact pose and position; orbit, move, zoom and Recenter remain available. **Resume flight** continues from that pose. **Restart** and reopening the viewer reset the flight and resume animation. This is a showreel character; she has no gameplay role yet.

**Gingerbread_house** and **Santas_Workshop** show the supplied textured buildings on their own snowy sets. **Gingerbread_man** shows the same low-poly cookie who builds Santa’s forts, with black eyes, a red smile, white icing, a green bow tie and red, green and yellow gumdrops. He brings his legs closer together and swings his arms as he walks around a four-metre-radius circle at 0.75 metres per second. The camera follows him automatically. Normal pan, orbit and zoom controls remain available and retain your chosen offset while tracking him; **Recenter** or **Home** centres the view on his current position. Opening a showreel leaves the live level unchanged. **Restart** returns him to the route start and resets the walk while keeping your camera angle, zoom and offset relative to him. The usual orbit, move, zoom and recenter controls work in all three viewers.

The **Coal Mine** and **Stone Mine** rise over eight seconds. The **Snow Press** rises over twelve seconds, then repeatedly produces Top Hat Snowmen that walk out of the factory. Click **Restart** in any of these three viewers to replay construction from the beginning.

In **Stone Snowman Spawn**, watch a regular snowman rise from underground while spinning twice over 2.8 seconds, then walk through the giant stone snowman's front tunnel over four seconds. It walks clear, disappears, and the sequence repeats automatically. **Restart** replays the rise immediately while keeping your camera view. This preview runs while the level is paused and does not create enemies in the live game.

The game now uses **Tree_02**, the latest supplied textured snowy-tree model with its white ground base removed, for all level trees and showreel scenery. The original tree remains available as `Assets/Prefabs/SnowPine.prefab`; existing scene assets are preserved and switch to Tree_02 when Play starts. Chopping still yields 10 wood, and the new tree retains falling, brown stumps and regrowth.

In **Tree Harvesting**, choose **Santa** or **Evil Dwarf**. The selected character chops the pine and waits while it regrows, then repeats. Use **Restart** to replay the cycle from a standing tree.

**Igloo Base** takes place at Holly Clearing in the current game scene. Watch an empty clearing become a walled base with four igloos, four roof cannons, one Gingerbread House and one Santa's Workshop. Each igloo gets its brass-trimmed roof cannon before the next igloo starts. The house and workshop rise on either side of the north igloo. The showreel then adds barrels in rounds until all four cannons reach L4, with 16 barrels in total. The demonstration shares the live igloo headroom and roof-cannon placement. Santa stays in the centre as carrot snowmen attack and the cannons return fire. Health bars above Santa and the snowmen show the damage they take. **Restart** clears the demonstration fort and starts it again.

## Controls

| Input | Action |
| --- | --- |
| W / Up arrow | Walk forward relative to the camera. |
| S / Down arrow | Walk backward relative to the camera. |
| A / Left arrow | Walk left relative to the camera. |
| D / Right arrow | Walk right relative to the camera. |
| Left Shift + movement | Run. |
| Space | Jump while grounded (hop as the snowman). |
| Q / E | Rotate the overhead RTS camera left / right. |
| Mouse wheel over the world | Zoom the orthographic camera in / out. |
| Alt + middle mouse drag | Orbit horizontally and tilt the camera around its current focus. |
| Middle mouse drag | Move the camera to inspect another area. |
| Ctrl + finger or left-mouse drag | Drag up to zoom in or down to zoom out. |
| Shift + finger or left-mouse drag | Move the camera across the scene. |
| Alt + finger or left-mouse drag | Drag left/right to turn and up/down to tilt the view. |
| One-finger drag over the scene | Move the camera. Tap **Touch drag: Move** to switch to **Touch drag: Orbit**, and tap again to switch back. |
| Home | Recenter and follow your playable character. |
| Follow Santa button | Follow Santa, including when he is autonomous. |
| Follow Evil Dwarf button | Continuously follow the Dark Elf (Evil Dwarf) as he moves and works. |
| Minimap tap or click | Move the camera to that part of the world. |
| Camera → Zoom in / Zoom out | Narrow / widen the live view. The same named controls are available in showreels. |
| M / Camera → Show or Hide minimap | Toggle the minimap; camera controls remain available. |
| Move mouse | Position the aiming cursor. |
| Tap a snowman | Aim at it and fire one bazooka shot when ready. Dragging moves the camera. |
| Hold left mouse button on a snowman | Aim and repeatedly fire the bazooka. |
| Hold right mouse button | Aim without firing. |
| F | Select the nearest created base. |
| Tap or left-click a gingerbread man | Choose Wood collector, Builder, Pixie dust collector or Gatherer for that helper. |
| Tap a workforce button beside WOOD | Cycle through helpers in that role, even off screen. |
| Left-click a completed Gingerbread House | Choose the role for new helpers from this house and control heating. |
| Tap or left-click empty snow | Open the base planner at that location when Ground aim is off. |
| Click construction buttons | Choose a build plan or raise individual roof cannon levels and confirm the extension. |
| F2 / Settings button | Single-player: show or hide Snowmen, Dark Elf, General and Portals settings. |
| Hold R near a tree | Stand still and chop for 2.5 seconds to collect 10 wood. |
| Drag settings sliders | Change enemy behaviour immediately. |

Santa can walk, jump and harvest with the touch controls or keyboard. Tap a snowman to fire when the bazooka is ready. Start and end the tap in the scene. Camera drags and taps on the interface do not shoot. Santa faces his travel direction while moving. He keeps the supplied firing pose while his legs animate for movement and jumping. Aiming turns and leans the character toward the target. When stationary, aiming turns him into a firing stance. A shot briefly waits for the turn to finish, so it leaves the barrel in the new direction. Short clicks are retained for up to 0.4 seconds while turning; holding fire continues firing once aligned. Clicks on the construction, settings, currency, camera or minimap panels do not fire the bazooka. Scrolling over those panels does not zoom the camera; use Camera > Zoom in/out or scroll over the world. The igloo and cannon counts are on-screen buttons, not keyboard shortcuts. The Snowmen tab pauses snowmen, the Dark Elf and his press; Santa, tree growth and allied outpost construction continue. Home pauses single-player; network matches have no shared pause. Inventory management, save/load, manual cannon-fire and RTS unit-order controls are not implemented.

## Overlay size

All information overlays use a **1920x1080 reference layout** and scale uniformly with the Game view or screen resolution. At **3840x2160 (4K)**, text, panels, minimap controls and health bars draw at **2x** their 1080p pixel sizes. Click targets scale with them; graphics resolution stays unchanged. Ultrawide layouts keep their edge anchors. Restart Play after updating the scripts.

## Camera and minimap

Santa scenes use a high, angled **orthographic RTS camera**. It starts following Santa from above and afar. Zoom changes the visible area rather than widening a perspective lens, so it has no wide-angle distortion. Use the mouse wheel over the world, or the **+ / - buttons and zoom slider** beside the minimap. The default size is 24, adjustable from 2 (close detail) to 80 (wider). Wheel zoom is proportional for finer control close up.

**Middle-drag** to pan, or **left-click the minimap** to inspect a distant location. This moves the camera, not Santa. Click **Follow Santa** to track Santa, or press **Home** to follow your playable character. The **Follow Evil Dwarf** button directly below Follow Santa continuously tracks the Dark Elf as he moves and works. The status label shows who is being followed. Panning or clicking the map leaves either follow mode; Home returns to the playable character. The dwarf button is disabled if he is unavailable. Hold **Alt + middle-drag** over the world to orbit around the current focus: horizontal dragging rotates through 360 degrees and vertical dragging tilts between 20 and 85 degrees. Orbiting retains the current follow target. Q/E also rotate around the current focus. Walking remains relative to the camera's facing direction.

The minimap is visible at the upper left on starting Play. It shows the complete **440 × 440 unit world**, with north (+Z) at the top. **Green** marks Santa, **gold** marks base sites, **purple** marks the Dark Elf, **red** marks live snowmen and **blue** marks the completed snowman press and **orange** marks regular snowman spawners. Completed bases have a cyan centre. A bold white outline with dark edging shows the edges of the visible screen. An outlined cyan box marks the camera end of the line; the arrow at the other end points to the middle of the top screen edge. Both update live as you orbit, pan or zoom. Enemy markers update as enemies move, die or respawn; this is an overview with all enemies visible, without fog of war.

Press **M** or click **Hide minimap / Show minimap** to toggle the map. Both follow buttons and the zoom controls remain visible even when the map is hidden. The older snowman-only exploration scene retains its original close follow camera.
## Building an outpost

1. **Left-click empty snow** to open the base planner. A footprint ring shows the proposed location. It must fit the full 33-metre-wide base on nearly level ground, clear of trees, buildings, other characters, existing bases and the world boundary. Regrowing trees still reserve their space. The enemy's future mine sites, factory clearing and exit lane are reserved too. Invalid positions show a reason; click another patch to try again. Look for six broad clearings in the forest to the west, southwest, east, southeast, north and northeast. Placement does not remove trees.
2. In the bottom-left panel, choose **Circular fort walls**, **0–4 igloos**, and how many roofs get cannons (up to one cannon per igloo). Under **Cannon levels**, choose **L1** to **L4** for each roof. The rows follow the minimap compass in build order, starting at North and continuing East, South and West. The highlighted button is the target level. Walls are optional. **Gingerbread House** and **Santa's Workshop** are ticked by default. Each base has one space for each building. You can leave either unticked and add it later.
For a house-only outpost, choose **0 igloos**, untick **Circular fort walls** and **Santa's Workshop**, and leave **Gingerbread House** selected. Zero igloos automatically clears roof cannons.

3. Click **Create base and build plan**. If there are no builders, the nearest available gingerbread helper becomes a Builder and starts work; rejected plans do not change roles. An amber flag and foundation pads mark your new base. Confirming a new house spends 20 wood once. If you are short, untick the house to start the rest for free and add it later. Builders travel to the site and keep working after Santa leaves. With several bases under construction, builders spread out among them. Extra builders join the same construction step, including on extensions. There is no fixed number of bases.
4. Zero-igloo plans go directly to the selected walls and interior buildings. Otherwise, the crew builds the first igloo, installs its requested cannon, builds walls if selected, then adds the remaining igloos and requested cannons. Next come the selected Gingerbread House to the northwest and workshop to the northeast. With one builder, work takes **8 seconds per igloo**, **12 seconds for walls**, **8 seconds for the house**, **12 seconds for the workshop**, and **6 seconds per cannon level**, plus travel time. The whole wall ring rises together. After the initial buildings and L1 cannons, the builder adds the requested second barrels, then third barrels, then fourth barrels. Finished barrels keep firing during upgrades. Each builder speeds up the current step once he reaches his work position. For example, four builders working together finish a 12-second wall in 3 seconds, plus travel. The base panel and overhead label show progress and how many assigned builders are working.
5. Click an existing building or the ground inside its footprint to select it, or press **F** to select the nearest base. The level beside each compass direction shows what is already built. To upgrade a cannon, choose a higher level in its row and click **Extend automatic build plan**. You can also add more igloos, cannons, walls, the house or the workshop. Plans can be extended while work is underway. Confirmed plans cannot be reduced, cancelled or used to remove buildings. Each base supports at most four igloos and one cannon per igloo.

**Each level adds a barrel.** With a clear target in range, a cannon fires one snowball per barrel in the same volley every 2.4 seconds. L1 fires one, L2 fires two, L3 fires three and L4 fires four. Each hit still deals 40 damage. Going from L1 to L4 takes 18 seconds of construction work plus travel and costs no resources. The barrels recoil together. The three-base objective only needs L1, which is also the level autonomous Santa orders.

**Cancel placement** or Escape dismisses an unconfirmed location. Camera modifier drags and UI clicks do not place a base. Ground clicks used by the planner do not fire the bazooka; click a snowman to shoot it. Touch taps retain their snowman-fire behaviour; base placement currently uses a mouse.

Completed buildings are solid. Igloos have extra headroom for Santa on gently uneven ground, with cannons aligned to the raised roofs. Enter igloos through their arched tunnels and the fort through its permanent gate between the south and east igloos. Adding walls around existing igloos leaves their sectors open. Santa is moved clear if completion would trap him. Cannons aim and fire automatically. Builds reset on leaving Play mode; there is no save/load. Workers use direct routes inside the checked clear footprint, with no general pathfinding around obstacles that move into it later.

## Exploring and combat

The snowfield is 440 × 440 units, eight times the original width and depth. Gentle hills and dips surround the level starting and construction area. Invisible boundaries mark the outer edge. Use the forest clearings to move around trees.

At startup there is one Santa and one **Dark Elf** (the armoured character supplied in `Raw Images/Evil Dwarf.glb`, with running and axe-working animations adapted to his rig). There are no initial snowmen. Three giant stone carrot-snowman spawners wait for their first timed spawn. Santa also starts with one gingerbread helper. Restart Play to load the replacement character; existing standalone builds require rebuilding.

The Dark Elf has **100 health** and takes damage from bazookas, roof cannons and gingerbread gumdrop buttons. His autonomous evasion runs at **5.5 m/s**, lasts at most two seconds inside his starting territory, and commits him to four seconds of work before he can evade again. Santa can catch him at a sprint. Player dwarf sprint speed is **7 m/s**. His rigid shield bears a clear black coiled dragon on pale weathered wood, facing forwards. His axe hand has four curled gloved fingers and a thumb. His running and axe-working animations use his supplied skeleton. His wrist stays aligned with his forearm while the axe head presents its cutting edge during work. He steps under the selected tree's branches to work beside its trunk, mines at the stone mine's front, and works beside the coal mine's exposed rock bank. Construction keeps its wider working clearance.

When close enough and with a clear line of sight, snowmen shoot their carrot noses at Santa every 2.8 seconds. A nose flies straight at 12 units/second, so you can dodge it; solid scenery blocks it. Their noses regrow after firing. Each nose hit removes 2 health, with at most one damaging hit per second so crowds drain health slowly. Santa has a green-to-red health bar above his head, matching the snowmen; there is no corner health panel. The bar animates down as damage is taken; there is no passive health drain. In **Sandbox** only, at zero he respawns on clear ground in the centre of the nearest base with a completed igloo, with full health and three seconds of protection. If its exact centre is occupied, he uses a nearby clear spot within the courtyard; if that courtyard is blocked, he tries another base. Before any igloos are complete, he tries the nearest clear created base. With no suitable bases, he tries his original start; if that is blocked too, he recovers where he is. The camera returns to following Santa, and any falling speed is reset. Construction and resources stay intact.

Both portal carrot snowmen and factory top hat snowmen have overhead health bars and 100 health. Three direct bazooka hits defeat a full-health snowman. Rockets can also damage nearby enemies, with obstacles blocking splash damage. Roof cannons automatically engage visible enemies within 22 units. Defeated top hat snowmen are replaced only by another fuel-paid factory cycle, up to the press population limit. Regular carrot snowmen instead arrive on timed portal cycles, with their own population limit. A blocked or occupied spawn position waits for space; snowmen do not spawn within eight units of Santa. Regular snowmen use the supplied textured model with a green winter hat, red scarf and gold star buttons. Top hat snowmen use the supplied blue-coated model with a lantern and a blue top hat with a checked band. They wander or pursue Santa with individual tracking tendencies. Trees and buildings block them; their local steering is not general pathfinding through complex forts.

## Portal snowmen and top hat attacks

Three giant **stone snowman spawners** appear on clear ground around the central area, facing inward. Each is a nine-unit version of the regular snowman, carved in mottled grey stone, with a rough rectangular front tunnel about half its height. Each spawner creates one regular carrot-firing snowman every **20 seconds**, starting after a full interval. The actual new snowman starts three units underground, rises while spinning twice over **2.8 seconds** in the centre, then waddles forward through the tunnel over **four seconds**. It starts normal movement and attacks once it is outside. They are independent of the Dark Elf's factory and need no coal. Their minimap markers are orange; live enemies are red. Trees are not removed to place the statues; placement reserves their full footprint and approach on nearly level ground. Top hat snowmen now come exclusively from the paid factory.

Open **F2 > Portals** to change:

| Setting | Default | Range and effect |
| --- | --- | --- |
| Spawn points | 3 | 0–12 portals. Zero removes the statues and stops new arrivals; snowmen that have already exited remain. An unfinished birth is removed with its statue. Newly added points wait a full interval. |
| Spawn interval | 20 seconds | 1–60 seconds **per point**. Each point makes at most one snowman per elapsed interval; blocked or crowded points wait for room. |
| Maximum portal snowmen | 14 | 0–500, separate from the press limit. Lowering it removes excess portal snowmen immediately; zero removes them all. Raising it permits future timed spawns. |

A spawner waits if its centre or exit route is occupied, or if any part of the route is within eight units of Santa. One birth can run per statue at a time. An obstacle entering the tunnel holds the same snowman until the route clears. Timers, rising, spinning and walkout stop with **Pause snowmen**. A blocked or capped point retains at most one ready output, so clearing it never produces a backlog. If an unusually obstructed landscape has no suitable patch, the panel reports how many points were actually placed. These settings reset when Play ends.

Top hat snowmen share the Snowmen **movement speed**, **tracking**, **attack range** and **pause** settings. They have the same 100 health, three direct bazooka hits to defeat them, projectile speed of 12 m/s, four-second projectile lifetime, two-health hit damage and Santa's existing damage protection. They can be targeted by the same bazooka and roof cannons.

For an attack, the original hat squashes into a thin brim over 0.25 seconds. A second flattened hat appears on it; both grow together over 0.55 seconds, with the new hat stacked above the original. After a 0.15-second hold, the upper hat shoots toward Santa and spins at 900 degrees/second. The original hat stays normal. Attacks require range and clear sight, checked again at release; moving behind cover can cancel a windup. The existing 2.8-second firing cooldown starts when the hat launches. Hats fly straight and collide with scenery using the same rules, damage and sounds as carrot projectiles. Pause freezes both the windup and flying hats.

## The Dark Elf's economy and snowman press

The Dark Elf has his **own wood, stone and coal balances**, all starting at zero. They are separate from Santa's currency panel. Open **F2 > Dark Elf** to see his current task, resources, trees cut, work progress and total snowmen made. **Find Dark Elf on camera** pans the camera to him; Home returns to the playable character.

He follows this sequence automatically:

| Step | Cost | Work and output |
| --- | --- | --- |
| Cut trees | None | Seven actual trees, **2.5 seconds each**, award **10 wood each**: **70 wood** total. |
| Build the stone mine | **30 wood** | **8 seconds** of building work, plus travel. |
| Mine stone | Completed stone mine | **10 stone every 5 seconds** of work at the mine; collect **40 stone**. |
| Build the coal mine | **40 wood** | **8 seconds** of building work, after stone mining, plus travel. |
| Mine coal | Completed coal mine | **5 coal every 5 seconds** of work; collect **20 coal**. |
| Build the snowman press | **40 stone + 20 coal** | **12 seconds** of building work, plus travel. |
| Manufacture snowmen | **2 coal per snowman** | Default **12-second press cycle**. The Dark Elf returns to the coal mine to keep supplying fuel. |

The stone mine uses the supplied textured mesh. During its eight seconds of building work, it rises from below the snow and turns into place with swirling dust; it becomes solid at completion. The coal mine also uses its supplied textured mesh and the same rise, turn and swirling-dust construction animation. Once built, its tower wheel turns slowly, completing one revolution every 30 seconds; pausing enemies also stops the wheel. Both foundations sit slightly into the snow, with the coal entrance facing the worker's approach. Santa and the Dark Elf are a little taller than the snowmen. Santa's trousers and cuffs cover his animated legs continuously, and his boots stay grounded while walking, running and aiming.

The stone mine is at world X/Z **(25, 8)**, the coal mine at **(25, -24)** and the press at **(0, 28)**. The mines reserve small clearings. The press occupies a separate northern clearing with a **14-unit tree-free radius** and a **12-unit-wide southbound exit lane** extending to world Z = -5. Trees whose mature branches overlap either area are permanently removed, without awarding harvested wood. All resource work requires the Dark Elf to travel to the tree or mine. His jobs retain progress while he escapes Santa. No player orders are required.

The press now uses the new red, green, cream and brass snowman factory: a snow hopper, moving press, hinged doors, conveyor rollers and a side magazine containing the actual top hat snowman's hats. Its flywheel sits farther back beside a bolted rear corner housing. The off-centre pin drives an upright slider through a synchronized connecting rod; the shaft moves vertically through a brass-lined side service deck into a green cover, keeping the opening doors clear. The long pin keeps the rod clear of the axle. The building rises and turns into place with dust during the existing 12 seconds of construction work, and becomes solid on completion. It starts manufacturing only after construction is complete and operating coal has been mined. The **20 coal construction cost is separate from operating fuel**. A successful top hat output consumes 2 coal; an empty coal balance, a full/zero press population cap, paused enemies or a blocked output prevents production. The selected press cycle is the waiting interval before each paid assembly. Once coal is charged, one real top hat enemy is placed inside the closed chamber. The taller upper mechanism guides a long grey cylinder through a two-unit stroke; its top stays above the cream roof and its bottom stays inside the chamber throughout the cycle. The ram rises, presses down and retracts (2.2 seconds), then the doors open (0.8 seconds). The same snowman waddles forward along the conveyor over three seconds, descending to the snow at the outlet **4.9 units in front** of the machine centre, or farther out to clear a raised foundation. Only then does it begin normal movement, targeting and hat attacks. The doors close and the ram settles over 1.9 seconds before another cycle can start. There is no duplicate display snowman or teleport at handoff. The walkout is independent of the combat movement-speed slider. The press waits with the same paid enemy if the conveyor is blocked. A snowman in the way tries to move clear. New arrivals initially head away from the press, and touching snowmen step apart before resuming pursuit. The movement speed setting still applies after delivery. The conveyor, press and doors freeze with enemy pause. The enemy remains damageable while exiting and ignores only its own machine collision. The outlet and the first three units of forward travel must be clear; otherwise production waits without spending coal. Raising the population cap does not create snowmen for free. Defeated slots become eligible for a new paid cycle after the selected press-cycle delay. The magazine hats are visual stock; they do not limit output, and the rubber belt treads remain fixed while its rollers turn. Riveted brass straps and panel borders, domed rivet rows and worn enamel with scratches and chips give the native game model a workshop-built finish.

A* routes guide the Dark Elf around trees and solid structures; the world still uses physical collision. This is a prototype with one mine of each type and one press, no building damage, and commander defeat as the current win condition. The entire enemy economy and production chain reset when Play ends.

## Settings

**Single-player only:** press **F2** or click **Settings / Hide settings** at the upper right. Choose **Snowmen**, **Dark Elf**, **General** or **Portals**. The world keeps running while settings are open.

In **Snowmen**, the population slider and **Pause snowmen / Resume snowmen** button stay at the top. Pause stops snowman movement, attacks, hat windups and airborne carrot noses/hats, as well as Dark Elf movement, harvesting, mining, building and factory machinery/production. Santa, tree growth, construction and allied cannons keep running; paused enemies can still be damaged. Factory production and carrot portal timers resume when unpaused. Paused time does not accumulate extra portal outputs. The other four sliders scroll below if your Game view is short:
| Setting | Default | Range and effect |
| --- | --- | --- |
| 1. Move speed | 1.1 m/s | 0–3 m/s. Zero stops horizontal movement; snowmen can still fire. |
| 2. Track Santa | 70% | 0–100%. Zero means wandering; 100% means pursuit. In between, every snowman gets its own tracking weight around the selected value. |
| 3. Attack range | 10 m | 2–25 m. Snowmen need both proximity and a clear line of sight. |
| 4. Press cycle | 12 seconds | 1–60 seconds waiting before paid assembly, plus 7.9 seconds for pressing, walkout and closing (longer if blocked). Also the minimum eligibility delay for a defeated slot. |
| 5. Maximum press snowmen | 14 | 0–500 active press snowmen. Zero removes press snowmen and prevents press production. Raising the limit allows future fuel-paid outputs; lowering it immediately removes excess snowmen. |

Changes apply immediately to existing enemies and subsequent spawns. The Snowmen active/limit counter shows the press population; blocked outputs wait for room. Changing the press cycle affects subsequent paid production and slot eligibility. **Reset defaults** restores the five snowman slider values; it does not change the pause state or General settings. Settings reset when you leave Play mode; they are not saved between sessions.

## Wood and currencies

Santa starts with **0 wood and one wood collector**. The top-right **WOOD** counter shows the shared balance. The **Builders** and **Gatherers** buttons show how many helpers have each role. Click a button repeatedly to select helpers in turn, including those out of view.

**Click a gingerbread man** and choose **Builder**, **Wood collector**, **Pixie dust collector**, **Gatherer** or **Army** in the construction panel. Builders take queued plans and wait between builds. Gatherers seek separate trees and chop automatically. Switching to Builder releases the tree immediately. A builder already working finishes the current construction step before switching. Select Builder again to cancel a pending switch. If no builders exist, confirming a valid plan recruits the nearest eligible non-Army helper as a builder.

**Click a completed Gingerbread House** and choose **Wood collector** (the default), **Builder**, **Pixie dust collector**, **Gatherer** or **Army**. This affects the next and subsequent helpers from that house, including a helper already warming up. Existing helpers and other houses keep their roles. You can also open **Manage house** from the base planner.

A **Gingerbread House costs 20 wood** (two trees). Select a base with a completed house to see **Heat house** and its countdown. Heating starts automatically. Every **30 seconds** of warmth produces one helper beside the house and uses **10 wood**. If there is less than 10 wood or you switch off heating, progress pauses. Switch heating off to save up for another house. A blocked doorway delays the helper without spending wood. Each house runs its own timer and draws from the same supply.

Walk close to a pine (within 4.5 units of its trunk), stop moving and **hold R for 2.5 seconds**. The nearby-tree prompt shows chopping progress. Releasing R, moving or leaving reach interrupts the chop. You cannot harvest through walls or other intervening obstacles. Holding R prevents bazooka fire.

A completed chop awards **10 wood** immediately, plays a falling animation, and leaves a small stump. A felled tree no longer blocks movement. It can only award wood once per harvest cycle.

In **Settings > General**, use **Tree regrowth delay** (5–300 seconds, default 60). The delay is measured from the completed chop, and changes also affect trees waiting to regrow. Once the delay expires, the tree grows back over two seconds. Regrowth waits if a character occupies the tree's space; collision returns when the fully grown tree is clear. You can harvest it again afterwards. Trees removed to make construction or spawn clearings stay removed.

Wood balances survive Santa respawning. Resource balances, felled trees and settings reset on leaving Play mode. Santa's igloos, walls, workshop and cannon upgrades remain free. The Dark Elf pays the mine and press costs listed above from his own balances.
## Sound and music

Each projectile has a separate launch and impact sound: the bazooka has a bassy whoosh and low impact, igloo cannons a short thump and icy crack, and carrot noses a higher pew and light hit/pop. Impact sounds play on collision with targets or scenery; a projectile expiring in flight makes no impact sound. A gentle original winter-themed music loop plays in Santa scenes.

Open **F2 > General** for the two shared audio sliders: **Music volume** and **Sound effects**. The effects slider controls every weapon launch and impact sound together; the music slider controls background music independently. Set either slider to zero to mute it. Music keeps playing while snowmen are paused. Volumes reset when Play ends.
## Keeping this guide current

Update this file whenever controls, UI labels, construction rules/times, scene startup or player-visible behaviour changes. Check the actual scripts and current gameplay; do not document planned features as available.

The minimap’s **Follow Santa** button tracks Santa in either character mode, including when he is building bases autonomously. **Follow Evil Dwarf** tracks the dwarf. **Home** returns the camera to your playable character. Choosing another follow target stays active until you pan, select a different target or press Home.

The faction-choice command-line option is `-dtnp-faction santa` or `-dtnp-faction dwarf`, used with `-dtnp-host` or `-dtnp-join ADDRESS`. Each player has a separate wallet, workforce, buildings and production. Use the new matching complete build on both PCs; it is incompatible with the older fixed-role protocol.

Current complete Windows release: `Builds/Windows-2026-12-21-SnowmanColours`. Copy the whole folder, or use `Builds/DefendTheNorthPole-SnowmanColours-Windows-2026-12-21.zip`. Both PCs must use this same build. In dwarf mirror matches, both opposing normal-snowman buttons are black, and the opposing top-hat snowman's coat, sleeves and buttons are black. Your own snowmen retain their original colours.
