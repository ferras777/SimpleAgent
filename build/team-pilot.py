"""Compare single and team research on the original pilot or the paired evidence suite."""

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
PILOT_REQUESTS = 4
CONFLICT_REQUESTS = 8
FAMILIES = ("settlement", "downtime", "dispatch", "mandate")
CONFLICTS = "conflicting-evidence"
FIELDS = ("task_id", "status", "correct", "started_turns", "model_turns",
          "response_tokens", "elapsed_ms", "tool_errors")


def schedule(families, rounds):
    """Alternate the first agent within a pair and swap both task and mode order in round two."""
    tasks = [f"{family}-{variant}" for family in families for variant in ("a", "b")]
    for trial in range(1, rounds + 1):
        order = list(enumerate(tasks))
        for index, task in (order if trial == 1 else reversed(order)):
            modes = MODES if (index + trial) % 2 else MODES[::-1]
            for mode in modes:
                yield trial, task, mode


def validate(row, requests):
    if (row["status"] != "completed" or not isinstance(row.get("correct"), bool)
            or row["mode"] not in MODES
            or type(row["model_turns"]) is not int or type(row["started_turns"]) is not int
            or not 1 <= row["started_turns"] == row["model_turns"] <= requests
            or (row["mode"] == "team" and row["model_turns"] < 2)):
        raise ValueError("Incomplete comparison. No automatic retries.")


def analyze(rows, families, rounds):
    plan = list(schedule(families, rounds))
    if len(rows) != len(plan):
        raise ValueError("Expected one result per task, mode and round.")
    scores = {}
    for row, key in zip(rows, plan, strict=True):
        if ((row["round"], row["task_id"], row["mode"]) != key
                or row["model"] != MODEL or row["request_limit"] != CONFLICT_REQUESTS):
            raise ValueError("Pilot order, model or request limit does not match the plan.")
        validate(row, CONFLICT_REQUESTS)
        scores[key] = row["correct"]
    result = {}
    for mode in MODES:
        attempts = [row for row in rows if row["mode"] == mode]
        pairs = [all(scores[trial, family + "-" + v, mode] for v in ("a", "b"))
                 for trial in range(1, rounds + 1) for family in families]
        totals = {}
        for metric in ("model_turns", "response_tokens", "elapsed_ms", "tool_errors"):
            values = [row[metric] for row in attempts]
            if any(value is not None and (type(value) is not int or value < 0) for value in values):
                raise ValueError(f"Invalid {metric}")
            totals[metric] = None if None in values else sum(values)
        result[mode] = dict(correct=sum(row["correct"] for row in attempts), tasks=len(attempts),
                            both_correct=sum(pairs), pairs=len(pairs), **totals)
    result["gains"] = []
    result["regressions"] = []
    for trial, task, mode in plan:
        if mode == "team" and scores[trial, task, mode] != scores[trial, task, "single"]:
            category = "gains" if scores[trial, task, mode] else "regressions"
            result[category].append(f"{trial}/{task}")
    return result


def preflight(env, tasks):
    if not APP.is_file():
        sys.exit("Build SimpleAgent in Release first.")
    help_text = subprocess.check_output(["dotnet", APP, "--help"], cwd=ROOT, env=env)
    if any(flag not in help_text for flag in (b"--team", b"--max-requests", b"--no-web")):
        sys.exit("Rebuild the CLI with team and request-budget support.")
    datasets = {}
    for folder, task in tasks:
        path = ROOT / "examples" / folder / "metadata.jsonl"
        if path not in datasets:
            datasets[path] = json.loads(subprocess.check_output([sys.executable, "-I", BRIDGE, "read", path], env=env))
        selected = [row for row in datasets[path] if row["Id"] == task]
        if len(selected) != 1 or selected[0]["Expected"] in (None, "", "?"):
            sys.exit(f"Missing unique labeled fixture {task}")
        name = selected[0]["File"]
        if name and (Path(name).name != name or not (path.parent / name).is_file()):
            sys.exit(f"Missing local attachment for {task}")
        print(f"Ready: {task}", flush=True)
    conflicts = ROOT / "examples" / CONFLICTS / "metadata.jsonl"
    if conflicts in datasets:
        check_scorer(datasets[conflicts], tasks, env)


def check_scorer(rows, tasks, env):
    """The scorer must accept the key and reject the other version of the same question."""
    labels = {row["Id"]: row["Expected"] for row in rows}
    pairs = []
    for _, task in tasks:
        other = task[:-1] + ("b" if task.endswith("-a") else "a")
        for candidate in (task, other):
            pairs.append({"Expected": labels[task], "Answer": labels[candidate]})
    results = subprocess.check_output([sys.executable, "-I", BRIDGE, "score"],
                                      input=json.dumps(pairs).encode(), env=env, stderr=subprocess.PIPE)
    if json.loads(results) != [True, False] * len(tasks):
        sys.exit("The scorer could not distinguish the paired answers.")
    print("Scorer accepted each reference and rejected its counterpart.")


def run(directory, env, folder, task, mode, requests, trial=None):
    prefix = f"round-{trial}-" if trial else ""
    output = directory / f"{prefix}{task}-{mode}"
    output.mkdir()
    report = output / "report.jsonl"
    command = ["dotnet", APP, "eval", "gaia", "--no-web", "--plain",
               "--dataset", ROOT / "examples" / folder / "metadata.jsonl",
               "--id", task, "--limit", "1", "--max-requests", str(requests),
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
    if trial:
        summary.update(round=trial, request_limit=requests, model=MODEL)
    print(json.dumps(summary), flush=True)
    with (directory / "summary.jsonl").open("a", encoding="utf-8") as file:
        print(json.dumps(summary), file=file)
    if result["task_id"] != task:
        sys.exit("Unexpected task in evaluation report.")
    validate(summary, requests)
    return summary


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    action = parser.add_mutually_exclusive_group()
    action.add_argument("--live", action="store_true", help="Send paid provider requests.")
    action.add_argument("--analyze", type=Path, help="Read an existing conflict summary offline.")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--suite", choices=("pilot", "conflicts"), default="pilot")
    parser.add_argument("--family", choices=FAMILIES, help="Restrict conflicts to one matched pair.")
    parser.add_argument("--rounds", type=int, choices=(1, 2))
    parser.add_argument("--max-requests", type=int, help="Total HTTP ceiling. Required for live conflicts.")
    args = parser.parse_args()
    if args.suite == "pilot":
        if args.family or args.rounds or args.analyze:
            parser.error("--family, --rounds and --analyze require --suite conflicts")
        requests = PILOT_REQUESTS
        tasks = TASKS
        plan = [(None, folder, task, mode) for folder, task in tasks for mode in MODES]
        output = ROOT / "obj/team-pilot"
    else:
        families = (args.family,) if args.family else FAMILIES
        rounds = args.rounds or 2
        if args.analyze:
            rows = [json.loads(line) for line in args.analyze.read_text(encoding="utf-8").splitlines()]
            print(json.dumps(analyze(rows, families, rounds), indent=2))
            return
        requests = CONFLICT_REQUESTS
        plan = [(trial, CONFLICTS, task, mode) for trial, task, mode in schedule(families, rounds)]
        tasks = list(dict.fromkeys((folder, task) for _, folder, task, _ in plan))
        output = ROOT / "obj/conflict-pilot"
        if args.live and args.max_requests is None:
            parser.error("Live conflicts require an explicit --max-requests total")
    ceiling = len(plan) * requests
    print(f"{len(plan)} runs, up to {ceiling} provider requests.")
    if args.max_requests is not None and ceiling > args.max_requests:
        parser.error("The planned runs exceed --max-requests. No requests sent.")
    env = {k: v for k, v in os.environ.items()
           if not k.upper().startswith(("SIMPLEAGENT", "OPENAI_", "OTEL_"))}
    env["PATH"] = str(Path(sys.executable).parent) + os.pathsep + env["PATH"]
    env["SimpleAgent__Model"] = MODEL
    env["SimpleAgent__MaxTurns"] = str(requests)
    preflight(env, tasks)
    if not args.live:
        print("Offline preflight complete.")
        return
    if not os.environ.get("OPENAI_API_KEY"):
        sys.exit("Set OPENAI_API_KEY for the live pilot.")
    env["OPENAI_API_KEY"] = os.environ["OPENAI_API_KEY"]
    directory = (args.output or output).resolve()
    directory.mkdir(parents=True, exist_ok=False)
    rows = [run(directory, env, folder, task, mode, requests, trial) for trial, folder, task, mode in plan]
    if args.suite == "conflicts":
        print(json.dumps(analyze(rows, families, rounds), indent=2))


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError) as error:
        sys.exit(f"Invalid comparison: {error}")
