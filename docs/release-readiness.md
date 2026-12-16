# Release readiness

[Evaluation criteria](evaluation.md#proposed-v300-release-criteria) · [Task routing](routing.md#adaptive-saved-tasks)

Use a clean Release checkout on Windows. Set aside any live credentials and custom endpoint
overrides for these checks. Record the commit and the workflow run IDs alongside the decision.

| Area | Evidence required |
| --- | --- |
| Public contracts | Review `git diff v2.105.1 HEAD -- src` for changed signatures, enum values, defaults and serialized fields. The two-argument `WorkRoute` constructor must remain usable. |
| Storage | `ReleaseReadinessTests` opens a real SQLite jobs table with an older JSON payload, recovers an interrupted job, cancels and reopens it. Verify the original limits, charges and completed result. |
| Configuration and failures | Run the solution tests, including `CliTests`, `RunTests`, `DurableRunTests` and `WorkTests`. Cover invalid startup settings, per-turn timeout, cancellation, rejected provider replies, missing usage and interrupted effects. |
| Adaptive recovery | Check both strategy changes in `WorkConstraintTests`. Exercise a rejected answer, untrusted document instruction, pause and resume with the scripted provider in `ReleaseReadinessTests`. No extra reads or report writes should occur. |
| Worker recovery | Run the restart rehearsal and the [guest reboot workflow](../.github/workflows/reboot.yml) at the candidate revision. Verify quota, unchanged files, one catch-up and UTC scheduling. |
| Desktop | Require the [offline workflow](../.github/workflows/verify.yml) performance job, including three starts, 10,000 trace events, scroll revisits and 50 lifecycle cycles. Compare retained memory and timing with the previous artifact when available. |

### 3.0.0 decision

[RC2 met the release criteria](rc2-evaluation.md). The stable version retains the
candidate's source, settings and Single default. Review the [Windows installation
steps](getting-started.md#windows-x64-download) and compatibility notes before upgrading.

### Release candidates

[RC2](rc2.md) adds evidence checks after repair and freezes 12 new document pairs.

[RC1 failed the stable quality gate](rc1-evaluation.md). Single passed 9/12 in each
round. Both checked modes and the offline release checks passed.

[3.0.0-rc.1](release-candidate.md) keeps the agent code from v2.118.1 and freezes
a fresh three-mode evaluation. The tag is a prerelease. Keep the stable decision
separate from the decision to change the default.

### Adaptive evidence on v2.118.0

The [independent run](independent-adaptive.md) met the quality and usage targets for
Adaptive. The Single to checked sequential fallback ran once on live traffic.
Checked parallel to checked sequential recovery still relies on scripted coverage.
The subsequent [RC1 comparison](rc1-evaluation.md) tested all three modes on new inputs.

The public API review against v2.105.1 found additive members, including `WorkRoute.FallbackFrom`,
`AgentTask.ReportPrefix` and `TaskCheckpoint.Marker`. The two-argument `WorkRoute` constructor
remains available. The final review of RC2 also found an additive `RequestedResult.RenderReport`
helper. A failed checkpoint now retains its document name for verification.

### Compatibility notes

The SQLite schema and settings keys remain unchanged. An older route has no `FallbackFrom`,
so the optional field defaults to null. The reader accepts old jobs in place. The calculator
now exposes its operation and the shared field checks are additive. Direct answers that cite
a different measure or skip a requested intermediate result can now fail validation. Keep
the existing profile and database when upgrading. Back up the stopped worker's data before
testing a downgrade. Reading older rows does not establish downgrade compatibility.

### Offline commands

```powershell
dotnet test SimpleAgent.slnx -c Release -m:1
python -m unittest discover -s build -p 'test_*.py'
dotnet run --project build/AutonomousPilot -c Release -- --check-restart obj/restart-candidate
```

Use fresh output directories for each rehearsal. Run all fixture suites from the workflow.
Recorded HTTP exchanges may contain document text and model replies. Keep them private.
Only after the offline checks should a separately budgeted comparison be used for a release
decision. A routing projection does not exercise adaptive fallback.
