"""Score two real Adaptive rounds without printing model responses or task text."""
import argparse
import json
from pathlib import Path

import release_evaluation as grading

MODE = "routed"
ROUTES = grading.QUALIFICATION


def load(directory):
    identity, rows = grading.load(directory, adaptive=True, routes=ROUTES, modes=(MODE,))
    transitions = {}
    for (case, _), row in rows.items():
        initial, final = row["InitialStrategy"], row["FinalStrategy"]
        recovered = row["Fallback"]
        if initial != ROUTES[case] or type(recovered) is not bool:
            raise ValueError(f"Unexpected starting strategy for {case}")
        if recovered:
            if initial not in ("single", "parallel") or final != "sequential":
                raise ValueError(f"Invalid fallback for {case}")
            transitions[case] = [initial, final]
        elif final != initial:
            raise ValueError(f"Unreported change of strategy for {case}")
    report = grading.summarize(rows, tuple(ROUTES), modes=(MODE,))[MODE]
    report["fallbacks"] = transitions
    return identity, report


def assess(directories):
    if len(directories) != 2:
        raise ValueError("Supply both real Adaptive rounds")
    (first, one), (second, two) = map(load, directories)
    if first[0] == second[0] or first[1:] != second[1:]:
        raise ValueError("Expected distinct runs of the same builds")
    return dict(rounds=[one, two], requests=one["requests"] + two["requests"],
                regression_passed=all(r["quality"] and not r["missing_usage"] for r in (one, two)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("rounds", nargs=2, type=Path)
    print(json.dumps(assess(parser.parse_args().rounds), indent=2))
