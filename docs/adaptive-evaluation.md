# Adaptive routing evaluation

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Routing rules](routing.md#adaptive-saved-tasks) · [Case keys](../build/AutonomousPilot/AdaptiveSuite.cs)

## Protocol for v2.92.0

Freeze the build, fixtures, answer keys, routes and scoring before the first live attempt.
This suite uses twelve new pairs of local TXT, PDF and Excel files. The earlier evaluation
pairs are regression inputs. The record layout and answer format are familiar. The cases
exercise cross-file selection, equality, arithmetic, missing information and conflicting rules.

Each case runs once per strategy in each of two rounds. Rotate the order across cases.
Use gpt-5.4-mini, ten requests per attempt and a transport ceiling of 360 per round. All
attempts count. Do not retry failed attempts outside the original budget. Web and MCP are off.

Before making a request the harness records the router's choice for each case in the round
manifest. The scorer checks this map against the frozen choices and verifies input bytes,
mode order, model, limits and build identity. The projection takes the chosen attempt from
each triple. It does not generate additional calls or count them twice in total usage.
It estimates the effect of selection on these cases. It cannot measure a fourth independent
run, UI overhead or the performance of a different distribution of user requests.

| Predicted strategy | Cases |
| --- | --- |
| Single | ferry, parcel, roast, rehearsal |
| Checked sequential | bottles, shift, curtain, binding |
| Checked parallel | gallery, kiln, labels, exams |

The independent-read hint is omitted from four questions. Four others allow a missing or
ambiguous answer. The equal split lets us exercise each branch.

## Reproduce the checks

Use a fresh output directory for each rehearsal. This check uses a local transport.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/adaptive-check --adaptive
python -m unittest discover -s build -p 'test_*.py'
```

A paid evaluation needs its own request allowance. Use `--live` in place of `--check`
with the same compiled build for both rounds. Keep the raw reports local. Score both rounds
together with the following command.

```powershell
python build/release_evaluation.py --adaptive obj/adaptive-one obj/adaptive-two
```

A strict pass requires a completed answer, the exact result, two ordered records from
successful reads and the expected calculator operations when applicable. For release,
each strategy needs at least 11 of 12 passes per round, no incorrect completed answers
and complete usage. The adaptive projection is descriptive and cannot override a failed
release check. Changing the default also requires the separate quality or latency improvement
over Single specified in the release criteria.
