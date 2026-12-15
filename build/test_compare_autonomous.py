"""Verify the comparison on synthetic reports without invoking a model."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location("pilot", Path(__file__).with_name("compare_autonomous.py"))
pilot = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(pilot)


class ComparisonTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.old = Path(temp.name) / "old"
        self.new = Path(temp.name) / "new"
        self.rows = [dict(Id=case, Mode=mode, MODEL=pilot.MODEL, LIMIT=10, Status="Completed",
                          Correct=True, Located=True, MissingUsage=False, Tokens=35, Milliseconds=120,
                          Overlap=False, Calls=5, Rejected=0, Repairs=0, Answer="private")
                     for case in pilot.CASES for mode in pilot.MODES]
        for root in (self.old, self.new):
            for case in pilot.CASES:
                (root / case).mkdir(parents=True)
                for name in ("west.txt", "east.txt"):
                    (root / case / name).write_text(name, encoding="utf-8")
            self.save(root, self.rows)

    @staticmethod
    def save(root, rows):
        (root / "results.jsonl").write_text("\n".join(map(json.dumps, rows)), encoding="utf-8")

    def test_reports_tool_use_without_rescoring_older_runs(self):
        for row in self.rows:
            row["CalculatorVerified"] = row["Id"] == "stock" if row["Id"] in pilot.ARITHMETIC else None
        self.save(self.new, self.rows)
        result = pilot.compare(self.old, self.new)["single"]
        self.assertIsNone(result["baseline"]["passed_with_tools"])
        self.assertIsNone(result["gains_with_tools"])
        self.assertIsNone(result["regressions_with_tools"])
        self.assertEqual(4, result["candidate"]["passed"])
        self.assertEqual(3, result["candidate"]["passed_with_tools"])
        self.assertEqual(1, result["candidate"]["calculations_verified"])
        self.rows[3]["CalculatorVerified"] = 1
        self.save(self.new, self.rows)
        with self.assertRaises(ValueError):
            pilot.compare(self.old, self.new)

    def test_reports_strict_changes_and_recovered_cases_without_exposing_rows(self):
        for row in self.rows:
            row["CalculatorVerified"] = row["Id"] == "stock" if row["Id"] in pilot.ARITHMETIC else None
        self.save(self.old, self.rows)
        for row in self.rows:
            row["RecoveredRows"] = row["Id"] == "venue" and row["Mode"] == "parallel"
            if row["Id"] in pilot.ARITHMETIC:
                row["CalculatorVerified"] = not row["CalculatorVerified"]
        self.save(self.new, self.rows)
        result = pilot.compare(self.old, self.new)["parallel"]
        self.assertEqual([], result["gains"])
        self.assertEqual([], result["regressions"])
        self.assertEqual(["margin"], result["gains_with_tools"])
        self.assertEqual(["stock"], result["regressions_with_tools"])
        self.assertIsNone(result["baseline"]["recovered_rows_cases"])
        self.assertEqual(["venue"], result["candidate"]["recovered_rows_cases"])
        self.assertNotIn("private", json.dumps(result))

    def test_mixed_suite_requires_identical_binary_inputs(self):
        rows = [dict(self.rows[0], Id=case, Mode=mode, CalculatorVerified=True if case in pilot.ARITHMETIC else None)
                for case in pilot.MIXED for mode in pilot.MODES]
        for root in (self.old, self.new):
            for case, files in pilot.MIXED_FILES.items():
                (root / case).mkdir()
                for name in files:
                    (root / case / name).write_bytes(b"\xff")
            self.save(root, rows)
        result = pilot.compare(self.old, self.new, pilot.MIXED)
        self.assertEqual(4, result["parallel"]["candidate"]["passed_with_tools"])
        (self.new / "refund" / "east.xlsx").write_bytes(b"\xfe")
        with self.assertRaisesRegex(ValueError, "Changed input for refund"):
            pilot.compare(self.old, self.new, pilot.MIXED)

    def test_equal_totals_preserve_gains_and_losses(self):
        self.save(self.old, [dict(self.rows[0], Located=False), *self.rows[1:]])
        self.rows[3].update(Located=False)
        self.save(self.new, self.rows[::-1])
        result = pilot.compare(self.old, self.new)
        self.assertEqual(["venue"], result["single"]["gains"])
        self.assertEqual(["stock"], result["single"]["regressions"])
        self.assertEqual(1, result["single"]["candidate"]["completed_failing_source_check"])
        self.assertNotIn("private", json.dumps(result))

    def test_keeps_stops_and_suppresses_partial_token_totals(self):
        self.rows[2].update(Status="NeedsReview", Correct=False, Located=False, MissingUsage=True)
        self.save(self.new, self.rows)
        summary = pilot.compare(self.old, self.new)["parallel"]["candidate"]
        self.assertEqual(3, summary["completed"])
        self.assertEqual(1, summary["needs_review"])
        self.assertEqual(0, summary["other_incomplete"])
        self.assertEqual(20, summary["requests"])
        self.assertEqual(1, summary["missing_usage"])
        self.assertIsNone(summary["tokens"])

    def test_rejects_missing_duplicate_or_inconsistent_attempts(self):
        for rows in (self.rows[:-1], [self.rows[1], *self.rows[1:]]):
            self.save(self.new, rows)
            with self.assertRaises(ValueError):
                pilot.compare(self.old, self.new)
        for changes in (dict(MODEL="other"), dict(LIMIT=8), dict(Calls=11), dict(Calls=True),
                        dict(RecoveredRows=1), dict(Tokens=None), dict(Located=1), dict(Status="Failed")):
            with self.subTest(changes=changes):
                self.save(self.new, [dict(self.rows[0], **changes), *self.rows[1:]])
                with self.assertRaises(ValueError):
                    pilot.compare(self.old, self.new)

    def test_new_suite_is_separate(self):
        with self.assertRaises(ValueError):
            pilot.compare(self.old, self.new, pilot.FRESH)
        mapping = dict(zip(pilot.CASES, pilot.FRESH, strict=True))
        for root in (self.old, self.new):
            for old, new in mapping.items():
                (root / old).rename(root / new)
            self.save(root, [dict(row, Id=mapping[row["Id"]]) for row in self.rows])
        result = pilot.compare(self.old, self.new, pilot.FRESH)
        self.assertEqual(4, result["parallel"]["candidate"]["passed"])
        with self.assertRaises(ValueError):
            pilot.compare(self.old, self.new)

    def test_third_suite_is_separate_and_checks_both_calculations(self):
        for root in (self.old, self.new):
            for original, case in zip(pilot.CASES, pilot.HOLDOUT, strict=True):
                (root / original).rename(root / case)
        for row in self.rows:
            row["Id"] = pilot.HOLDOUT[pilot.CASES.index(row["Id"])]
            row["CalculatorVerified"] = True if row["Id"] in ("balance", "registry") else None
        self.save(self.old, self.rows)
        self.save(self.new, self.rows)
        values = pilot.compare(self.old, self.new, pilot.HOLDOUT)["single"]["candidate"]
        self.assertEqual(4, values["passed_with_tools"])
        self.assertEqual(2, values["calculations_verified"])
        for cases in (pilot.FRESH, pilot.CASES):
            with self.assertRaises(ValueError):
                pilot.compare(self.old, self.new, cases)

    def test_structured_suite_checks_arithmetic_and_rejects_mixed_sets(self):
        mapping = dict(zip(pilot.CASES, pilot.STRUCTURED, strict=True))
        for row in self.rows:
            row["Id"] = mapping[row["Id"]]
            row["CalculatorVerified"] = True if row["Id"] in ("packing", "stipend") else None
        for root in (self.old, self.new):
            for original, case in mapping.items():
                (root / original).rename(root / case)
            self.save(root, self.rows)
        next(row for row in self.rows if row["Id"] == "stipend")["CalculatorVerified"] = False
        self.save(self.new, self.rows)
        result = pilot.compare(self.old, self.new, pilot.STRUCTURED)["single"]
        self.assertEqual(4, result["candidate"]["passed"])
        self.assertEqual(3, result["candidate"]["passed_with_tools"])
        self.assertEqual(["stipend"], result["regressions_with_tools"])
        for cases in (pilot.HOLDOUT, pilot.FRESH, pilot.CASES):
            with self.assertRaises(ValueError):
                pilot.compare(self.old, self.new, cases)

    def test_rejects_changed_inputs(self):
        (self.new / "venue" / "east.txt").write_text("different", encoding="utf-8")
        with self.assertRaises(ValueError):
            pilot.compare(self.old, self.new)


if __name__ == "__main__":
    unittest.main()
