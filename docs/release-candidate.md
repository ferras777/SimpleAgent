# SimpleAgent and SealBot 3.0.0-rc.1

[Release checks](release-readiness.md) · [Task routing](routing.md) · [Getting started](getting-started.md)

**[RC1 results](rc1-evaluation.md)** · Both checked modes passed 24/24.
Single passed 18/24. RC1 remains a prerelease.

This prerelease freezes the existing agent behavior from v2.118.1 for validation.
Single remains the default in the CLI and SealBot. For saved two-document tasks,
`task start --adaptive` can choose a direct session, checked sequential reads or
checked parallel reads. These are separate from the chat modes Auto, Workflow and Team.

## Try the candidate on Windows

Use a fresh checkout of `v3.0.0-rc.1` with the .NET 10 SDK, PowerShell 7 and Python 3.12.
The demo and replay use recorded responses. Use the [provider guide](providers.md)
to set up live questions.

```powershell
dotnet build SimpleAgent.slnx -c Release
dotnet run --project src/SimpleAgent -c Release --no-build -- demo --plain
dotnet run --project src/SimpleAgent -c Release --no-build -- replay examples/ecb-trip/run.jsonl --plain
dotnet run --project src/SealBot -c Release --no-build
```

To package the verified outputs on Windows x64, run `./build/verify-publish.ps1 -Package`
in PowerShell 7 after the Release build. The script prints a new directory containing two
ZIP files and `SHA256SUMS.txt`. Compare the output of `Get-FileHash *.zip -Algorithm SHA256`
with that file. Extract each archive into its own folder, including `.playwright`.
The CLI requires the .NET 10 runtime. SealBot requires the Windows Desktop Runtime 10.
Run `.\SimpleAgent.exe demo --plain` or open `SealBot.exe` in its extracted directory.

### Upgrade and rollback

There is no change to the SQLite schema, settings keys or the two-argument `WorkRoute`
constructor. Retain the current profile. Before testing with existing jobs, stop the worker
and back up the profile and job store together. Keep the old binaries separate. To roll
back, stop the candidate and restore the matching backup and binaries. Compatibility
with a newer job written by the candidate has not been established for older readers.

Review the [compatibility notes](release-readiness.md#compatibility-notes) if upgrading
from an earlier 2.x build. New checks in the 2.x series can reject unsupported citations
or calculations. A direct three-line report separates the result and both citations before
the host validates them. A saved task can record a strategy change in `FallbackFrom`.

## Frozen comparison

The [earlier Adaptive evaluation](independent-adaptive.md) tested only the route selected
for each task. This comparison uses 12 new pairs of files across all three strategies.
The 24 files include ten signed PDFs with superseded pages, eight Excel workbooks and
six text files. See the [case definitions](../build/AutonomousPilot/ReleaseCandidateSuite.cs)
and [scorer](../build/release_evaluation.py). Do not use answers from previous rounds as input.

| Decision | Cases |
| --- | --- |
| Equality or difference | facade, residence, pipework |
| Conflicting or missing evidence | classes, potatoes, harbour |
| Match one name across two rosters | soloists, instructors |
| Arithmetic with one operation | seeds, ceramics |
| Arithmetic with two ordered operations | garland, envelopes |

Each round rotates the order of Single, checked sequential and checked parallel across
cases. Each attempt has its own store, both original documents and up to ten HTTP requests
with `gpt-5.4-mini`. Planning, repair and retries count. Two rounds allow up to 720 sends.
The Adaptive projection reuses recorded outcomes and cannot measure recovery.

Apply the [published release criteria](evaluation.md#proposed-v300-release-criteria).
Each mode must pass at least 11 of 12 tasks in **each** round, with complete usage and
no completed answer failing a required check. Strict scoring requires the expected
answer, both records in order from the correct sources and any required calculator
operations. Count every attempt, including failures and requests for review. A change
to the default must separately meet the paired quality and latency criteria.

### Rehearse offline

```powershell
dotnet build build/AutonomousPilot -c Release
dotnet run --project build/AutonomousPilot -c Release --no-build -- --check obj/rc-check --rc
python build/release_evaluation.py --check-rc obj/rc-check
```

### Collect and score two rounds

The first two commands below send paid requests. Use only with a separately approved budget.
Use fresh directories and keep raw recordings private. [Resume](evaluation.md#resume-a-recorded-round)
an interrupted round with its original build. Scoring and replay run offline.

```powershell
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/rc-one --rc
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/rc-two --rc
python build/release_evaluation.py --rc obj/rc-one obj/rc-two
dotnet run --project build/AutonomousPilot -c Release --no-build -- --replay obj/rc-replay-one --rc obj/rc-one
dotnet run --project build/AutonomousPilot -c Release --no-build -- --replay obj/rc-replay-two --rc obj/rc-two
```
