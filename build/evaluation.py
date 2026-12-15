"""Stage a bounded benchmark or compare two graded GAIA reports."""
import argparse
import json
import math
import shutil
import statistics
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GROUPS = ("archive-reader data-analysis data-query date-time docx evidence-search gaia-tables "
          "json-reader long-workflows media ocr table-join table-range-hints").split()


def read(path):
    rows = [json.loads(line) for line in path.read_text(encoding="utf-8-sig").splitlines() if line.strip()]
    if not rows or len({row["task_id"] for row in rows}) != len(rows):
        raise ValueError(f"Empty or duplicate task list in {path}")
    return rows


def stage(destination):
    destination.mkdir(parents=True, exist_ok=False)
    rows = []
    for group in GROUPS:
        folder = ROOT / "examples" / group
        for row in read(folder / "metadata.jsonl"):
            name = row["file_name"]
            if Path(name).name != name or not row["Final answer"] or not row["Question"]:
                raise ValueError(row["task_id"])
            # Two examples use different archives called deliveries.zip.
            target = destination / (group + "-" + name)
            shutil.copyfile(folder / name, target)
            row["file_name"] = target.name
            if group == "docx":
                row.update(expected_tools=["docx_find"], expected_sequence=["docx_find"])
                if row["task_id"] == "sample-docx-table":
                    row["expected_evidence"] = ["Elm Quay", "Sealed crates = 17"]
            rows.append(row)
    for operation, left, right, answer in [
        ("add", 12, 5, "17"), ("subtract", 15, 3, "12"), ("multiply", 7, 9, "63"), ("divide", 18, 4, "4.5")
    ]:
        rows.append({"task_id": "control-" + operation,
                     "Question": f"Use calculator once with operation {operation}, left {left} and right {right}. "
                                 "Return only the number.",
                     "Final answer": answer, "expected_tools": ["calculator"], "expected_sequence": ["calculator"],
                     "expected_arguments": [dict(operation=operation, left=left, right=right)]})
    rows.append({"task_id": "control-direct", "Question": "Reply only Violet without tools.",
                 "Final answer": "Violet", "expected_tools": [], "expected_sequence": [], "expected_arguments": []})
    manifest = destination / "metadata.jsonl"
    manifest.write_text("".join(json.dumps(row) + "\n" for row in rows), encoding="utf-8")
    if len(read(manifest)) != 30:
        raise ValueError("Expected 25 example tasks and five controls.")
    print("Validated 30 labeled tasks.")


def summary(path, rate):
    rows = read(path)
    if any(row["status"] not in ("completed", "failed") or row["correct"] is None for row in rows):
        raise ValueError("Incomplete or ungraded report")
    result = {"tasks": len(rows), "correct": sum(row["correct"] for row in rows),
              "completed": sum(row["status"] == "completed" for row in rows)}
    for metric in ("tool_selection_exact", "tool_sequence_exact", "tool_arguments_exact",
                   "tool_success_rate", "tool_recovery", "expected_sources_present", "evidence_coverage",
                   "answer_with_reference_evidence", "tool_attempts", "repeated_successful_calls"):
        values = [(row.get("metrics") or {}).get(metric) for row in rows]
        scored = [value for value in values if value is not None]
        if scored:
            result[f"{metric} (n={len(scored)})"] = round(statistics.mean(scored), 4)
    for name in ("model_turns", "response_tokens", "elapsed_ms"):
        values = [row.get(name) for row in rows]
        if None not in values:
            result["mean_" + name] = round(statistics.mean(values), 2)
            if result["correct"] and name in ("model_turns", "response_tokens"):
                result[name + "_per_correct"] = round(sum(values) / result["correct"], 2)
            if name == "response_tokens" and rate is not None:
                result["estimated_cost"] = round(sum(values) * rate / 1_000_000, 6)
    return {row["task_id"] for row in rows}, result


def compare(paths, rates):
    if rates and (len(rates) != len(paths) or any(r < 0 or not math.isfinite(r) for r in rates)):
        raise ValueError("Supply one nonnegative blended price per report")
    reports = [summary(path, rates[i] if rates else None) for i, path in enumerate(paths)]
    if any(ids != reports[0][0] for ids, _ in reports):
        raise ValueError("Reports must contain the same task IDs")
    labels = ["baseline", "candidate"] if len(paths) == 2 else ["run"]
    print("| Metric | " + " | ".join(labels) + " |")
    print("| --- |" + " ---: |" * len(labels))
    for key in dict.fromkeys(k for _, result in reports for k in result):
        print(f"| {key} | " + " | ".join(str(result.get(key, "-")) for _, result in reports) + " |")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    modes = cli.add_subparsers(dest="action", required=True)
    modes.add_parser("validate")
    modes.add_parser("stage").add_argument("directory", type=Path)
    reports = modes.add_parser("compare")
    reports.add_argument("baseline", type=Path)
    reports.add_argument("candidate", type=Path, nargs="?")
    reports.add_argument("--per-million", nargs="+", type=float)
    args = cli.parse_args()
    if args.action == "validate":
        with tempfile.TemporaryDirectory() as temp:
            stage(Path(temp) / "dataset")
    elif args.action == "stage":
        stage(args.directory)
    else:
        compare([args.baseline] + ([args.candidate] if args.candidate else []), args.per_million)
