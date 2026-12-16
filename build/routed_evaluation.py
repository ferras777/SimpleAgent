"""Score two real Adaptive rounds without printing model responses or task text."""
import argparse
import json
from pathlib import Path

import release_evaluation as grading

MODE = "routed"
ROUTES = grading.QUALIFICATION
INDEPENDENT = {
    "dye": "parallel", "bakery": "sequential", "lanes": "single",
    "benches": "parallel", "booklets": "sequential", "honey": "single",
    "rental": "parallel", "mentors": "sequential", "weaving": "single",
    "bulksale": "parallel", "hourglass": "sequential", "exhibit": "single",
}


def check_independent(directory):
    manifest = json.loads((directory / "round.json").read_text(encoding="utf-8-sig"))
    routes = manifest.get("routes")
    if manifest["live"] is not False or routes != INDEPENDENT or list(routes) != list(INDEPENDENT):
        raise ValueError("Expected the frozen independent route order in an offline rehearsal")
    grading.verify_fixtures(directory, INDEPENDENT)


def load(directory, routes=ROUTES):
    identity, rows = grading.load(directory, adaptive=True, routes=routes, modes=(MODE,))
    transitions = {}
    for (case, _), row in rows.items():
        initial, final = row["InitialStrategy"], row["FinalStrategy"]
        recovered = row["Fallback"]
        if initial != routes[case] or type(recovered) is not bool:
            raise ValueError(f"Unexpected starting strategy for {case}")
        if recovered:
            if initial not in ("single", "parallel") or final != "sequential":
                raise ValueError(f"Invalid fallback for {case}")
            transitions[case] = [initial, final]
        elif final != initial:
            raise ValueError(f"Unreported change of strategy for {case}")
    report = grading.summarize(rows, tuple(routes), modes=(MODE,))[MODE]
    report["fallbacks"] = transitions
    return identity, report


def assess(directories, independent=False):
    if len(directories) != 2:
        raise ValueError("Supply both real Adaptive rounds")
    routes = INDEPENDENT if independent else ROUTES
    (first, one), (second, two) = (load(path, routes) for path in directories)
    if first[0] == second[0] or first[1:] != second[1:]:
        raise ValueError("Expected distinct runs of the same builds")
    outcome = "independent_passed" if independent else "regression_passed"
    return {"rounds": [one, two], "requests": one["requests"] + two["requests"],
            outcome: all(r["quality"] and not r["missing_usage"] for r in (one, two))}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    suite = parser.add_mutually_exclusive_group()
    suite.add_argument("--independent", action="store_true", help="Score the independent Adaptive pairs")
    suite.add_argument("--check-independent", action="store_true", help="Verify one offline rehearsal")
    parser.add_argument("rounds", nargs="+", type=Path)
    args = parser.parse_args()
    if args.check_independent:
        if len(args.rounds) != 1:
            parser.error("Supply one rehearsal directory")
        check_independent(args.rounds[0])
    else:
        print(json.dumps(assess(args.rounds, args.independent), indent=2))
