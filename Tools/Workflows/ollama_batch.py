"""Run a resumable, sequential text batch against an installed local Ollama model."""

import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import re
import time

from local_services import local_url, request_json, write_json


def read_manifest(path):
    raw = path.read_bytes()
    config = json.loads(raw)
    model = config["model"]
    if not isinstance(model, str) or not model.strip() or "cloud" in model.lower():
        raise ValueError("Choose an explicitly named installed local model, not a cloud model.")
    jobs = config["jobs"]
    if not isinstance(jobs, list) or not jobs:
        raise ValueError("The manifest needs a non-empty jobs array.")
    ids = set()
    for job in jobs:
        job_id = job["id"]
        if not isinstance(job_id, str) or not re.fullmatch(r"[a-zA-Z0-9_-]{1,80}", job_id):
            raise ValueError("Job IDs must contain only letters, digits, underscores or hyphens.")
        if job_id in ids:
            raise ValueError(f"Duplicate job ID: {job_id}")
        if not isinstance(job.get("prompt"), str) or not job["prompt"].strip():
            raise ValueError(f"Missing prompt for {job_id}")
        ids.add(job_id)
    for key, default, maximum in (("num_predict", 128, 4096), ("num_ctx", 8192, 131072)):
        value = config.get(key, default)
        if type(value) is not int or not 1 <= value <= maximum:
            raise ValueError(f"{key} must be an integer from 1 to {maximum}.")
    return config, hashlib.sha256(raw).hexdigest()


def run(args):
    config, digest = read_manifest(args.manifest)
    if args.max_jobs is not None and args.max_jobs < 1:
        raise ValueError("--max-jobs must be positive.")
    if args.dry_run:
        print(json.dumps({"model": config["model"], "jobs": [job["id"] for job in config["jobs"]],
                          "dry_run": True, "network_requests": 0}, indent=2))
        return

    # Never pull a model or silently switch to a cloud-backed alias.
    installed = request_json(args.ollama, "/api/tags").get("models", [])
    if config["model"] not in {model["name"] for model in installed}:
        raise ValueError("The exact model tag is not installed. No model was downloaded.")
    details = request_json(args.ollama, "/api/show", {"model": config["model"]})
    if details.get("remote_host") or details.get("remote_model"):
        raise ValueError("Cloud-backed model refused. Select downloaded local weights.")

    output = args.output_dir
    output.mkdir(parents=True, exist_ok=True)
    lock_path = output / "run.lock"
    with lock_path.open("x", encoding="utf-8") as lock:
        lock.write(datetime.now(timezone.utc).isoformat())
        try:
            state_path = output / "run.json"
            if state_path.exists():
                state = json.loads(state_path.read_text(encoding="utf-8"))
                if state["manifest_sha256"] != digest:
                    raise ValueError("Manifest changed: choose a new output directory to keep prior results.")
            else:
                state = {"manifest_sha256": digest, "model": config["model"], "completed": []}
                write_json(state_path, state)
            completed = set(state["completed"])
            for job_id in completed:
                saved = json.loads((output / f"{job_id}.json").read_text(encoding="utf-8"))
                if saved.get("manifest_sha256") != digest or saved.get("id") != job_id:
                    raise ValueError(f"Invalid saved result for {job_id}; inspect the output directory.")
            pending = [job for job in config["jobs"] if job["id"] not in completed]
            if args.max_jobs is not None:
                pending = pending[:args.max_jobs]
            for index, job in enumerate(pending):
                payload = {
                    "model": config["model"], "system": config.get("system", ""),
                    "prompt": job["prompt"], "stream": False,
                    "keep_alive": 0 if index == len(pending) - 1 else "2m",
                    "options": {"num_predict": config.get("num_predict", 128),
                                "num_ctx": config.get("num_ctx", 8192),
                                "temperature": config.get("temperature", 0.5),
                                "seed": config.get("seed", 42)},
                }
                if "format" in job:
                    payload["format"] = job["format"]
                started = time.monotonic()
                result = request_json(args.ollama, "/api/generate", payload, timeout=args.timeout)
                if not result.get("done") or not isinstance(result.get("response"), str) or not result["response"].strip():
                    raise ValueError(f"Incomplete or empty result for {job['id']}")
                if result.get("done_reason") == "length":
                    raise ValueError(f"Token limit reached for {job['id']}; adjust the prompt/limit and use a new output directory.")
                entry = {"id": job["id"], "manifest_sha256": digest,
                         "elapsed_seconds": round(time.monotonic() - started, 3), "result": result}
                if job.get("format"):
                    entry["parsed_json"] = json.loads(result["response"])
                write_json(output / f"{job['id']}.json", entry)
                state["completed"].append(job["id"])
                write_json(state_path, state)
                print(f"Saved {job['id']} ({entry['elapsed_seconds']} s)", flush=True)
            print(f"Complete: {len(state['completed'])}/{len(config['jobs'])}; {output}")
        finally:
            lock.close()
            lock_path.unlink()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    parser.add_argument("--ollama", default="http://127.0.0.1:11434", type=local_url)
    parser.add_argument("--output-dir", type=Path, default=Path(__file__).parent / "Output" / "ollama")
    parser.add_argument("--max-jobs", type=int, help="Limit new jobs; completed jobs are reused.")
    parser.add_argument("--timeout", type=int, default=300, help="Per-job request timeout in seconds.")
    parser.add_argument("--dry-run", action="store_true", help="Validate the manifest without network access.")
    args = parser.parse_args()
    try:
        run(args)
    except Exception as error:
        parser.exit(1, f"Batch stopped: {error}\n")


if __name__ == "__main__":
    main()
