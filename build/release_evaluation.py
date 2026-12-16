"""Score one or two full release rounds without exposing answers or provider IDs."""
import argparse
import json
from pathlib import Path
from statistics import median
from uuid import UUID

import compare_autonomous as pilot

CASES = ("beacon", "canal", "harvest", "returns", "relay", "freight",
         "trays", "spools", "gate", "tuning", "paint", "shuttle")
FIXTURES = Path(__file__).parent / "AutonomousPilot" / "Fixtures"
ORDER = [(case, mode) for i, case in enumerate(CASES)
         for mode in pilot.MODES[i % len(pilot.MODES):] + pilot.MODES[:i % len(pilot.MODES)]]


def load(directory):
    manifest = json.loads((directory / "round.json").read_text(encoding="utf-8-sig"))
    if manifest["live"] is not True:
        raise ValueError("An offline rehearsal cannot qualify")
    identity = tuple(UUID(manifest[k]) for k in ("run", "build", "agent"))
    rows = pilot.read_round(directory, CASES)
    if list(rows) != ORDER or any("CalculatorVerified" not in r for r in rows.values()):
        raise ValueError("Unexpected order or missing calculator checks")
    for case in CASES:
        files = list((FIXTURES / case).iterdir())
        if len(files) != 2 or any(f.read_bytes() != (directory / case / f.name).read_bytes() for f in files):
            raise ValueError(f"Different source files for {case}")
    return identity, rows


def summarize(rows):
    results = {}
    for mode in pilot.MODES:
        group = [rows[case, mode] for case in CASES]
        summary = pilot.summary(rows, mode, CASES)
        passed = {r["Id"] for r in group if pilot.passed_with_tools(r)}
        invalid = [r["Id"] for r in group if r["Status"] == "Completed" and r["Id"] not in passed]
        summary.update(median_ms=median(r["Milliseconds"] for r in group),
                       completed_without_strict_pass=invalid,
                       missed=[case for case in CASES if case not in passed],
                       quality=len(passed) / len(CASES) >= .9 and not invalid)
        results[mode] = summary
    return results


def assess(directories):
    if not 1 <= len(directories) <= 2:
        raise ValueError("Supply one or two rounds")
    rounds = [load(directory) for directory in directories]
    if len(rounds) == 2:
        first, second = (item[0] for item in rounds)
        if first[0] == second[0] or first[1:] != second[1:]:
            raise ValueError("Two distinct runs of the same builds are required")
    reports = [summarize(rows) for _, rows in rounds]
    eligible = len(reports) == 2 and all(r["quality"] and not r["missing_usage"]
                                        for report in reports for r in report.values())
    alternatives = []
    for mode in pilot.MODES[1:]:
        def improves(report):
            single, other = report["single"], report[mode]
            return (set(other["missed"]) <= set(single["missed"])
                    and (len(other["missed"]) < len(single["missed"])
                         or single["median_ms"] > 0 and other["median_ms"] <= .8 * single["median_ms"]))
        if eligible and all(map(improves, reports)):
            alternatives.append(mode)
    return dict(rounds=reports, requests=sum(r["requests"] for report in reports for r in report.values()),
                evaluation_passed=eligible, default_candidates=alternatives)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("rounds", nargs="+", type=Path)
    print(json.dumps(assess(cli.parse_args().rounds), indent=2))
