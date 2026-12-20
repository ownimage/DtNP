"""Read local service status and installed model names; never queue generation."""

import argparse
from datetime import datetime, timezone
import json

from local_services import local_url, request_json, write_json


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--comfyui", default="http://127.0.0.1:8188", type=local_url)
    parser.add_argument("--ollama", default="http://127.0.0.1:11434", type=local_url)
    parser.add_argument("--output", help="Optional JSON report path.")
    args = parser.parse_args()
    report = {"checked_utc": datetime.now(timezone.utc).isoformat()}
    try:
        stats = request_json(args.comfyui, "/system_stats")
        queue = request_json(args.comfyui, "/queue")
        report["comfyui"] = {
            "ok": True, "url": args.comfyui,
            "version": stats["system"].get("comfyui_version"),
            "devices": [{key: device.get(key) for key in ("name", "type", "vram_total", "vram_free")}
                        for device in stats.get("devices", [])],
            "running_jobs": len(queue.get("queue_running", [])),
            "pending_jobs": len(queue.get("queue_pending", [])),
        }
    except Exception as error:
        report["comfyui"] = {"ok": False, "url": args.comfyui, "error": str(error)}
    try:
        version = request_json(args.ollama, "/api/version")
        models = request_json(args.ollama, "/api/tags")
        running = request_json(args.ollama, "/api/ps")
        report["ollama"] = {
            "ok": True, "url": args.ollama, "version": version.get("version"),
            "models": [{"name": model["name"], "size_bytes": model.get("size")}
                       for model in models.get("models", [])],
            "loaded_models": [model["name"] for model in running.get("models", [])],
        }
    except Exception as error:
        report["ollama"] = {"ok": False, "url": args.ollama, "error": str(error)}
    if args.output:
        write_json(args.output, report)
    print(json.dumps(report, indent=2))
    return 0 if report["comfyui"]["ok"] and report["ollama"]["ok"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
