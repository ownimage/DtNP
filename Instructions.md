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
| Q / E | Orbit the camera left / right. |
| Mouse wheel | Zoom the follow camera in / out. |
| Move mouse | Position the aiming cursor. |
| Hold left mouse button | Aim and repeatedly fire the bazooka. |
| Hold right mouse button | Aim without firing. |
| F near an amber flag | Select the nearest base site within 10 units. |
| Left-click construction buttons | Order construction or choose an igloo to upgrade. |

Santa faces his travel direction while moving. When stationary, aiming turns him into a firing stance. Construction-panel clicks do not fire the bazooka. The numbered igloo selectors are on-screen buttons, not keyboard shortcuts. There are currently no pause, inventory, save/load, manual cannon-fire or RTS unit-order controls.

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

Fourteen stationary snowman practice targets spawn near the starting area. Aim with the mouse; three direct rocket hits defeat a full-health target. Rockets can also damage nearby targets, but obstacles block splash damage. Roof cannons automatically engage visible targets within 22 units. There are no attacking waves or resource gathering yet.

## Keeping this guide current

Update this file whenever controls, UI labels, construction rules/times, scene startup or player-visible behaviour changes. Check the actual scripts and current gameplay; do not document planned features as available.
