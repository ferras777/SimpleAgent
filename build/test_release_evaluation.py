"""Exercise release criteria with synthetic scores and local input copies."""
import json
from pathlib import Path
import shutil
import tempfile
import unittest
from uuid import uuid4

import release_evaluation as release


class ReleaseTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.paths = [Path(temp.name) / n for n in ("one", "two")]
        manifest = dict(build=str(uuid4()), agent=str(uuid4()), live=True)
        for directory in self.paths:
            for case in release.CASES:
                shutil.copytree(release.FIXTURES / case, directory / case)
            (directory / "round.json").write_text(json.dumps(dict(manifest, run=str(uuid4()))))
        self.rows = [dict(Id=case, Mode=mode, MODEL=release.pilot.MODEL, LIMIT=10, Status="Completed",
                          Correct=True, Located=True, MissingUsage=False, Tokens=35,
                          Milliseconds=80 if mode == "parallel" else 100,
                          Overlap=False, Calls=5, Rejected=0, Repairs=0, Answer="private",
                          CalculatorVerified=True if case in release.pilot.ARITHMETIC else None)
                     for case, mode in release.ORDER]
        for path in self.paths:
            self.save(path)

    def save(self, path):
        (path / "results.jsonl").write_text("\n".join(map(json.dumps, self.rows)), encoding="utf-8")

    def test_requires_distinct_rounds_and_complete_usage(self):
        self.assertFalse(release.assess(self.paths[:1])["evaluation_passed"])
        with self.assertRaises(ValueError):
            release.assess(self.paths[:1] * 2)
        report = release.assess(self.paths)
        self.assertTrue(report["evaluation_passed"])
        self.assertEqual(["parallel"], report["default_candidates"])
        self.assertNotIn("private", json.dumps(report))
        self.rows[0].update(MissingUsage=True, Tokens=None)
        self.save(self.paths[1])
        self.assertFalse(release.assess(self.paths)["evaluation_passed"])

    def test_reviews_count_as_incomplete_and_completed_errors_block_release(self):
        row = next(r for r in self.rows if r["Id"] == "trays" and r["Mode"] == "parallel")
        row.update(CalculatorVerified=False)
        self.save(self.paths[0])
        self.assertFalse(release.assess(self.paths)["evaluation_passed"])
        row.update(Status="NeedsReview", Correct=False, Located=False)
        self.save(self.paths[0])
        self.assertTrue(release.assess(self.paths)["evaluation_passed"])
        self.assertEqual([], release.assess(self.paths)["default_candidates"])
        next(r for r in self.rows if r["Mode"] == "parallel").update(
            Status="NeedsReview", Correct=False, Located=False)
        self.save(self.paths[0])
        self.assertFalse(release.assess(self.paths)["evaluation_passed"])

    def test_adaptive_projection_uses_only_frozen_routes_without_extra_calls(self):
        path = self.paths[0]
        manifest = path / "round.json"
        data = json.loads(manifest.read_text())
        data["routes"] = release.ROUTES
        manifest.write_text(json.dumps(data))
        for case in release.ROUTES:
            shutil.copytree(release.FIXTURES / case, path / case)
        for row in self.rows:
            row["Id"] = list(release.ROUTES)[release.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in release.pilot.ARITHMETIC else None
        next(r for r in self.rows if r["Id"] == "gallery" and r["Mode"] == "parallel").update(Correct=False)
        next(r for r in self.rows if r["Id"] == "labels" and r["Mode"] == "single").update(Correct=False)
        self.save(path)
        report = release.assess([path], adaptive=True)
        self.assertEqual(180, report["requests"])
        self.assertEqual(["gallery"], report["projection"][0]["missed"])
        self.assertEqual(60, report["projection"][0]["requests"])
        data["routes"] = dict(release.ROUTES, gallery="single")
        manifest.write_text(json.dumps(data))
        with self.assertRaises(ValueError):
            release.assess([path], adaptive=True)

    def test_candidate_has_distinct_inputs_and_its_own_frozen_projection(self):
        self.assertFalse(set(release.CANDIDATE) & (set(release.ROUTES) | set(release.CASES)))
        path = self.paths[0]
        manifest = path / "round.json"
        data = json.loads(manifest.read_text())
        data["routes"] = release.CANDIDATE
        manifest.write_text(json.dumps(data))
        for case in release.CANDIDATE:
            shutil.copytree(release.FIXTURES / case, path / case)
        for row in self.rows:
            row["Id"] = list(release.CANDIDATE)[release.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in release.pilot.ARITHMETIC else None
        self.save(path)
        with self.assertRaises(ValueError):
            release.assess([path], adaptive=True)
        report = release.assess([path], candidate=True)
        self.assertEqual(180, report["requests"])
        self.assertEqual(60, report["projection"][0]["requests"])
        self.assertFalse(report["evaluation_passed"])

    def test_evidence_has_distinct_inputs_and_its_own_frozen_projection(self):
        self.assertFalse(set(release.EVIDENCE) & (set(release.ROUTES) | set(release.CASES)
                                                  | set(release.CANDIDATE)))
        path = self.paths[0]
        manifest = path / "round.json"
        data = json.loads(manifest.read_text())
        data["routes"] = release.EVIDENCE
        manifest.write_text(json.dumps(data))
        for case in release.EVIDENCE:
            shutil.copytree(release.FIXTURES / case, path / case)
        for row in self.rows:
            row["Id"] = list(release.EVIDENCE)[release.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in release.pilot.ARITHMETIC else None
        self.save(path)
        with self.assertRaises(ValueError):
            release.assess([path], adaptive=True)
        report = release.assess([path], evidence=True)
        self.assertEqual(180, report["requests"])
        self.assertEqual(60, report["projection"][0]["requests"])
        self.assertFalse(report["evaluation_passed"])

    def test_stability_has_distinct_inputs_and_its_own_frozen_projection(self):
        self.assertFalse(set(release.STABILITY) & (set(release.ROUTES) | set(release.CASES)
                                                  | set(release.CANDIDATE) | set(release.EVIDENCE)))
        path = self.paths[0]
        manifest = path / "round.json"
        data = json.loads(manifest.read_text())
        data["routes"] = release.STABILITY
        manifest.write_text(json.dumps(data))
        for case in release.STABILITY:
            shutil.copytree(release.FIXTURES / case, path / case)
        for row in self.rows:
            row["Id"] = list(release.STABILITY)[release.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in release.pilot.ARITHMETIC else None
        self.save(path)
        with self.assertRaises(ValueError):
            release.assess([path], adaptive=True)
        report = release.assess([path], stability=True)
        self.assertEqual(180, report["requests"])
        self.assertEqual(60, report["projection"][0]["requests"])
        self.assertFalse(report["evaluation_passed"])

    def test_qualification_has_distinct_inputs_and_its_own_frozen_projection(self):
        self.assertFalse(set(release.QUALIFICATION) & (set(release.ROUTES) | set(release.CASES)
                                                  | set(release.CANDIDATE) | set(release.EVIDENCE)
                                                  | set(release.STABILITY)))
        path = self.paths[0]
        manifest = path / "round.json"
        data = json.loads(manifest.read_text())
        data["routes"] = release.QUALIFICATION
        manifest.write_text(json.dumps(data))
        for case in release.QUALIFICATION:
            shutil.copytree(release.FIXTURES / case, path / case)
        for row in self.rows:
            row["Id"] = list(release.QUALIFICATION)[release.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in release.pilot.ARITHMETIC else None
        self.save(path)
        with self.assertRaises(ValueError):
            release.assess([path], adaptive=True)
        report = release.assess([path], qualification=True)
        self.assertEqual(180, report["requests"])
        self.assertEqual(60, report["projection"][0]["requests"])
        self.assertFalse(report["evaluation_passed"])

    def test_rc_requires_fresh_files_and_strict_passes_in_each_mode(self):
        import routed_evaluation
        for older in (release.CASES, release.ROUTES, release.CANDIDATE, release.EVIDENCE,
                      release.STABILITY, release.QUALIFICATION, routed_evaluation.INDEPENDENT):
            self.assertTrue(set(older).isdisjoint(release.RC))
        with self.assertRaises(ValueError):
            release.assess(self.paths, rc=True)
        for row in self.rows:
            row["Id"] = list(release.RC)[release.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in release.pilot.ARITHMETIC else None
        for path in self.paths:
            for case in release.RC:
                shutil.copytree(release.FIXTURES / case, path / case)
            manifest = path / "round.json"
            data = json.loads(manifest.read_text())
            manifest.write_text(json.dumps(dict(data, routes=release.RC, live=False)))
            release.check_rc(path)
            manifest.write_text(json.dumps(dict(data, routes=release.RC)))
            with self.assertRaises(ValueError):
                release.check_rc(path)
            self.save(path)
        self.assertTrue(release.assess(self.paths, rc=True)["evaluation_passed"])
        next(r for r in self.rows if r["Id"] == "garland" and r["Mode"] == "single")["CalculatorVerified"] = False
        self.save(self.paths[1])
        self.assertFalse(release.assess(self.paths, rc=True)["evaluation_passed"])

    def test_rc2_checks_both_rounds_and_rejects_prior_sets(self):
        import routed_evaluation
        for older in (release.CASES, release.ROUTES, release.CANDIDATE, release.EVIDENCE,
                      release.STABILITY, release.QUALIFICATION, release.RC, routed_evaluation.INDEPENDENT):
            self.assertTrue(set(older).isdisjoint(release.RC2))
        for row in self.rows:
            row["Id"] = list(release.RC2)[release.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in release.pilot.ARITHMETIC else None
        for path in self.paths:
            for case in release.RC2:
                shutil.copytree(release.FIXTURES / case, path / case)
            manifest = path / "round.json"
            data = json.loads(manifest.read_text())
            manifest.write_text(json.dumps(dict(data, routes=release.RC2, live=False)))
            release.check_rc(path, release.RC2)
            with self.assertRaises(ValueError):
                release.check_rc(path)
            manifest.write_text(json.dumps(dict(data, routes=release.RC2)))
            self.save(path)
        with self.assertRaises(ValueError):
            release.assess(self.paths, rc=True)
        self.assertTrue(release.assess(self.paths, rc2=True)["evaluation_passed"])
        next(r for r in self.rows if r["Id"] == "marbles" and r["Mode"] == "parallel")["CalculatorVerified"] = False
        self.save(self.paths[1])
        self.assertFalse(release.assess(self.paths, rc2=True)["evaluation_passed"])

    def test_detects_reordering_and_input_changes(self):
        self.rows.reverse()
        self.save(self.paths[0])
        with self.assertRaises(ValueError):
            release.assess(self.paths)
        next((self.paths[1] / "gate").iterdir()).write_bytes(b"changed")
        with self.assertRaises(ValueError):
            release.assess(self.paths[1:])
