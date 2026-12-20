# 3D Gen Studio for Defend the North Pole

Checked **20 December 2026**. See [Tools.md](Tools.md) for the wider local-tool and film workflow.

## What is connected

The MCP integration responds successfully. I read its settings, workflow library and hardware statistics: it reports your **RTX 4090 with 24 GB VRAM**, about **64 GB system RAM**, and an accessible ComfyUI workflow library. The Git-backed reference-preparation workflow below is also imported. Its tools expose image/mesh generation, mesh inspection and repair, UVs, baking, LODs, collision, rigging, animation, procedural trees/buildings, VFX and export.

**ComfyUI is running:** `http://127.0.0.1:8188/system_stats` returned HTTP 200, version **0.43.0**, and the CUDA RTX 4090. **Ollama is running:** `http://127.0.0.1:11434/api/version` returned HTTP 200, version **0.40.24**; its installed model list is readable too. Both were checked on 20 December 2026 using normal host access. The restricted shell cannot reach them; its earlier timeouts do not indicate a server failure. Use normal host execution for local API calls rather than changing server bindings.

ComfyUI's configured folder is `P:\git\ComfyUI`; managed startup and auto-start are off. Mesh tools are configured on port 8200, rig tools on 8300, but their health and the TRELLIS2 mesh workflows have not been exercised here. A successful service check does not establish model or mesh readiness. No Unity import was performed for this documentation.

## Give me an asset brief

Specify the gameplay role, reference images, height, moving parts, required animations, approximate budget and destination. For example:

> Use 3D Gen Studio and local ComfyUI to make one stylised Christmas ore cart for DtNP. Match our dwarf mine art. It is 1.5 metres long, with separate wheels, no ground pedestal, one material and a 2K atlas. Aim for 5,000 triangles, with two cheaper LODs and simple collision. Keep the original high-detail version. Export a Unity-ready candidate into a new ArtSource folder and show front/back renders. Use no paid APIs. Stop after one candidate for review.

For image-to-3D, use a clean silhouette, plain background, even lighting and an unobstructed whole object. Supply consistent front/back/side views when possible. For characters, separate arms, legs, clothing and carried tools in the reference; use an A/T pose. A hand fused into a coat or weapon is expensive to repair later. Keep mechanisms as separate parts; a generated static mesh does not make functional hinges, conveyors or wheels.

## Prefer the local workflow route

Two useful entries already in your library are:

| Saved workflow | Inputs and saved defaults |
| --- | --- |
| **Unity Textured Mesh TRELLIS2 30k** — ID 95 | One source image; 30,000 target faces; seed 42; cascade resolution 1024; 2048 texture. |
| **Unity Textured Mesh TRELLIS2 Multi Image 30k** — ID 141 | Front, back, left and right images; the same face, seed, resolution and texture defaults. |

These are **discovered workflows, not verified successful runs**. Their names do not certify topology, triangle count or Unity compatibility. Read the graph and check its installed models/custom nodes before assuming every stage runs locally. Both expose **Fill Holes**, defaulting to true: check this carefully for doorways, hollow machinery, wings and deliberately open surfaces.

For local generation, I use `list_workflows` to select an entry, then `run_workflow`. The separate `generate_image` and `generate_mesh*` tools invoke configured external providers; a local MCP connection does not make those cloud calls free.

Use a **Graph** project to see the reference → mesh → cleanup chain, **Kanban** for manual review stages, and **Batch** for approved variations. In graph automation, connect inputs before running and pass the target `nodeId` so the result appears in the intended node.

TRELLIS.2's upstream implementation specifies at least 24 GB GPU memory and testing on Linux. Your GPU meets that stated minimum, but Windows wrappers, resolution and other GPU applications affect whether a particular workflow fits. Start with the existing setup and one modest test. [Upstream requirements](https://github.com/microsoft/TRELLIS.2#-installation).

## Turn a promising result into a game asset

1. **Inspect and preserve.** Keep the original textured mesh, reference, seed, workflow/model versions and licence. Run `inspect_mesh`; examine front, back and underside renders. Check silhouette from our high RTS camera as well as close up.
2. **Repair and reduce.** Remove unwanted stands/debris after `describe_mesh`. Repair selectively; retopologise or optimise only where needed. The workflow's 30k setting is a starting point: repeated scenery usually needs less geometry and fewer materials. Profile representative groups in Unity before fixing budgets.
3. **UV and bake.** Preserve the textured high-poly source, unwrap the final low-poly mesh, then bake the source detail onto it. UV changes invalidate old texture placement. Simplification can stall at UV seams: read the achieved ratio and seam-limit report. Breaking seams may require fresh UVs and rebaking.
4. **Rig and animate.** Finish topology first. Inspect the parts and skeleton; rigidly attach tools/armour to appropriate bones. Use `inspect_rig`, preview deformation and review animation filmstrips before saving. Test feet, hands and weapon clearance; automatic rigging is a starting point.
5. **Prepare engine variants.** Set metre scale, facing and ground pivot; generate LODs and simple collision. Check actual counts and hull shapes. Keep arches and exits traversable. Animation and static collision require different treatment.
6. **Export and validate.** Use `convert_mesh_fbx` with the `unity` preset for FBX; `export_mesh` copies GLB. Stage outputs in a new `ArtSource/3DGenStudio/<AssetName>` folder. Validate URP materials, texture channels, normals, alpha, scale, animation and collision in a scratch Unity project before integration. Roughness may need conversion to Unity smoothness; copied materials are not automatically correct.

Our current project uses explicit native importers for several supplied GLBs. Exporting another GLB does not automatically create a compatible Resources prefab. Preserve existing `.meta` GUIDs, original scenes, characters and imported animation packs. Do not repurpose the current `Raw Images/Textured_mesh*.glb` files: they are the pixie source.

## Get more done with fewer iterations

Approve one asset before making variants. Then use a **Batch** project for a small matrix of seeds/colours followed by cleanup stages. Continue completed batches rather than restarting them. Tag assets consistently, and retain the source-to-export history. For exact architectural layouts or mechanical parts, use procedural building tools or Blender/CAD rather than repeatedly regenerating an approximate mesh.

Useful follow-up request:

> Inspect the approved cart, make four local colour variants, and produce a contact sheet plus triangle/material counts. Reuse completed results. Queue GPU jobs one at a time and do not overwrite the approved source.

The MCP does not expose every interactive editor operation: sculpting, pixel painting, projection and applying baked maps to materials may still need the app UI or Blender. VFX export also needs a compatible engine importer. Use previews and an actual Unity check as the acceptance step; a successful tool response alone does not prove the asset works in our game.

## Workflows, Git and usage

Reusable sources live in [Tools/Workflows](Tools/Workflows/README.md). The new **DtNP Reference Prep Local 1024** workflow is imported into this installation's library (ID 246); its portable [API graph](Tools/Workflows/ComfyUI/reference-prep.api.json) and [import metadata](Tools/Workflows/ComfyUI/reference-prep.integration.json) live in the repository. It resizes an opaque reference without cropping or model inference. Choose a real input before running; it does not preserve transparency. Library IDs are local conveniences, not portable backups.

Fresh verification on 20 December 2026: MCP inspection/import accepted its inputs/output, and a direct ComfyUI API run on an existing local reference completed successfully and saved a 1024 × 1024 PNG. The MCP graph-node execution path, transparent images and mesh production were not tested by that resize check.

Edit/version workflow sources here and reimport deliberate revisions. Save generated candidates, caches and model weights outside Git. The existing TRELLIS2 library workflows still need their actual graphs exported before Git can reproduce them; recording their names and parameters alone is insufficient.

These additions need **no extra subscription or paid API usage**. Local mesh/image generation uses your hardware; asking this chat to prepare, monitor or review it still uses the normal chat allowance. Changes to cloud-provider nodes, paid models or chat-intensive iteration can increase paid usage and should be identified before they are introduced. Higher local resolution or larger batches mainly increase VRAM, runtime, storage and electricity. Keep a small first run and reuse successful stages; no usage saving percentage has been measured.
