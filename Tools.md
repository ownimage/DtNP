# Local tools for DtNP and a 15-minute CGI film

Researched **20 December 2026**. These are practical recommendations, not an installation or performance report. The 3D Gen Studio MCP responds and reports your **RTX 4090 / 24 GB VRAM and approximately 64 GB RAM**. You report having Blender, ComfyUI, Ollama, EasyCad and Photoshop. See [3DGenStudio.md](3DGenStudio.md) for the connected asset pipeline.

**Verified running on 20 December 2026:** ComfyUI **0.43.0** at `http://127.0.0.1:8188` and Ollama **0.40.24** at `http://127.0.0.1:11434` returned HTTP 200 using normal host access. ComfyUI sees the CUDA RTX 4090, and Ollama's model inventory is accessible. The restricted tool process cannot reach these endpoints; use normal host execution for local HTTP rather than treating that restriction as a stopped server. The [service checker](Tools/Workflows/check_services.py) repeats these read-only checks.

## Can your PC save ChatGPT credits?

**Yes.** I can write Blender/Python scripts, prepare ComfyUI workflows, submit work through available local interfaces and review the results. Your GPU can do the rendering and local model inference. The best savings come from preparing a reusable job once and running many variants or frames without asking ChatGPT to supervise each one.

There are three distinct arrangements:

| Arrangement | What runs locally | What still uses a remote service |
| --- | --- | --- |
| This chat directs Blender, FFmpeg or a local ComfyUI workflow | Geometry processing, rendering, encoding or local AI generation | My planning, tool orchestration and review in this chat. |
| This chat calls a genuinely local Ollama model | The delegated text/model work | My requests and review here. Local replies brought back into chat also add context. |
| A **separate Codex CLI session using Ollama** | The coding assistant's model inference and local tools | Any separately enabled cloud models, web services or paid tools. |

MCP is a tool connection protocol. It does not supply models, GPU memory or free API usage. A ComfyUI workflow can contain paid API nodes, and Ollama also offers cloud models: select locally downloaded models and inspect the workflow. ChatGPT and API billing are separate; do not assume a third-party provider call is included in your subscription. [OpenAI billing guidance](https://help.openai.com/en/articles/9039756-managing-billing-for-chatgpt-and-the-api-platform).

**No extra subscription or paid API calls are needed for the supplied starter workflows.** Authoring and reviewing them here uses the normal chat allowance. Larger local batches, more frames or higher local resolution increase runtime, memory, disk use and electricity, rather than automatically charging ChatGPT for their tokens/frames. More chat supervision, bigger contexts, repeated reviews, or a change to a cloud provider can increase paid usage. I will call out such proposed changes and any known cost before introducing them; actual quota remaining and exact savings cannot be inferred from your GPU or service versions. This is guidance for our work, not an automatic subscription/update monitor.

## Tools worth using

An MCP is **optional for all the tools below** where a suitable script/API exists. “Can automate” means after the application and needed dependencies are installed and reachable; it does not mean this session has a dedicated connector for it.

| Tool / cost | What I can do and how to get the best out of it | Connection needed |
| --- | --- | --- |
| **Blender — free, open source; already owned** | Write Python for models, rigs, scene assembly, cameras, materials, exports and render batches. Keep editable `.blend` sources; make reusable scene templates. Use EEVEE for fast previews and compare Cycles for final shots. | **No MCP needed:** Python and background CLI. A community Blender MCP is optional for interactive inspection. [CLI reference](https://docs.blender.org/manual/en/5.4/advanced/command_line/arguments.html). |
| **ComfyUI — free local software; already owned** | Build reproducible image, texture, background-removal and video workflows. Save workflow JSON, seed and model versions. First run one known-good example; expose only parameters we actually vary. | **Existing 3D Gen Studio MCP**, or ComfyUI's HTTP/WebSocket API. Local models/nodes must also be installed. Cloud/API nodes can cost money. [Server API](https://docs.comfy.org/development/comfyui-server/comms_routes). |
| **Ollama — local inference available without per-token service fees; already owned** | Draft dialogue variants, descriptions, structured shot data and small scripts. Give it narrow tasks and compact inputs; validate its output. Model licences vary. | **No MCP needed:** local API, normally port 11434. An Ollama MCP would just wrap that API. [API](https://docs.ollama.com/api/introduction). |
| **FFmpeg / ffprobe — free, open source** | Make contact sheets, preview videos, audio conversions, encodes and technical checks. Excellent for unattended batches. Preserve image-sequence masters; encode viewing copies afterwards. | **No MCP:** command line. Installed encoders depend on the build. [Project](https://ffmpeg.org/). |
| **Kdenlive — free, open source** | Edit the animatic and final film, using proxies for heavy footage. I can prepare media, timing sheets and scripted renders; judge the cut in the editor. | **No MCP required:** file exchange, supported command-line rendering and UI. No Kdenlive connector is connected here. [Project](https://kdenlive.org/). |
| **DaVinci Resolve — free edition, proprietary** | Alternative to Kdenlive for editing, grading, Fusion compositing and Fairlight audio. Choose one editor initially. Some AI tools/codecs/features require paid **Studio**. | **No MCP needed for ordinary editing.** I can prepare media and exchange files; verify scripting access in the installed edition before relying on automation. [Free/Studio overview](https://www.blackmagicdesign.com/products/davinciresolve). |
| **Material Maker — free, open source** | Build reusable procedural snow, icing, metal and rock materials; export texture maps and keep the node graph. Useful alongside Photoshop for repeatable variations. | **No MCP needed:** saved graphs/maps and UI; check the installed version before promising batch export. [Project](https://github.com/RodZill4/material-maker). |
| **FreeCAD / CadQuery — free, open source** | Precisely dimension machines, mine rails, hinges and toy mechanisms with Python. Tessellate exported geometry and optimise it in Blender before Unity. | **No MCP:** FreeCAD Python/macros or CadQuery Python. Your “EasyCad” may be a different product; its exact scripting/export support is unverified. [FreeCAD](https://www.freecad.org/features/), [CadQuery](https://cadquery.readthedocs.io/en/latest/intro.html). |
| **Inkscape — free, open source** | Produce editable SVG icons, faction symbols, map labels and title cards; I can generate SVGs and automate exports. Keep icon silhouettes legible at HUD size. | **No MCP:** SVG files and CLI. [Project](https://inkscape.org/). |
| **Audacity — free, open source** | Record and edit dialogue, effects and ambience. Keep separate dialogue, music and effects tracks; export clean WAV files. I can automate basic processing through FFmpeg/Python. | **No MCP required.** Deeper Audacity control uses its optional scripting module or UI. [Project](https://www.audacityteam.org/). |
| **Whisper — free local speech recognition** | Transcribe recorded dialogue and create subtitle drafts. Review names and timings; it transcribes speech rather than creating voices. | **No MCP:** CLI/Python and downloaded model. [Official repository](https://github.com/openai/whisper). |
| **Piper — free local speech synthesis engine** | Make temporary narration/dialogue while blocking scenes. Choose voices whose individual model terms allow the intended use; acting still benefits from human recording. | **No MCP:** CLI/Python or local server. Engine and voice licences are separate. [Project](https://github.com/OHF-Voice/piper1-gpl). |
| **Rhubarb Lip Sync — free, open source** | Extract timed mouth-shape cues from recorded dialogue. I can map those cues to a Blender character's shape keys. It needs suitable mouth shapes; it does not create a facial rig. | **No MCP:** CLI plus a small Blender script. Primarily a 2D mouth-cue tool, adaptable to 3D rigs. [Project](https://github.com/DanielSWolf/rhubarb-lip-sync). |

Keep **Photoshop** for painting and finishing if your existing licence suits you; it is commercial software, not one of the free recommendations. Additional MCPs are most useful when we need live application state or operations its normal API cannot provide. Start with your working 3D Gen Studio connection and scripts rather than installing connectors for every application.

For free source art, use [Poly Haven](https://polyhaven.com/license) and [ambientCG](https://ambientcg.com/) for CC0 models, HDRIs and materials, plus the game-specific candidates in [Resources.md](Resources.md). Download only the resolutions needed for the shot/game. Keep an asset register recording source, licence, edits and any required credits.

## Local AI choices for the 4090

Use your existing working workflows first. A model name appearing in 3D Gen Studio's library does not prove its weights, custom nodes or CUDA dependencies are installed.

| Work | Sensible first candidate | Practical limits |
| --- | --- | --- |
| Text and small coding tasks | Start with your installed **llama3.1:8b** for writing or **qwen2.5-coder:14b** for bounded code drafts; **gpt-oss:20b** is already installed for a local coding-agent trial. | These names were read from your local inventory, so no download is required. Quantisation, context and KV cache affect memory; fit the whole working set. Larger installed models are not automatically better for each task. [gpt-oss:20b](https://ollama.com/library/gpt-oss:20b). |
| Concept images / edits | **FLUX.2 klein 4B**, including the existing corresponding ComfyUI library entries. | The official **4B** checkpoint is Apache 2.0. Do not assume other FLUX variants have identical terms. Use a fixed reference and seed for controlled comparisons. [Model card](https://huggingface.co/black-forest-labs/FLUX.2-klein-4B). |
| Image-to-3D | Your existing **TRELLIS2 Unity** workflows. | Upstream TRELLIS.2 specifies 24 GB minimum and Linux testing. Windows wrapper support and peak memory need checking; start with one asset. [Requirements](https://github.com/microsoft/TRELLIS.2#-installation). |
| Alternative 3D generation | **Hunyuan3D 2.1**, if the existing setup supports it. | Upstream lists 10 GB shape, 21 GB texture, **29 GB combined**. Stage unloading/offloading may be needed on 24 GB. Its community licence needs review; this is not a blanket commercial-use recommendation. [Requirements and licence](https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1). |
| Short AI video inserts | **Wan2.2 TI2V 5B**, through a compatible local workflow. | Upstream documents a 720-class workflow on a 24 GB 4090 using offloading. Treat this as a test for individual shots; duration, motion and memory settings matter. Larger variants have different requirements. [Official example](https://github.com/Wan-Video/Wan2.2#run-text-image-to-video-generation). |

Queue **one heavy GPU job at a time**: Ollama, ComfyUI and Blender compete for the same 24 GB. Unload idle models before changing jobs. System RAM helps with offloading but does not perform like VRAM. Use the existing application's virtual environment; avoid installing all AI dependencies into one global Python environment. Save working versions before updating custom nodes.

## Two ways to use Ollama with me

**A. Keep this chat as the director.** The local service is reachable using normal host access, so I can submit compact tasks to its API and collect results into files. For simple jobs, start with a modest context such as 8K, then increase when needed. Ask for structured output with a fixed schema. Return a contact sheet or a short report here, rather than every intermediate file. An unattended local queue should save its own progress and report so we can review it in a later turn.

Example request:

> Create a local batch that asks Ollama for 20 short dwarf work barks, validates their length, and writes a CSV. Show me the five strongest options. Use no cloud models or APIs.

**B. Run a separate local coding assistant.** Current Codex CLI supports Ollama via OSS mode. With a compatible current CLI, Ollama running and the model downloaded, an example is:

```powershell
# gpt-oss:20b is already installed; no pull is needed.
# This separate local assistant session has not been exercised here.
codex --oss --local-provider ollama -m gpt-oss:20b
```

Ollama also documents `ollama launch codex` as a guided setup. This starts a separate session with a local model; it does not move this conversation's model onto your GPU. Ollama recommends **at least 64K context for Codex**, which uses more memory than a small direct API task. Measure fit and responsiveness at that context before committing to long coding jobs. [Ollama integration](https://docs.ollama.com/integrations/codex), [Codex local-provider configuration](https://learn.chatgpt.com/docs/config-file/config-advanced).

Use local coding sessions for bounded scripts and drafts in a separate working copy. Review diffs and run the relevant checks before integrating changes into DtNP. Keep cloud assistance for architecture, difficult debugging, art direction and reviewing selected results. There is no defensible percentage saving until we compare successful local outputs, retries, review time and your actual usage.

Service connectivity is verified; mesh generation, film rendering and the separate Ollama-backed Codex session still require their own checks. No server settings, model installations, application upgrades or paid generation calls were needed for the starter workflows below.

## Reusable workflows in Git

Use [Tools/Workflows](Tools/Workflows/README.md) as the source directory. It includes a read-only service checker, a resumable sequential Ollama writing batch, an example prompt manifest, and an actual core-node ComfyUI reference-preparation graph plus 3D Gen Studio import metadata. The reference workflow has been imported as **DtNP Reference Prep Local 1024** (local library ID 246).

```powershell
python Tools/Workflows/check_services.py --output Tools/Workflows/Output/services.json
python Tools/Workflows/ollama_batch.py Tools/Workflows/Ollama/dtnp-writing.example.json --dry-run
python Tools/Workflows/ollama_batch.py Tools/Workflows/Ollama/dtnp-writing.example.json --output-dir Tools/Workflows/Output/writing
```

The batch uses your installed `llama3.1:8b`, bounded outputs and sequential requests. It reuses completed jobs when the manifest is unchanged and stops on an error. It never downloads a model or executes the model's text. The supplied runner accepts loopback URLs and rejects cloud-named or remote-backed models. Run the commands directly for repeated local jobs without per-job chat orchestration; return selected results here for review.

Keep editable scripts, complete workflow JSON, prompts, small input templates and dependency/licence notes in Git. `Tools/Workflows/Output/` and Python caches are ignored. Generated media and weights belong in ignored output/storage or the established art pipeline. Save an actual workflow export before altering an existing app-library entry; app IDs alone do not reproduce it. We can add Blender, FFmpeg, CAD or film workflows to this structure as concrete jobs arise, with their run command, resource needs and verification beside them.

Fresh verification on 20 December 2026: the service checker passed; the local writing batch completed all three example jobs and released its model; rerunning reused all completed results without changing their files. ComfyUI executed the saved core-node graph on an existing local reference and produced a 1024 × 1024 PNG; 3D Gen Studio accepted the graph and import metadata. Python syntax, JSON and output-ignore checks passed. These checks establish the starter workflows, not mesh quality, film rendering, or performance across the other installed models.

## A practical 15-minute CGI film

My recommendation is **a stylised Blender film with reusable characters, rigs and environments**, assisted by local AI for concepts, textures, storyboards and occasional inserts. Keeping the principal action in 3D gives us repeatable identities, blocking, camera positions and revisions across scenes. Generating 15 minutes as unrelated AI clips would require substantial continuity repair.

Start with **two principal characters and four reusable environments**: workshop, village, frozen shore and underwater cave. A possible DtNP story structure is:

| Scene | Duration | Action / production advantage |
| --- | --- | --- |
| 1. Workshop | 2 minutes | A missing parcel establishes the problem; close-ups reuse game props. |
| 2. Village | 2 minutes | Santa and a helper discover a trail; reuse buildings and trees. |
| 3. Frozen shore | 2 minutes | The parcel slips beneath the ice; establish the water geography. |
| 4. Beneath the ice | 3 minutes | Follow the search through a reusable underwater set. |
| 5. Underwater cave | 2 minutes | Recover the parcel; reuse the underwater lighting/material setup. |
| 6. Shore rescue | 2 minutes | Resolve the danger using the same exterior set. |
| 7. Workshop finale | 2 minutes | Return to the first set; deliver the emotional ending and credits. |

This is an illustrative **15-minute total**, not a finished script. Break scenes into shots with an ID, duration, camera, action, dialogue, required assets and status. Roughly 60–100 shots is a planning range for this slower stylised story; the edited animatic should determine the actual count.

### Production order

1. **Script and sound first.** Write the story and record temporary dialogue. Make a timed storyboard/animatic in the chosen editor. Solve pacing before detailed modelling. I can prepare the script, shot CSV and asset list; local Ollama can draft alternatives.
2. **Prove a 30–60 second pilot.** Include dialogue, an exterior and an underwater shot. Test your actual rigs, sound, continuity, render settings and final encode. Record seconds per frame and peak memory. Do this before producing every scene.
3. **Build reusable assets.** Use 3D Gen Studio for candidate props and secondary characters, Blender for final rigs and facial shapes, and linked asset collections for consistent characters across shot files. Hero faces and hands need close-up review. Preserve a separate game export with appropriate LODs/collision; film subdivision and shaders do not automatically suit Unity.
4. **Block every shot.** Set cameras, rough motion, dialogue timing and cuts. Use EEVEE/viewport previews. Reuse walk/work cycles with shot-specific poses, eye lines and acting. Rhubarb can supply mouth cues after dialogue is stable.
5. **Light and finish.** Establish one colour-management setup and lighting template, then adapt it to each environment. Match the displayed image when moving renders into the editor; do not apply the display transform twice. Compare a short moving sequence before choosing denoising/sample settings.
6. **Render by shot to numbered images.** PNG suits a simple display-ready workflow; OpenEXR suits linear compositing and render passes. Keep image sequences and separate WAV audio, then assemble, grade, mix and subtitle the film. A failed render should require rerendering a frame or shot, not a whole 15-minute movie.

I can generate scene-assembly scripts, camera/shot manifests, preview contact sheets, a render queue and missing-frame reports. Artistic review is still needed for performance, framing and the edit.

### Underwater scenes without an enormous simulation

Build a contained water volume around the visible set. Combine **absorption and scattering** so distant objects lose contrast and shift colour. Use restrained density, a cool environment, a readable key light and warmer practical lights when the story needs them. Set the effect at the scene's real scale; excessive density can hide the action. Blender's current Cycles volume tools include controls specifically suited to underwater scattering. [Volume reference](https://docs.blender.org/manual/en/5.3/render/shader_nodes/shader/volume_coefficients.html).

Add a moving surface/underside of ice when it is visible, slow suspended particles, sparse bubbles, gentle plant motion and appropriate muffled ambience. Use instancing and animation loops for background life. Swimming characters need swimming poses and buoyant timing rather than a slowed walk cycle.

For a stylised result, try animated light patterns to suggest caustics before paying the render cost of fully physical refractive lighting. Simulate only visible splashes or hero interactions; many underwater shots need no fluid simulation. Cache simulations once the animation is stable. Test the heaviest volume shot early, because transparent surfaces and volumes can be much slower than workshop shots. Surface crossings need their own reflection/refraction and exposure review.

### Rendering on your 4090

For Cycles, enable the 4090 under **Preferences > System > Cycles Render Devices > OptiX**, and choose **GPU Compute** in the scene. Verify actual GPU use with a test render. Start at 1080p/24 fps, with adaptive sampling and denoising as candidates; inspect moving sequences for flicker or lost detail. EEVEE may be sufficient for the whole stylised film if the pilot establishes the desired look. [Blender device settings](https://docs.blender.org/manual/en/5.3/editors/preferences/system.html), [sampling](https://docs.blender.org/manual/en/5.3/render/cycles/render_settings/sampling.html).

At 24 fps, 15 minutes contains **21,600 frames**. These are arithmetic examples, **not measured 4090 performance**:

| Average final render time | Render time for 21,600 frames |
| --- | --- |
| 3 seconds/frame | 18 hours |
| 10 seconds/frame | 60 hours |
| 30 seconds/frame | 180 hours |

Add startup, simulations, compositing and revisions. Budget each shot from measured frames, especially underwater shots. Render in resumable batches with logs and missing-frame checks. Average 2 MB/frame would mean about **43 GB** for one image sequence; 20 MB/frame would mean about **432 GB**. Those are storage examples, not predictions of your files. Keep caches and renders outside Unity's `Assets` and out of Git.

## Best first steps

1. Reuse the verified local service connection and starter workflows; next establish a **3D Gen Studio → ComfyUI → mesh → Blender/Unity** example, preserving source assets and recording its time/memory.
2. Add **FFmpeg** and choose **Kdenlive or Resolve Free** for the film. Add Audacity if dialogue recording/editing is needed. Check what is installed before downloading duplicates.
3. Use the installed models and saved Ollama batch for bounded tasks; compare a separate local Codex session if coding assistance is the main cost.
4. Produce the short film pilot, including underwater footage, before expanding to the full story.

For each AI checkpoint, voice, texture and sound, retain its actual licence. Free software does not automatically make its bundled models or every output unrestricted. Keep generated variants and benchmarks so we can choose tools based on useful results per hour and per paid request.
