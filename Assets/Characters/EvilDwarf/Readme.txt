Evil Dwarf - imported character asset

Prefab: Assets/Characters/EvilDwarf/Evil Dwarf.prefab
Drag the prefab into a scene to inspect it. The root is grounded, with a
1.8-unit rest-pose height. Source scale and joint transforms are retained
inside the Imported rig wrapper.

The supplied 22-joint skeleton, hierarchy and inverse bind matrices are
preserved. The native derivative repairs shield weights and the axe grip as
described below. Original extracted textures remain untouched under Source; the
native material uses the shield-only reference-matched atlas described below. The source contains no animation clips. It has standard Mixamo
limb names but is not a validated Unity Humanoid avatar. Generic animation
targets its supplied transforms directly. No Animator controller,
collider, movement, health, enemy AI or scene spawning is assigned yet.

Source/Evil Dwarf.glb is the unchanged replacement from Raw Images (2026-12-05).
It contains 33,293 vertices and 31,119 triangles, with a complete left arm
and standard LeftUpLeg/LeftLeg joints. Source/Evil-Dwarf-Rigged.glb remains
available as the previous source; do not use it to regenerate the new model.
Source/Source.json records its SHA-256 and geometry counts. Native mesh and
URP/Lit assets render without an additional glTF package.

To regenerate this specific asset:
python Tools/Art/extract_evil_dwarf.py "Raw Images/Evil Dwarf.glb" Assets/Characters/EvilDwarf/Source
Then use Tools > Defend the North Pole > Import Evil Dwarf in Unity.
Stop Play first. The explicit importer overwrites its generated prefab,
mesh and material while retaining existing asset GUIDs. It does not run
automatically, modify scenes or change the build settings.

Dark Elf gameplay derivative (updated 2026-12-05):
Assets/Resources/Enemies/DarkElf.prefab uses this source as the fast, protected
Dark Elf. DarkElfAnimations contains original generic idle/run/axe-work clips,
avatar and controller. Run/working clips target the replacement skeleton;
both legs and arms participate in running. Rebuild the derivative after
importing the source with Tools > Defend the North
Pole > Build Dark Elf Industry Assets. The source prefab above remains a raw
rigged asset; rebuilding it does not rebuild the gameplay derivative. Read
root Instructions.md for mines, resource costs, production and settings.
Runtime height remains 2.55 units; movement speeds, collision capsule, protection, industry,
camera-follow controls and resource costs are unchanged. Restart Play to
recreate the actor. Existing standalone builds require rebuilding.

Rig and work correction (2026-12-06): the shield, rim and boss have a single
rigid left-hand attachment. Four closed curled leather fingers replace the
three-knuckle silhouette; the supplied palm, thumb and cuff remain. The native
mesh contains 33,653 vertices and 31,823 triangles, including the added fingers.
The axe head is turned about its socket to present its blade, while the handle
and source wrist-to-forearm rotation stay in their natural grip. The working
clip no longer applies the former large wrist twist. EvilDwarfRigRepair runs
only through the explicit importer and preserves source bytes and textures.
The dwarf approaches tree trunks
closely, with a worker-only exception for the selected tree's branch
collisions, and mines at the stone mine's front / coal mine's east rock bank. Trunks and
other actors' branch collisions stay solid. Construction retains its wider
clearance while structures rise and turn.

Shield artwork (2026-12-06):
The black coiled dragon now matches Raw Images/Evil Dwarf.jpeg more closely:
clear snarling head, swept spines and curling tail on pale vertical wood.
Shield/Dragon-Wood-Albedo.png was generated with the built-in image_gen tool.
Shield/EvilDwarf-ShieldBaseColor.png bakes that art into the supplied UVs.
Shield/EvilDwarf-ShieldMetallicSmoothness.png gives the painted wood a matte finish.
The native material and explicit importer use this atlas; both raw and gameplay
prefabs share it. That artwork-only change retained geometry and skinning;
the later native rig corrections above change weights, the grip and work clip.
Source bytes and textures remain intact. Reproduce the artwork with
python Tools/Art/bake_dark_elf_shield.py (Pillow).
Calibration and triangle IDs apply only to the replacement source SHA above.
See Shield/Readme.txt for the exact generation prompt and asset provenance.

Fresh rig verification (2026-12-06): isolated Unity 6000.6.8f1 passed
291 idle/run/work poses, rigid shield measurements, unchanged local wrist
rotation, normalized weights, valid bones/bindings and live run/work states.
Both Santa scenes passed actual blade contact with trunk/stone/coal surfaces
and the complete seven-tree/two-mine/factory chain with three paid outputs.
Grip and chopping renders were inspected. Tools/Art contains the verification
helpers; root AGENTS.md records evidence paths and limitations. Restart Play
to recreate the actor. No standalone executable was rebuilt.
