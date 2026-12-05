SNOWMAN FACTORY - 2026-12-05

SnowmanFactory.glb is the self-contained glTF 2.0 deliverable. It has embedded
textures/materials and a single eight-second ProductionCycle animation at 30 fps.
SnowmanFactory.blend contains editable geometry, keyed rigid parts and the studio
preview setup. The studio floor, lights and camera are excluded from the GLB.

The snowman uses the actual game's evaluated source-pose body and separate hat.
The split matches the existing authored Unity mesh: 21,757 body triangles and
6,274 hat triangles. All three dispenser hats reuse that exact hat geometry,
UVs and original textures, with its tilted brim straightened for the shelves.
The visible snowman is a rigid demonstration prop; it does not replace the
gameplay enemy's rig, scripts, damage or hat attack.

Moving roots: Flywheel_Axle, Connecting_Rod_Pivot, Horizontal_Slider, Press_Ram,
Door_L_Hinge, Door_R_Hinge, Operating_Lever, Conveyor_Roller_00 through _04,
Demo_Snowman_Output and its separate Game_TopHatSnowman_Hat.

MECHANISM
The wheel turns once every two seconds. Its pin is offset 0.48m from the axle,
with a 1.95m rod giving a 0.96m slider stroke. The pin is 1.06m long and carries
the rod forward of the fixed axle cap: minimum depth separation is 0.395m.
Only one eccentric pin exists, parented to the rotating wheel and continuously
aligned with the connecting-rod eye. No separate peg sits ahead of its sweep.
The eccentric pin also clears the centre hub radially by 0.095m. Baked sampling
checks the complete revolution; no runtime constraints or drivers are needed.

ANIMATION AND ENGINE USE
The eight-second clip closes the doors, runs the press, seats the actual game
hat, opens the doors, advances the display snowman and resets. Wheel, rod,
slider and rollers run throughout the clip. Roller rotation is animated; the
rubber belt and raised treads do not scroll. Shelf hats are separate rigid props;
they do not feed automatically from shelf to snowman. No physics, collision
meshes, sound or gameplay spawning is included. The display snowman is hidden
using scale during reset. Output_Spawn_Point is an explicit marker for later
engine integration. The file is an art deliverable, not installed in any scene.

Dimensions are in metres; Blender is Z-up, exported glTF is Y-up. Front/output
is Blender -Y / glTF +Z. Foundation footprint is 8.7 x 5.9m. The demonstration
snowman retains the game's 2.45m source-pose height. Scale the entire root when
integrating with a particular building footprint, preserving child transforms.
Total visible geometry is approximately 127,000 triangles including the actual
snowman and three full-detail hats. This is a detailed prop, with no LODs.
The Blender file supports further topology/LOD optimization. Enamel uses plain
PBR material colours; only the original snowman/hat uses image textures.

UNITY INTEGRATION (2026-12-05)
The native game version is Assets/Resources/Buildings/SnowmanFactory.prefab,
with generated meshes, URP materials and ProductionCycle.anim under
Assets/Buildings/SnowmanFactory. No glTF package is installed. Recreate inputs
with python Tools/Art/extract_factory_unity.py, then use Tools > Defend the
North Pole > Import Snowman Factory. Generated native asset GUIDs are retained.
The standalone GLB and Blender file remain editable art sources; their cosmetic
snowman is excluded from the runtime prefab. Actual paid top hat enemies are assembled inside the closed chamber, then waddle
along the conveyor to the outlet 4.9 units south before combat AI activates.
The ram rises/presses/retracts before doors open; occupancy and pause hold delivery
without duplicates or extra charges. Native riveted bands and borders, rivet rows
and EnamelWear.png scratches/chips are added by FactorySurfaceDetails.Build;
the standalone GLB/Blender finish is unchanged. Portals create regular carrot snowmen.
SnowmanFactoryMachine samples one native synchronized clip using production
progress, holds open for ready output, closes after success and respects enemy
pause. Existing coal/cap/clearance rules still govern gameplay. Root Instructions.md
contains the complete player guide. No scene assets or build settings are changed.

VERIFICATION
build-report.json records source geometry, crank dimensions and build checks.
validation-report.json checks the actual exported GLB, index bounds, finite
accessors, embedded resources, source-mesh counts, animation duration, linkage
alignment and rod/axle separation. The GLB was also reimported into Blender and
rendered through a wheel revolution (Crank-clearance.gif). Full and closed-door
previews are provided. This does not claim Unity gameplay or collision testing.

REBUILD (from project root, Blender 4.4)
blender -b --python Tools/Art/build_snowman_factory.py -- P:/git/DtNP
python Tools/Art/check_snowman_factory.py
blender -b --python Tools/Art/preview_snowman_factory.py -- P:/git/DtNP
The build reads the current source restpose, rigdata, textures and authored
Unity body index buffer. It writes only this standalone ArtSource directory.
