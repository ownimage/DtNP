SUPPLIED SANTA MESH

Source: Downloads/santa.glb, preserved byte-for-byte as Source/santa.glb.
SHA-256: 755eb595825553e6ab0576b399c2c6b528d64176fedb6672dbcfbac4e32b94ac

The source GLB has 24,646 vertices / 29,493 triangles. The intact upper body,
launcher and boots use the source texture. Incomplete lower trousers/cuffs are
replaced by a 600-vertex / 960-triangle skinned clothing mesh; the combined
playable visual renders 28,107 triangles. The supplied mesh has
a fused hand/coat and an existing modeled launcher. Its intact upper firing pose
is preserved; smooth lower-clothing weights let the original Humanoid locomotion and
jump controller animate the legs. The retained boots follow the foot bones. Aiming turns/leans the visual together. The
left hand remains on the hip. General independent arm animation is not provided.

The modeled launcher is the single working weapon. Its runtime root contains the
calibrated muzzle only; no second generated tube is displayed. Existing projectile
rules, audio, player controls, controller and collider are retained.

Regenerate using Tools/Art/extract_santa.py, then the explicit Unity menu:
Tools > Defend the North Pole > Import Supplied Santa Mesh.
No Blender or glTF package is needed for this final importer. Source-specific
barrel calibration is in SantaImportedMesh.cs and Source/BarrelAxis.json.
Previous Santa assets remain available. See AGENTS.md and the preparation report.
