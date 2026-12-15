"""Exercise the schedule and reporting without contacting a model."""

import contextlib
import importlib.util
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

SPEC = importlib.util.spec_from_file_location("pilot", Path(__file__).with_name("team-pilot.py"))
pilot = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(pilot)
FAMILIES = pilot.FAMILIES
PLAN = list(pilot.schedule(FAMILIES, 2))


def rows():
    return [dict(round=trial, task_id=task, mode=mode, model=pilot.MODEL, request_limit=8,
                 status="completed", correct=True, started_turns=5, model_turns=5,
                 elapsed_ms=150, response_tokens=90, tool_errors=0) for trial, task, mode in PLAN]


class PairedEvaluationTests(unittest.TestCase):
    def test_schedule_balances_mode_order_for_every_task(self):
        self.assertEqual(len(PLAN), 32)
        self.assertEqual(len(set(PLAN)), 32)
        for family in FAMILIES:
            for variant in ("a", "b"):
                modes = [mode for _, task, mode in PLAN if task == f"{family}-{variant}"]
                self.assertIn(modes, [["single", "team", "team", "single"], ["team", "single", "single", "team"]])

    def test_preflight_rejects_an_indistinguishable_pair(self):
        labels = [{"Id": "mandate-a", "Expected": "A"}, {"Id": "mandate-b", "Expected": "B"}]
        tasks = [(pilot.CONFLICTS, row["Id"]) for row in labels]
        with patch.object(subprocess, "check_output", return_value=b"[true,true,true,true]"), \
                self.assertRaises(SystemExit):
            pilot.check_scorer(labels, tasks, {})

    def test_equal_totals_do_not_hide_losses(self):
        sample = rows()
        sample[0]["correct"] = False
        sample[2]["correct"] = False
        sample[1]["response_tokens"] = None
        result = pilot.analyze(sample, FAMILIES, 2)
        self.assertEqual(result["gains"], ["1/settlement-a"])
        self.assertEqual(result["regressions"], ["1/settlement-b"])
        for mode in ("single", "team"):
            self.assertEqual(result[mode]["correct"], 15)
            self.assertEqual(result[mode]["both_correct"], 7)
        self.assertIsNone(result["team"]["response_tokens"])
        self.assertEqual(result["single"]["response_tokens"], 1440)

    def test_incomplete_or_incomparable_results_are_rejected(self):
        for change in (dict(correct=None), dict(status="failed"), dict(request_limit=9), dict(model="other"),
                       dict(round=2), dict(model_turns=9, started_turns=9), dict(started_turns=6),
                       dict(response_tokens=-1), dict(mode="team")):
            sample = rows()
            sample[0].update(change)
            with self.subTest(change=change), self.assertRaises(ValueError):
                pilot.analyze(sample, FAMILIES, 2)
        with self.assertRaises(ValueError):
            pilot.analyze(rows()[:-1], FAMILIES, 2)

    def test_insufficient_or_missing_ceiling_stops_before_starting_any_process(self):
        for extra in ([], ["--max-requests", "255"]):
            with patch.object(sys, "argv", ["pilot", "--suite", "conflicts", "--live", *extra]), \
                    patch.object(subprocess, "Popen") as process, contextlib.redirect_stderr(io.StringIO()), \
                    contextlib.redirect_stdout(io.StringIO()), self.assertRaises(SystemExit) as error:
                pilot.main()
            self.assertEqual(error.exception.code, 2)
            process.assert_not_called()

    def test_one_family_uses_four_bounded_processes_and_only_saves_metrics_in_summary(self):
        def simulate(command, *, cwd, env, stdout, stderr):
            self.assertIn("--no-web", command)
            self.assertEqual(command[command.index("--max-requests") + 1], "8")
            self.assertEqual(env["SimpleAgent__MaxTurns"], "8")
            self.assertNotIn("OTEL_EXPORTER_OTLP_ENDPOINT", env)
            row = rows()[0]
            row.update(task_id=command[command.index("--id") + 1], model_answer="private")
            command[command.index("--report") + 1].write_text(json.dumps(row), encoding="utf-8")
            return subprocess.CompletedProcess(command, 0)

        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "trial"
            argv = ["pilot", "--suite", "conflicts", "--family", "dispatch", "--rounds", "1",
                    "--max-requests", "32", "--output", str(path), "--live"]
            env = {"OPENAI_API_KEY": "fixture", "PATH": "", "OTEL_EXPORTER_OTLP_ENDPOINT": "fixture"}
            with patch.object(sys, "argv", argv), patch.dict(os.environ, env, clear=True), \
                    patch.object(pilot, "preflight"), \
                    patch.object(subprocess, "run", side_effect=simulate) as process, \
                    contextlib.redirect_stdout(io.StringIO()):
                pilot.main()
                with self.assertRaises(FileExistsError):
                    pilot.main()
            self.assertEqual(process.call_count, 4)
            self.assertEqual(["--team" in call.args[0] for call in process.call_args_list], [False, True, True, False])
            summary = (path / "summary.jsonl").read_text(encoding="utf-8")
            self.assertNotIn("private", summary)
            saved = [json.loads(line) for line in summary.splitlines()]
            self.assertEqual(pilot.analyze(saved, ("dispatch",), 1)["team"]["both_correct"], 1)


if __name__ == "__main__":
    unittest.main()
