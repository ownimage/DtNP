# Reusable local workflows

Keep workflow definitions, prompt templates, helper scripts and dependency notes here in Git. Keep generated outputs, caches, credentials and model weights elsewhere. No additional MCP, Python package or paid service is required for the starters below. Python 3.10+ and the running local applications are sufficient.

## Run from the repository root

```powershell
# Read-only service, device, queue and model inventory.
python Tools/Workflows/check_services.py --output Tools/Workflows/Output/services.json

# Offline validation, then a small sequential local writing batch.
python Tools/Workflows/ollama_batch.py Tools/Workflows/Ollama/dtnp-writing.example.json --dry-run
python Tools/Workflows/ollama_batch.py Tools/Workflows/Ollama/dtnp-writing.example.json --output-dir Tools/Workflows/Output/writing
```

In this Codex environment, loopback requests require **normal host access**: use the shell tool's `require_escalated` mode when the restricted process cannot connect. The successful status checks used that route. Do not change the servers' network bindings to solve a tool-process restriction. These scripts bypass proxies and accept only HTTP loopback endpoints.

The batch defaults to the already installed `llama3.1:8b`, caps response length, runs jobs one at a time, and unloads the model after its final successful request. It never pulls models. It rejects cloud-named/remote-backed models and saves model output as data, without executing it. Check that other GPU work is idle before starting.

Run the same command to resume: completed results are reused when the manifest is unchanged. `--max-jobs 1` limits new work. Changed prompts/settings require a new output directory. A failed request stops the batch without automatic retries; a timeout may leave the server finishing that one request. Check its state before rerunning. If a process is forcibly killed, inspect any `run.lock` before removing it; never remove a live run's lock. JSON-format jobs validate JSON syntax, not a complete schema or factual correctness.

## ComfyUI / 3D Gen Studio reference preparation

[ComfyUI/reference-prep.api.json](ComfyUI/reference-prep.api.json) is an actual core-node workflow: load an **opaque** reference, resize to 1024 pixels wide while retaining aspect ratio, and save a PNG. It crops nothing and needs no checkpoints, custom nodes or AI inference. It does not remove the background or retain alpha. Select a real image in place of `choose-reference.png`.

[ComfyUI/reference-prep.integration.json](ComfyUI/reference-prep.integration.json) records the name, exposed parameters and output for importing through 3D Gen Studio's `inspect_workflow` / `import_workflow` tools. Pass the API graph as `workflowJson` (or its absolute `filePath`), and the recorded name/parameters/outputs to `import_workflow`. The metadata file itself is not a ComfyUI graph.

Once imported, connect the source image **before** running the workflow and supply the target `nodeId`. This saves the result in the intended graph and preserves asset history. For direct ComfyUI API execution, substitute the selected input filename and POST `{"prompt": <the API graph>}` to `/prompt`; read `/history/<prompt_id>` for completion. Native results go into ComfyUI's output folder, not automatically into this repository. [ComfyUI API](https://docs.comfy.org/development/comfyui-server/comms_routes).

The TRELLIS2 workflows already in the app's library remain separate. A library ID or parameter listing is not a backup: export their actual API graph/share bundle into this folder before modifying them if we want to reproduce them from Git.

## Adding more workflows

Use a tool subfolder (`ComfyUI`, `Ollama`, `Blender`, `FFmpeg`, or `Film`) and descriptive names. Save the complete runnable definition, editable source and prompt/input template. Beside it, record required application/model/custom-node versions, licence/source links, exposed parameters, seed, output location and a short run command. Label whether it invokes cloud services and what has actually been tested.

After changing a workflow, try the smallest useful case, then save a brief verification note here. Put large renders/models/audio in ignored output folders or the project's established art pipeline. Model weights are not Git source; record their version/source rather than committing them. Keep secrets out of workflow JSON. Local 3D Gen Studio database IDs are installation-specific, so prefer portable graphs and names in the source files.

When proposing an update that increases paid ChatGPT/API use, identify that change and its expected effect first. Local inference and larger local render batches consume time, VRAM, storage and electricity; their frame/token counts are not automatically charged to ChatGPT. Writing or reviewing them in this chat still uses the normal chat allowance. Running these scripts directly avoids per-job chat orchestration.

## Verification

On **20 December 2026**, Python syntax and all source JSON parsed successfully. Live checks passed against ComfyUI 0.43.0 and Ollama 0.40.24. The writing manifest completed all three jobs with local `llama3.1:8b`; rerunning reused every result without changing saved files, and the model was unloaded afterwards. Output/cache ignore rules were checked.

3D Gen Studio inspected and imported the reference graph as **DtNP Reference Prep Local 1024**, local ID 246. A direct ComfyUI API run on an existing reference completed and saved a 1024 × 1024 PNG. That does not test arbitrary input sizes, transparency, MCP graph-node execution or any AI mesh workflow.

Generated reports and smoke-test outputs live under ignored `Output/`; the scripts and examples remain the reproducible source. The two root guides record the service configuration and broader limitations.
