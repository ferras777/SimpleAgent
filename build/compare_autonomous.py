"""Compare complete three-mode pilot directories without printing questions or responses."""
import argparse
import json
from pathlib import Path

CASES = ("venue", "stock", "transfer", "margin")
MODES = ("single", "sequential", "parallel")
LIMIT = 10
MODEL = "gpt-5.4-mini"


def read_round(directory):
    rows = {}
    path = directory / "results.jsonl"
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        row = json.loads(line)
        key = row["Id"], row["Mode"]
        if key in rows or key[0] not in CASES or key[1] not in MODES:
            raise ValueError("Unexpected or duplicate case and mode")
        if row["MODEL"] != MODEL or row["LIMIT"] != LIMIT:
            raise ValueError("Different model or request allowance")
        for field in ("Calls", "Milliseconds", "Rejected", "Repairs"):
            if type(row[field]) is not int or row[field] < 0:
                raise ValueError(f"Invalid {field}")
        for field in ("Correct", "Located", "MissingUsage", "Overlap"):
            if type(row[field]) is not bool:
                raise ValueError(f"Invalid {field}")
        if (not 1 <= row["Calls"] <= LIMIT or row["Repairs"] > row["Rejected"]
                or not isinstance(row["Status"], str) or not row["Status"].strip()
                or (row["Status"] != "Completed" and (row["Correct"] or row["Located"]))):
            raise ValueError("Inconsistent pilot result")
        if not row["MissingUsage"] and (type(row["Tokens"]) is not int or row["Tokens"] < 0):
            raise ValueError("Invalid reported usage")
        rows[key] = row
    if len(rows) != len(CASES) * len(MODES):
        raise ValueError("A round must contain every case in all three modes")
    return rows


def passed(row):
    return row["Status"] == "Completed" and row["Correct"] and row["Located"]


def summary(rows, mode):
    group = [rows[case, mode] for case in CASES]
    missing = sum(r["MissingUsage"] for r in group)
    completed = sum(r["Status"] == "Completed" for r in group)
    review = sum(r["Status"] == "NeedsReview" for r in group)
    waiting = sum(r["Status"] == "WaitingForInput" for r in group)
    return dict(completed=completed, needs_review=review, waiting_for_input=waiting,
                other_incomplete=len(group) - completed - review - waiting,
                correct=sum(r["Correct"] for r in group),
                passed=sum(map(passed, group)),
                completed_failing_source_check=sum(r["Status"] == "Completed" and not r["Located"] for r in group),
                requests=sum(r["Calls"] for r in group),
                tokens=None if missing else sum(r["Tokens"] for r in group),
                missing_usage=missing,
                milliseconds=sum(r["Milliseconds"] for r in group),
                rejected=sum(r["Rejected"] for r in group),
                repairs=sum(r["Repairs"] for r in group),
                overlaps=sum(r["Overlap"] for r in group))


def compare(baseline, candidate):
    old, new = read_round(baseline), read_round(candidate)
    for case in CASES:
        for name in ("west.txt", "east.txt"):
            if (baseline / case / name).read_bytes() != (candidate / case / name).read_bytes():
                raise ValueError(f"Changed input for {case}")
    result = {}
    for mode in MODES:
        changed = [case for case in CASES if passed(old[case, mode]) != passed(new[case, mode])]
        result[mode] = dict(baseline=summary(old, mode), candidate=summary(new, mode),
                            gains=[case for case in changed if passed(new[case, mode])],
                            regressions=[case for case in changed if passed(old[case, mode])])
    return result


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("baseline", type=Path)
    cli.add_argument("candidate", type=Path)
    args = cli.parse_args()
    print(json.dumps(compare(args.baseline, args.candidate), indent=2))
