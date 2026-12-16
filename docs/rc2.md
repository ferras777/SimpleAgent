# SimpleAgent and SealBot 3.0.0-rc.2

[Getting started](getting-started.md) · [Release checks](release-readiness.md) · [RC1](release-candidate.md)

[RC2 results](rc2-evaluation.md) · All three strategies met the release criteria.

Single remains the default. For installation, packaging and rollback, follow the
[Windows instructions](release-candidate.md#try-the-candidate-on-windows) using `v3.0.0-rc.2`.

## What changed

Single applies the same checks to the first report and to a repaired draft. When the two
citations belong unambiguously to the opposite files, the agent can restore their order.
It can also remove one redundant result label. An incomplete report or a calculation
without the required calculator calls still fails. Checked tasks and restored reports
use the same result formatting.

A guessed search term may be absent from a PDF. A later unfiltered read of that same
document can resolve the miss if the exact records on the current signed page support
the answer. A different file cannot clear the miss. An explicit literal requirement
still applies.

## Offline regression

Reassessing the [RC1 recordings](rc1-evaluation.md) with `--rescore` retained all 66
previous passes and recovered five failures. The rounds scored 35/36 and 36/36.
Single recovered both pipework attempts, soloists in round one, and seeds and potatoes
in round two. The first envelopes attempt still lacked the required calculator trail
and contained shifted fields. No live requests were made for this regression.

## Independent comparison

The [12 new cases](../build/AutonomousPilot/SecondCandidateSuite.cs) use ten PDFs,
eight workbooks and six text files. The [scorer](../build/release_evaluation.py)
checks the expected answer, exact ordered evidence and required calculator operations.

| Decision | Cases |
| --- | --- |
| Equality or difference | stage, shelving, tracks |
| Conflict or missing count | lodging, journal, tulips |
| Match one person across lists | interpreters, climbing |
| One operation | library, coasters |
| Two ordered operations | fencing, marbles |

Each strategy gets the same documents in a separate store. Rotate Single, checked
sequential and checked parallel across cases. Use `gpt-5.4-mini` with ten HTTP requests
per attempt including planning, repairs and retries. Two rounds allow 720 sends in total.

Apply the [published criteria](evaluation.md#proposed-v300-release-criteria).
Each mode must pass 11/12 or better in **both** rounds with complete usage and zero
incorrect completed reports. Include reviews and failures in the denominator.
Changing the default requires a separate decision.

### Rehearse offline

```powershell
dotnet build build/AutonomousPilot -c Release
dotnet run --project build/AutonomousPilot -c Release --no-build -- --check obj/rc2-check --rc2
python build/release_evaluation.py --check-rc2 obj/rc2-check
```

### Collect and score two rounds

The first two commands below send paid requests. Use only with a separately approved budget.
Use fresh directories and keep raw recordings private. [Resume](evaluation.md#resume-a-recorded-round)
an interrupted round with its original build. Scoring and replay run offline.

```powershell
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/rc2-one --rc2
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/rc2-two --rc2
python build/release_evaluation.py --rc2 obj/rc2-one obj/rc2-two
dotnet run --project build/AutonomousPilot -c Release --no-build -- --replay obj/rc2-replay-one --rc2 obj/rc2-one
dotnet run --project build/AutonomousPilot -c Release --no-build -- --replay obj/rc2-replay-two --rc2 obj/rc2-two
```
