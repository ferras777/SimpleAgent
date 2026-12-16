"""Validate the routed pilot with synthetic scores and the checked-in fixtures."""
import json
from pathlib import Path
import shutil
import tempfile
import unittest
from uuid import uuid4

import routed_evaluation as routed


class RoutedTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.prepare(routed.ROUTES)

    def prepare(self, routes):
        self.paths = [self.root / n for n in ("one", "two")]
        manifest = dict(build=str(uuid4()), agent=str(uuid4()), live=True, routes=routes)
        pilot = routed.grading.pilot
        self.rows = [dict(Id=case, Mode="routed", MODEL=pilot.MODEL, LIMIT=10, Status="Completed",
                          Correct=True, Located=True, MissingUsage=False, Tokens=35, Milliseconds=90,
                          InitialStrategy=mode, FinalStrategy=mode, Fallback=False, Overlap=False,
                          Calls=10, Rejected=0, Repairs=0, Answer="private",
                          CalculatorVerified=True if case in pilot.ARITHMETIC else None)
                     for case, mode in routes.items()]
        for directory in self.paths:
            for case in routes:
                shutil.copytree(routed.grading.FIXTURES / case, directory / case)
            (directory / "round.json").write_text(json.dumps(dict(manifest, run=str(uuid4()))))
            self.save(directory)

    def save(self, directory):
        (directory / "results.jsonl").write_text("\n".join(map(json.dumps, self.rows)), encoding="utf-8")

    def test_independent_rounds_cannot_reuse_regression_cases(self):
        with self.assertRaises(ValueError):
            routed.assess(self.paths, independent=True)
        self.prepare(routed.INDEPENDENT)
        self.assertTrue(routed.assess(self.paths, independent=True)["independent_passed"])
        with self.assertRaises(ValueError):
            routed.assess(self.paths)
        self.rows[1]["CalculatorVerified"] = False
        self.save(self.paths[1])
        self.assertFalse(routed.assess(self.paths, independent=True)["independent_passed"])

    def test_preflight_checks_offline_routes_order_and_files(self):
        directory = self.root / "check"
        self.root = directory
        self.prepare(routed.INDEPENDENT)
        path = self.paths[0]
        manifest = path / "round.json"
        with self.assertRaises(ValueError):
            routed.check_independent(path)
        manifest.write_text(json.dumps(dict(live=False, routes=routed.INDEPENDENT)))
        routed.check_independent(path)
        manifest.write_text(json.dumps(dict(live=False, routes=dict(reversed(routed.INDEPENDENT.items())))))
        with self.assertRaises(ValueError):
            routed.check_independent(path)
        manifest.write_text(json.dumps(dict(live=False, routes=routed.INDEPENDENT)))
        (path / "lanes" / "draw.txt").write_text("different")
        with self.assertRaises(ValueError):
            routed.check_independent(path)

    def test_tracks_real_fallbacks_and_cost(self):
        self.rows[0].update(FinalStrategy="sequential", Fallback=True)
        self.save(self.paths[1])
        report = routed.assess(self.paths)
        self.assertEqual(240, report["requests"])
        self.assertTrue(report["regression_passed"])
        self.assertNotIn("private", json.dumps(report))
        self.assertEqual({"mural": ["parallel", "sequential"]}, report["rounds"][1]["fallbacks"])

    def test_rejects_repeated_runs_route_changes_and_budget_overruns(self):
        with self.assertRaises(ValueError):
            routed.assess(self.paths[:1] * 2)
        original = self.rows[0]
        for change in (dict(InitialStrategy="single"), dict(FinalStrategy="single"), dict(Calls=11),
                       dict(Fallback=True), dict(Mode="parallel"), dict(Calls=None)):
            self.rows[0] = dict(original, **change)
            self.save(self.paths[0])
            with self.assertRaises(ValueError):
                routed.assess(self.paths)

    def test_missing_usage_or_unverified_calculation_fails(self):
        row = next(r for r in self.rows if r["Id"] == "ribbon")
        for change in (dict(MissingUsage=True), dict(MissingUsage=False, CalculatorVerified=False)):
            row.update(change)
            self.save(self.paths[0])
            self.assertFalse(routed.assess(self.paths)["regression_passed"])
