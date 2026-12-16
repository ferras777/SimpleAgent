# Independent Adaptive evaluation

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Task keys](../build/AutonomousPilot/IndependentSuite.cs) · [Scoring code](../build/routed_evaluation.py)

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
