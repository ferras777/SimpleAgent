"""Compare the two research modes once on the predeclared, labeled local examples."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "src/SimpleAgent/bin/Release/net10.0/SimpleAgent.dll"
BRIDGE = APP.parent / "Evaluation/gaia_bridge.py"
TASKS = (
    ("date-time", "night-shift"),
    ("gaia-tables", "sample-xlsx-orders"),
    ("data-analysis", "regional-percent-decline"),
    ("data-query", "purchase-streak"),
)
MODES = ("single", "team")
MODEL = "gpt-5.4-mini"
REQUESTS = 4
FIELDS = ("task_id", "status", "correct", "started_turns", "model_turns",
          "response_tokens", "elapsed_ms", "tool_errors")


def preflight(env):
    if not APP.is_file():
        sys.exit("Build SimpleAgent in Release first.")
    help_text = subprocess.check_output(["dotnet", APP, "--help"], cwd=ROOT, env=env)
    if any(flag not in help_text for flag in (b"--team", b"--max-requests", b"--no-web")):
        sys.exit("Rebuild the CLI with team and request-budget support.")
    for folder, task in TASKS:
        path = ROOT / "examples" / folder / "metadata.jsonl"
        rows = json.loads(subprocess.check_output([sys.executable, "-I", BRIDGE, "read", path], env=env))
        selected = [row for row in rows if row["Id"] == task]
        if len(selected) != 1 or selected[0]["Expected"] in (None, "", "?"):
            sys.exit(f"Missing unique labeled fixture {task}")
        name = selected[0]["File"]
        if name and (Path(name).name != name or not (path.parent / name).is_file()):
            sys.exit(f"Missing local attachment for {task}")
        print(f"Ready: {task}", flush=True)


def run(directory, env, folder, task, mode):
    output = directory / f"{task}-{mode}"
    output.mkdir()
    report = output / "report.jsonl"
    command = ["dotnet", APP, "eval", "gaia", "--no-web", "--plain",
               "--dataset", ROOT / "examples" / folder / "metadata.jsonl",
               "--id", task, "--limit", "1", "--max-requests", str(REQUESTS),
               "--output", output / "answers.jsonl", "--report", report]
    if mode == "team":
        command.append("--team")
    print(f"Starting {task} {mode}", flush=True)
    with (output / "run.log").open("xb") as log:
        process = subprocess.run(command, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT)
    if process.returncode:
        sys.exit(f"Stopped after {task} {mode}. Inspect the private run log. No automatic retries.")
    result = json.loads(report.read_text(encoding="utf-8-sig"))
    summary = {field: result.get(field) for field in FIELDS}
    summary["mode"] = mode
    print(json.dumps(summary), flush=True)
    with (directory / "summary.jsonl").open("a", encoding="utf-8") as file:
        print(json.dumps(summary), file=file)
    if (result["task_id"] != task or result["status"] != "completed"
            or not isinstance(result.get("correct"), bool)
            or not 1 <= result["started_turns"] == result["model_turns"] <= REQUESTS
            or (mode == "team" and result["model_turns"] < 2)):
        sys.exit("Incomplete comparison. No automatic retries.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--live", action="store_true", help="Send up to 32 paid provider requests.")
    parser.add_argument("--output", type=Path, default=ROOT / "obj/team-pilot")
    args = parser.parse_args()
    env = {k: v for k, v in os.environ.items()
           if not k.upper().startswith(("SIMPLEAGENT", "OPENAI_", "OTEL_"))}
    env["PATH"] = str(Path(sys.executable).parent) + os.pathsep + env["PATH"]
    env["SimpleAgent__Model"] = MODEL
    env["SimpleAgent__MaxTurns"] = str(REQUESTS)
    preflight(env)
    if not args.live:
        print("Offline preflight complete.")
        return
    if not os.environ.get("OPENAI_API_KEY"):
        sys.exit("Set OPENAI_API_KEY for the live pilot.")
    env["OPENAI_API_KEY"] = os.environ["OPENAI_API_KEY"]
    directory = args.output.resolve()
    directory.mkdir(parents=True, exist_ok=False)
    for folder, task in TASKS:
        for mode in MODES:
            run(directory, env, folder, task, mode)


if __name__ == "__main__":
    main()
