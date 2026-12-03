Evil Dwarf - imported character asset

Prefab: Assets/Characters/EvilDwarf/Evil Dwarf.prefab
Drag the prefab into a scene to inspect it. The root is grounded, with a
1.8-unit rest-pose height. Source scale and joint transforms are retained
inside the Imported rig wrapper.

The supplied 22-joint skeleton, four-weight skinning, UVs and textures are
preserved. The source contains no animation clips. It has nonstandard joint
names/hierarchy and is not a validated Unity Humanoid avatar. Animation
retargeting will need a separate rig assessment. No Animator controller,
collider, movement, health, enemy AI or scene spawning is assigned yet.

Source/Evil-Dwarf-Rigged.glb is the unchanged user-supplied original.
Source/Source.json records its SHA-256 and geometry counts. Native mesh and
URP/Lit assets render without an additional glTF package.

To regenerate this specific asset:
python Tools/Art/extract_evil_dwarf.py <input.glb> Assets/Characters/EvilDwarf/Source
Then use Tools > Defend the North Pole > Import Evil Dwarf in Unity.
Stop Play first. The explicit importer overwrites its generated prefab,
mesh and material while retaining existing asset GUIDs. It does not run
automatically, modify scenes or change the build settings.
