Dark Elf shield artwork - 2026-12-06

Reference: Raw Images/Evil Dwarf.jpeg supplied by the user.
Generated with the built-in image_gen tool, then projected into the existing
source-pose shield UVs by Tools/Art/bake_dark_elf_shield.py (Pillow required).
Dragon-Wood-Albedo.png is the flat generated input.
EvilDwarf-ShieldBaseColor.png is the 2048px game-ready character atlas.
EvilDwarf-ShieldMetallicSmoothness.png makes the wood matte while retaining
the other surfaces. The UV bake now uses unmirrored horizontal sampling, reversing the previous
projection so the dragon faces forwards on the worn shield (2026-12-06).
Original textures and GLB remain untouched under ../Source.
Existing mesh, UVs, rig, rim, rivets and central boss remain intact.
EvilDwarf.mat and EvilDwarfImport select the baked atlas for both prefabs.

Exact generation prompt (built-in mode):
Use case: stylized-concept. Asset type: flat square game texture for the FRONT WOODEN FACE of the dwarf's round shield. Reference image: match the black coiled dragon emblem on the shield in the supplied character illustration. Create a perfectly front-on, orthographic, undistorted square texture: off-white weathered vertical wooden planks filling the entire square, with a large bold black circular coiled dragon painted in the center. Horned dragon head near upper right facing right, open snarling mouth, swept spines around the upper left and long curling tapering tail circling the lower half, just like the supplied shield. Emblem occupies 85 percent of image width and height and reads clearly at small game scale. Light believable scratches/chipped black paint, mostly intact silhouette. The center can have a clean open pale area because a REAL metal boss mesh will sit over it. NO painted metal boss, NO rim, NO rivets, NO shield outline, NO character, NO perspective, NO shadows or lighting gradients, NO text. Only flat albedo of pale wood and black dragon, square full bleed.
