"""Score one or two full release rounds without exposing answers or provider IDs."""
import argparse
import json
from pathlib import Path
from statistics import median
from uuid import UUID

import compare_autonomous as pilot

CASES = ("beacon", "canal", "harvest", "returns", "relay", "freight",
         "trays", "spools", "gate", "tuning", "paint", "shuttle")
ROUTES = {
    "gallery": "parallel", "bottles": "sequential", "ferry": "single",
    "kiln": "parallel", "shift": "sequential", "parcel": "single",
    "labels": "parallel", "curtain": "sequential", "roast": "single",
    "exams": "parallel", "binding": "sequential", "rehearsal": "single",
}
CANDIDATE = {
    "orchard": "parallel", "gloves": "sequential", "tram": "single",
    "pottery": "parallel", "signal": "sequential", "wetland": "single",
    "rope": "parallel", "recital": "sequential", "tapestry": "single",
    "tunnel": "parallel", "mosaic": "sequential", "costume": "single",
}
EVIDENCE = {
    "relayteam": "parallel", "meal": "sequential", "auction": "single",
    "fleece": "parallel", "pavilion": "sequential", "census": "single",
    "cable": "parallel", "seminar": "sequential", "shipping": "single",
    "canopy": "parallel", "bulbs": "sequential", "timetable": "single",
}
STABILITY = {
    "stewards": "parallel", "costumes": "sequential", "berth": "single",
    "postage": "parallel", "lantern": "sequential", "reserves": "single",
    "canvas": "parallel", "workshop": "sequential", "locker": "single",
    "edition": "parallel", "tiles": "sequential", "curator": "single",
}
QUALIFICATION = {
    "mural": "parallel", "guides": "sequential", "granary": "single",
    "aquarium": "parallel", "ribbon": "sequential", "auditorium": "single",
    "fellowship": "parallel", "printing": "sequential", "station": "single",
    "vials": "parallel", "soundcheck": "sequential", "patron": "single",
}
RC = {
    "facade": "parallel", "seeds": "sequential", "classes": "single",
    "soloists": "parallel", "garland": "sequential", "potatoes": "single",
    "ceramics": "parallel", "instructors": "sequential", "residence": "single",
    "envelopes": "parallel", "pipework": "sequential", "harbour": "single",
}
RC2 = {
    "stage": "parallel", "library": "sequential", "lodging": "single",
    "interpreters": "parallel", "fencing": "sequential", "tulips": "single",
    "coasters": "parallel", "climbing": "sequential", "shelving": "single",
    "marbles": "parallel", "tracks": "sequential", "journal": "single",
}
FIXTURES = Path(__file__).parent / "AutonomousPilot" / "Fixtures"
ORDER = [(case, mode) for i, case in enumerate(CASES)
         for mode in pilot.MODES[i % len(pilot.MODES):] + pilot.MODES[:i % len(pilot.MODES)]]


def check_rc(directory, expected=RC):
    manifest = json.loads((directory / "round.json").read_text(encoding="utf-8-sig"))
    routes = manifest.get("routes")
    if manifest["live"] is not False or routes != expected or list(routes) != list(expected):
        raise ValueError("Expected the frozen release candidate rehearsal")
    verify_fixtures(directory, expected)


def load(directory, adaptive=False, routes=ROUTES, modes=pilot.MODES):
    manifest = json.loads((directory / "round.json").read_text(encoding="utf-8-sig"))
    if manifest["live"] is not True:
        raise ValueError("An offline rehearsal cannot qualify")
    identity = tuple(UUID(manifest[k]) for k in ("run", "build", "agent"))
    cases = tuple(routes) if adaptive else CASES
    if adaptive and manifest.get("routes") != routes:
        raise ValueError("Missing or altered pre-run routing decisions")
    rows = pilot.read_round(directory, cases, modes)
    order = [(case, mode) for i, case in enumerate(cases)
             for mode in modes[i % len(modes):] + modes[:i % len(modes)]]
    if list(rows) != order or any("CalculatorVerified" not in r for r in rows.values()):
        raise ValueError("Unexpected order or missing calculator checks")
    verify_fixtures(directory, cases)
    return identity, rows


def verify_fixtures(directory, cases):
    for case in cases:
        files = list((FIXTURES / case).iterdir())
        if len(files) != 2 or any(f.read_bytes() != (directory / case / f.name).read_bytes() for f in files):
            raise ValueError(f"Different source files for {case}")


def summarize(rows, cases=CASES, modes=pilot.MODES):
    results = {}
    for mode in modes:
        group = [rows[case, mode] for case in cases]
        summary = pilot.summary(rows, mode, cases)
        passed = {r["Id"] for r in group if pilot.passed_with_tools(r)}
        invalid = [r["Id"] for r in group if r["Status"] == "Completed" and r["Id"] not in passed]
        summary.update(median_ms=median(r["Milliseconds"] for r in group),
                       completed_without_strict_pass=invalid,
                       missed=[case for case in cases if case not in passed],
                       quality=len(passed) / len(cases) >= .9 and not invalid)
        results[mode] = summary
    return results


def projected(rows, routes=ROUTES):
    # Reuse the preselected attempt for each case. Never include these requests twice.
    selected = {(case, "projection"): rows[case, mode] for case, mode in routes.items()}
    result = pilot.summary(selected, "projection", tuple(routes))
    result.update(median_ms=median(r["Milliseconds"] for r in selected.values()),
                  missed=[case for (case, _), row in selected.items() if not pilot.passed_with_tools(row)],
                  completed_without_strict_pass=[case for (case, _), row in selected.items()
                                                 if row["Status"] == "Completed" and not pilot.passed_with_tools(row)])
    return result


def assess(directories, adaptive=False, candidate=False, evidence=False, stability=False,
           qualification=False, rc=False, rc2=False):
    if sum((adaptive, candidate, evidence, stability, qualification, rc, rc2)) > 1:
        raise ValueError("Choose only one evaluation suite")
    routes = (RC2 if rc2 else RC if rc else QUALIFICATION if qualification else STABILITY if stability else EVIDENCE if evidence
              else CANDIDATE if candidate else ROUTES)
    adaptive = adaptive or candidate or evidence or stability or qualification or rc or rc2
    if not 1 <= len(directories) <= 2:
        raise ValueError("Supply one or two rounds")
    rounds = [load(directory, adaptive, routes) for directory in directories]
    if len(rounds) == 2:
        first, second = (item[0] for item in rounds)
        if first[0] == second[0] or first[1:] != second[1:]:
            raise ValueError("Two distinct runs of the same builds are required")
    reports = [summarize(rows, tuple(routes) if adaptive else CASES) for _, rows in rounds]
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
    result = dict(rounds=reports, requests=sum(r["requests"] for report in reports for r in report.values()),
                  evaluation_passed=eligible, default_candidates=alternatives)
    if adaptive:
        result["projection"] = [projected(rows, routes) for _, rows in rounds]
    return result


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    suite = cli.add_mutually_exclusive_group()
    suite.add_argument("--adaptive", action="store_true")
    suite.add_argument("--candidate", action="store_true")
    suite.add_argument("--evidence", action="store_true")
    suite.add_argument("--stability", action="store_true")
    suite.add_argument("--qualification", action="store_true")
    suite.add_argument("--rc", action="store_true")
    suite.add_argument("--check-rc", action="store_true")
    suite.add_argument("--rc2", action="store_true")
    suite.add_argument("--check-rc2", action="store_true")
    cli.add_argument("rounds", nargs="+", type=Path)
    args = cli.parse_args()
    if args.check_rc or args.check_rc2:
        if len(args.rounds) != 1:
            cli.error("Supply one rehearsal directory")
        check_rc(args.rounds[0], RC2 if args.check_rc2 else RC)
    else:
        print(json.dumps(assess(args.rounds, args.adaptive, args.candidate, args.evidence, args.stability,
                                args.qualification, args.rc, args.rc2), indent=2))
