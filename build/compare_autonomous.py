"""Compare complete three-mode pilot directories without printing questions or responses."""
import argparse
import json
from pathlib import Path

CASES = ("venue", "stock", "transfer", "margin")
FRESH = ("route", "invoice", "release", "allocation")
HOLDOUT = ("studio", "balance", "access", "registry")
MIXED_FILES = {
    "permit": ("west.pdf", "east.pdf"),
    "dispatch": ("west.xlsx", "east.xlsx"),
    "refund": ("west.pdf", "east.xlsx"),
    "clinic": ("west.txt", "east.xlsx"),
}
MIXED = tuple(MIXED_FILES)
STRUCTURED = ("supplier", "packing", "festival", "stipend")
MODES = ("single", "sequential", "parallel")
ARITHMETIC = {"stock", "margin", "invoice", "allocation", "balance", "registry", "packing", "stipend", "dispatch", "refund",
              "harvest", "returns", "trays", "spools", "bottles", "labels", "exams", "binding",
              "gloves", "pottery", "rope", "mosaic", "meal", "fleece", "cable", "bulbs",
              "costumes", "postage", "canvas", "tiles",
              "aquarium", "ribbon", "printing", "vials",
              "bakery", "booklets", "rental", "bulksale",
              "seeds", "garland", "ceramics", "envelopes",
              "library", "fencing", "coasters", "marbles"}
LIMIT = 10
MODEL = "gpt-5.4-mini"


def read_round(directory, cases, modes=MODES):
    rows = {}
    path = directory / "results.jsonl"
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        row = json.loads(line)
        key = row["Id"], row["Mode"]
        if key in rows or key[0] not in cases or key[1] not in modes:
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
        if "RecoveredRows" in row and type(row["RecoveredRows"]) is not bool:
            raise ValueError("Invalid literal row recovery flag")
        if "CalculatorVerified" in row:
            verified = row["CalculatorVerified"]
            if (type(verified) is not bool if key[0] in ARITHMETIC else verified is not None):
                raise ValueError("Invalid calculator observation")
        rows[key] = row
    if len(rows) != len(cases) * len(modes):
        raise ValueError("A round must contain every case in every requested mode")
    return rows


def passed(row):
    return row["Status"] == "Completed" and row["Correct"] and row["Located"]


def passed_with_tools(row):
    return passed(row) and (row["Id"] not in ARITHMETIC or row.get("CalculatorVerified") is True)


def summary(rows, mode, cases):
    group = [rows[case, mode] for case in cases]
    missing = sum(r["MissingUsage"] for r in group)
    completed = sum(r["Status"] == "Completed" for r in group)
    review = sum(r["Status"] == "NeedsReview" for r in group)
    waiting = sum(r["Status"] == "WaitingForInput" for r in group)
    arithmetic = [r for r in group if r["Id"] in ARITHMETIC]
    measured = all("CalculatorVerified" in r for r in arithmetic)
    strict = sum(map(passed_with_tools, group))
    recovered = [r["Id"] for r in group if r.get("RecoveredRows")]
    verified = sum(r.get("CalculatorVerified") is True for r in arithmetic)
    return dict(calculations_verified=verified if measured else None,
                passed_with_tools=strict if measured else None,
                recovered_rows_cases=recovered if all("RecoveredRows" in r for r in group) else None,
                completed=completed, needs_review=review, waiting_for_input=waiting,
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


def compare(baseline, candidate, cases=CASES):
    old, new = read_round(baseline, cases), read_round(candidate, cases)
    for case in cases:
        for name in MIXED_FILES.get(case, ("west.txt", "east.txt")):
            if (baseline / case / name).read_bytes() != (candidate / case / name).read_bytes():
                raise ValueError(f"Changed input for {case}")
    result = {}
    for mode in MODES:
        changed = [case for case in cases if passed(old[case, mode]) != passed(new[case, mode])]
        before, after = summary(old, mode, cases), summary(new, mode, cases)
        comparable = before["passed_with_tools"] is not None and after["passed_with_tools"] is not None
        strict_changes = [case for case in cases if comparable and
                          passed_with_tools(old[case, mode]) != passed_with_tools(new[case, mode])]
        result[mode] = dict(
            baseline=before, candidate=after,
            gains=[case for case in changed if passed(new[case, mode])],
            regressions=[case for case in changed if passed(old[case, mode])],
            gains_with_tools=[c for c in strict_changes if passed_with_tools(new[c, mode])] if comparable else None,
            regressions_with_tools=[c for c in strict_changes if passed_with_tools(old[c, mode])] if comparable else None,
        )
    return result


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("baseline", type=Path)
    cli.add_argument("candidate", type=Path)
    group = cli.add_mutually_exclusive_group()
    group.add_argument("--mixed", action="store_true", help="Compare paired PDF, XLSX and text inputs")
    group.add_argument("--structured", action="store_true", help="Compare records with explicit column headers")
    group.add_argument("--holdout", action="store_true", help="Compare the third set of four cases")
    group.add_argument("--fresh", action="store_true", help="Compare the second set of four cases")
    args = cli.parse_args()
    cases = MIXED if args.mixed else STRUCTURED if args.structured else HOLDOUT if args.holdout else (
        FRESH if args.fresh else CASES)
    print(json.dumps(compare(args.baseline, args.candidate, cases), indent=2))
