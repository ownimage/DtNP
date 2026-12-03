# Defend the North Pole — player instructions

## Starting the game

Open `Assets/Scenes/SantaExploration.unity` or `Assets/Scenes/NorthPoleBaseBuilding.unity` in Unity. Wait for imports and compilation, press Play, then click inside the Game view to give it keyboard focus. Stop and restart Play after changing runtime gameplay scripts. The older `SnowmanExploration` scene has movement and camera controls, but no Santa combat or base building.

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
| Middle mouse drag | Pan to inspect another area. |
| Home / Follow Santa button | Recenter the camera and resume following Santa. |
| Minimap click | Move the camera to that part of the world. |
| + / - buttons or camera slider | Narrow / widen the view without lens distortion. |
| M / Show or Hide minimap button | Toggle the minimap; camera controls remain available. |
| Move mouse | Position the aiming cursor. |
| Hold left mouse button | Aim and repeatedly fire the bazooka. |
| Hold right mouse button | Aim without firing. |
| F near an amber flag | Select the nearest base site within 10 units. |
| Left-click construction buttons | Order construction or choose an igloo to upgrade. |
| F2 / Settings button | Show or hide Snowmen and General settings. |
| Hold R near a tree | Stand still and chop for 2.5 seconds to collect 10 wood. |
| Drag settings sliders | Change enemy behaviour immediately. |

Santa faces his travel direction while moving. When stationary, aiming turns him into a firing stance. A shot briefly waits for the turn to finish, so it leaves the barrel in the new direction. Short clicks are retained for up to 0.4 seconds while turning; holding fire continues firing once aligned. Clicks on the construction, settings, currency, camera or minimap panels do not fire the bazooka. Scrolling over those panels does not zoom the camera; use the camera slider/buttons or scroll over the world. The numbered igloo selectors are on-screen buttons, not keyboard shortcuts. The Snowmen tab can pause enemies; this does not pause Santa or construction. There are currently no full-game pause, inventory management, save/load, manual cannon-fire or RTS unit-order controls.

## Camera and minimap

Santa scenes use a high, angled **orthographic RTS camera**. It starts following Santa from above and afar. Zoom changes the visible area rather than widening a perspective lens, so it has no wide-angle distortion. Use the mouse wheel over the world, or the **+ / - buttons and zoom slider** beside the minimap. The default size is 24, adjustable from 10 (closer) to 80 (wider).

**Middle-drag** to pan, or **left-click the minimap** to inspect a distant location. This moves the camera, not Santa. Click **Follow Santa [Home]** or press **Home** to return to him and resume following. Q/E rotate around the current focus. Walking remains relative to the camera's facing direction.

The minimap is visible at the upper left on starting Play. It shows the complete **440 × 440 unit world**, with north (+Z) at the top. **Green** marks Santa, **gold** marks base sites, **red** marks live snowmen and **blue** marks enemy spawn points. Completed bases have a cyan centre. The white outline shows the current camera footprint. Enemy markers update as enemies move, die or respawn; this is an overview with all enemies visible, without fog of war.

Press **M** or click **Hide minimap / Show minimap** to toggle the map. The Follow Santa and zoom controls remain visible even when the map is hidden. The older snowman-only exploration scene retains its original close follow camera.
## Building an outpost

1. Find an amber flag: Holly Clearing is south of the start at `(0, -14)`, Aurora Ridge northwest at `(-14, 13)`, and Frostpine Camp northeast at `(14, 13)` (world X/Z coordinates). The construction panel lists distances before you select a site.
2. Walk within 10 units of a flag and press **F**. Use the panel at the bottom left of the Game view.
3. Click **Build first igloo**. An elf appears, walks to the work point and hammers as the building appears. The igloo takes eight seconds of work, plus travel time.
4. Optionally select igloo **1** and click **Install roof cannon**. Installation takes six seconds of work plus travel. A completed cannon automatically aims at and shoots nearby snowman targets; no firing input is needed.
5. Click **Build circular fort walls** after the first igloo is complete. This takes twelve seconds of work plus walking between work points. Leave the elf time to finish his route.
6. Completed walls unlock **Add next corner igloo**. Add up to three more igloos (four total per site), eight seconds of work each. The corresponding wall sections are removed to make room.
7. Use the numbered **Upgrade igloo** buttons to choose each completed igloo, then install its roof cannon. Each igloo supports one cannon.

Each site has its own elf and can run one construction job at a time. Different sites can work simultaneously. Return within range to place another order; press F near another flag to switch sites. A disabled construction button means the elf is busy, you are out of range, a prerequisite is missing, or the building/upgrade limit has been reached. Progress is shown in the panel and above the site.

Completed buildings are solid. Enter igloos through their arched tunnels and the fort through its permanent gate between the south and east igloos. Santa is moved clear if completion would trap him. Buildings are free in this prototype; there is no cancellation or queue. Construction resets when you leave Play mode.

## Exploring and combat

The snowfield is 440 × 440 units, eight times the original width and depth. Gentle hills and dips surround the level starting and construction area. Invisible boundaries mark the outer edge. Use the forest clearings to move around trees.

Enemy snowmen now use the supplied textured model (green winter hat, red scarf and gold star buttons). By default, up to fourteen enemy snowmen emerge from four ice-blue spawn beacons at world X/Z coordinates `(-32, -32)`, `(32, -32)`, `(-32, 32)` and `(32, 32)`. They move slowly, mixing wandering with pursuit of Santa. Each has a different, stable tracking tendency. Trees, buildings and other enemies block their movement; local steering helps them go around obstacles, but it is not full pathfinding through complex forts.

When close enough and with a clear line of sight, snowmen shoot their carrot noses at Santa every 2.8 seconds. A nose flies straight at 12 units/second, so you can dodge it; solid scenery blocks it. Their noses regrow after firing. Each nose hit removes 2 health, with at most one damaging hit per second so crowds drain health slowly. Santa has a green-to-red health bar above his head, matching the snowmen; there is no corner health panel. The bar animates down as damage is taken; there is no passive health drain. At zero, he respawns at his original starting point with full health and three seconds of protection. This leaves construction intact.

Three direct bazooka hits defeat a full-health snowman. Rockets can also damage nearby enemies, with obstacles blocking splash damage. Roof cannons automatically engage visible enemies within 22 units. Defeated enemies respawn at the beacons after the configured delay, up to the selected population limit. A blocked or occupied spawn position waits for space; snowmen do not spawn within eight units of Santa. Wood can now be gathered from trees; scripted wave progression is not implemented.

## Settings

Press **F2** or click **Settings / Hide settings** at the upper right. Choose **Snowmen** or **General**. The world keeps running while settings are open.

In **Snowmen**, the population slider and **Pause snowmen / Resume snowmen** button stay at the top. Pause stops enemy movement, attacks, new spawns and airborne carrot noses. Santa, tree growth, construction and allied cannons keep running; paused enemies can still be damaged. Spawning resumes when unpaused, including any expired respawn delays. The other four sliders scroll below if your Game view is short:
| Setting | Default | Range and effect |
| --- | --- | --- |
| 1. Move speed | 1.1 m/s | 0–3 m/s. Zero stops horizontal movement; snowmen can still fire. |
| 2. Track Santa | 70% | 0–100%. Zero means wandering; 100% means pursuit. In between, every snowman gets its own tracking weight around the selected value. |
| 3. Nose firing range | 10 m | 2–25 m. Snowmen need both proximity and a clear line of sight. |
| 4. Respawn delay | 12 seconds | 1–60 seconds after defeat. Lower values bring defeated enemies back sooner. |
| 5. Maximum snowmen | 14 | 0–500 active enemies. Zero disables enemies. Raising the limit fills spare places gradually; lowering it immediately removes excess enemies. |

Changes apply immediately to existing enemies and subsequent spawns. The active/limit counter shows current population; occupied spawn areas may take longer to fill. Changing the respawn delay also affects enemies already waiting to return. **Reset defaults** restores the five snowman slider values; it does not change the pause state or General settings. Settings reset when you leave Play mode; they are not saved between sessions.

## Wood and currencies

The currency panel above settings shows **Wood**, **Stone** and **Coal**. All start at zero. Wood is currently the only collectible currency; stone and coal are displayed for later additions.

Walk close to a pine (within 4.5 units of its trunk), stop moving and **hold R for 2.5 seconds**. The nearby-tree prompt shows chopping progress. Releasing R, moving or leaving reach interrupts the chop. You cannot harvest through walls or other intervening obstacles. Holding R prevents bazooka fire.

A completed chop awards **10 wood** immediately, plays a falling animation, and leaves a small stump. A felled tree no longer blocks movement. It can only award wood once per harvest cycle.

In **Settings > General**, use **Tree regrowth delay** (5–300 seconds, default 60). The delay is measured from the completed chop, and changes also affect trees waiting to regrow. Once the delay expires, the tree grows back over two seconds. Regrowth waits if a character occupies the tree's space; collision returns when the fully grown tree is clear. You can harvest it again afterwards. Trees removed to make construction or spawn clearings stay removed.

Wood balances survive Santa respawning. Resource balances, felled trees and settings reset on leaving Play mode. Buildings are still free in this prototype; resource costs have not been assigned yet.
## Sound and music

Each projectile has a separate launch and impact sound: the bazooka has a bassy whoosh and low impact, igloo cannons a short thump and icy crack, and carrot noses a higher pew and light hit/pop. Impact sounds play on collision with targets or scenery; a projectile expiring in flight makes no impact sound. A gentle original winter-themed music loop plays in Santa scenes.

Open **F2 > General** for the two shared audio sliders: **Music volume** and **Sound effects**. The effects slider controls every weapon launch and impact sound together; the music slider controls background music independently. Set either slider to zero to mute it. Music keeps playing while snowmen are paused. Volumes reset when Play ends.
## Keeping this guide current

Update this file whenever controls, UI labels, construction rules/times, scene startup or player-visible behaviour changes. Check the actual scripts and current gameplay; do not document planned features as available.
