# Independent Adaptive evaluation

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Task keys](../build/AutonomousPilot/IndependentSuite.cs) · [Scoring code](../build/routed_evaluation.py)

## Decision

**Adaptive passed all 24 attempts** on 16 December 2026. Both rounds used the same
[v2.118.0 build](https://github.com/ntulenev/SimpleAgent/tree/v2.118.0) and the protocol
below. Adaptive met the independent quality threshold for this paired-document format.
The agent code was unchanged from v2.117.1. These twelve pairs now belong to the regression set.

Keep Single as the default. Adaptive selected a strategy once per task. The run did not
exercise every strategy on every task, so it leaves the [per-mode release criteria](evaluation.md#proposed-v300-release-criteria)
and the comparison against Single open.

## Live results

| Round | Strict passes | Calculator tasks | Requests | Most per task | Tokens | Median time |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 12/12 | 4/4 | 66 | 8 | 116,773 | 9.09 s |
| 2 | 12/12 | 4/4 | 69 | 9 | 133,731 | 8.35 s |

Both rounds together used **135 of 240 allowed HTTP requests** and **250,504 tokens**.
Usage was complete. All 48 citations matched the expected records in the named files.
The PDF citations came from current signed pages. The eight arithmetic attempts used
all 12 required operations in order. There were no incomplete or incorrect final answers.

| Initial route | Strict passes | Requests | Tokens | Strategy changes |
| --- | ---: | ---: | ---: | ---: |
| Single | 8/8 | 25 | 112,701 | 1 |
| Checked sequential | 8/8 | 54 | 57,771 | 0 |
| Checked parallel | 8/8 | 56 | 80,032 | 0 |

All initial routes matched the frozen choices. Costs include recovery under the starting
route. Requests overlapped on five of the eight checked parallel attempts. Each route
received a different subset of tasks, so the costs cannot establish a relative speedup.

### What needed recovery

- In round one, `exhibit` asked which artist two catalogues credited for the same print.
  The entries disagreed. The model twice put `Result: ambiguous` in the field reserved
  for the value alone. Direct validation failed. The engine switched to checked sequential,
  reused the signed PDF and workbook records and rendered the correct conflict answer
  locally. The entire attempt used four requests. Round two finished directly in Single.
- In both rounds, the first `rental` plan stopped after the two file reads and omitted
  the calculation and answer steps. The `answer_position` check prompted one repair each
  time. The calculator verified 39 kayaks at 195 cents each, for 7,605 cents. Both
  attempts took seven requests.

The two original recordings replayed offline with identical requests, saved observations,
usage, decisions and scores. Elapsed time and request overlap are live measurements.
The [offline workflow](https://github.com/ntulenev/SimpleAgent/actions/runs/49814949827)
and [guest reboot rehearsal](https://github.com/ntulenev/SimpleAgent/actions/runs/49816099444)
both passed on the evaluated build. Raw traces stay local.

## Protocol frozen in v2.118.0

Run two rounds on the same release build with `gpt-5.4-mini`. Each attempt starts with a
fresh task store and the original question and files. The engine selects the route with
`Adaptive = true` and may fall back within the same request allowance. All 24 files are new
to the benchmark. The set contains nine PDFs with superseded and current signed pages,
nine Excel workbooks and six text files. It retains the labelled three-line answer format
from the [previous regression](routed-evaluation.md).

| Expected initial route | Cases in each round | Decisions |
| --- | --- | --- |
| Single | lanes, honey, weaving, exhibit | Resolve conflicts, missing data and a comparison where both values are present |
| Checked sequential | bakery, booklets, mentors, hourglass | Subtraction, chained arithmetic, a roster intersection and a comparison |
| Checked parallel | dye, benches, rental, bulksale | A comparison, a roster intersection, multiplication and chained arithmetic |

Interleave the three routes in the fixed [case order](../build/AutonomousPilot/IndependentSuite.cs).
Freeze the case keys and initial routes before collecting answers. Record the actual initial and
final strategies for every task. A strategy change must be a reported fallback to checked sequential.
Include every attempt, including failures and requests for review. Each task allows ten HTTP requests
including planning, retries and recovery. Each round permits at most 120 and the pair permits 240.

A strict pass requires completion, the expected answer and both exact source records in order.
The four numeric tasks also require matching calculator calls, including both operations in the
correct order for `booklets` and `bulksale`. The set passes if **each round** has at least 11
strict passes, complete usage data and zero completed answers failing any required check.
Measure median latency over all attempts in a round. Report usage, failures and fallbacks.

This measures Adaptive on new documents under a familiar format. The three groups have different
tasks. A default change requires a separate matched comparison with Single. Once used, the files
become regression inputs.

## Reproduce the checks

```powershell
dotnet build build/AutonomousPilot -c Release
dotnet run --project build/AutonomousPilot -c Release --no-build -- --check obj/independent-check --independent
python build/routed_evaluation.py --check-independent obj/independent-check
```

The next two commands use the paid API. Use a new directory per round, with a separate approved
budget. Keep the recordings private. [Resume instructions](evaluation.md#resume-a-recorded-round)
apply to interrupted rounds.

```powershell
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/independent-one --independent
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/independent-two --independent
```

Score and replay locally with the original build.

```powershell
python build/routed_evaluation.py --independent obj/independent-one obj/independent-two
dotnet run --project build/AutonomousPilot -c Release --no-build -- --replay obj/replay-one --independent obj/independent-one
dotnet run --project build/AutonomousPilot -c Release --no-build -- --replay obj/replay-two --independent obj/independent-two
```
