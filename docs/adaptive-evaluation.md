# Adaptive routing evaluation

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Routing rules](routing.md#adaptive-saved-tasks) · [Case keys](../build/AutonomousPilot/AdaptiveSuite.cs)

## Decision on v2.92.0

**Keep Single as the default. Keep adaptive saved tasks opt-in. Defer v3.0.0.**

On 16 December 2026 both rounds completed on the frozen [v2.92.0 build](https://github.com/ntulenev/SimpleAgent/tree/v2.92.0).
Across 72 attempts the transport counted **460 of 720 requests** and
the logs account for **at least 1,033,593 tokens**. No attempts were replaced.
Every completed answer met the strict checks, but too many attempts ended without an answer.
Two final requests lacked token usage. Both issues prevented release.

| Round | Strategy | Strict passes | Completed | Completed failures | Requests | Tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 11/12 | 11 | 0 | 45 | 188,964 | 7.04 s |
| 1 | Checked sequential | 10/12 | 10 | 0 | 94 | 167,791 | 11.88 s |
| 1 | Checked parallel | 7/12 | 7 | 0 | 93 | 161,978 | 11.42 s |
| 2 | Single | 8/12 | 8 | 0 | 45 | 184,159 | 7.40 s |
| 2 | Checked sequential | 7/12 | 7 | 0 | 92 | ≥171,441 | 12.90 s |
| 2 | Checked parallel | 6/12 | 6 | 0 | 91 | ≥159,260 | 11.61 s |

The median includes reviews and exceptions. Parallel execution actually overlapped model
requests in 11 of 24 attempts. These are new file pairs, so the scores cannot isolate
the effect of the changes since the [previous evaluation](release-evaluation.md).

### Preselected routes

The projection uses only the attempts selected before each round. It is included for
comparison and adds no billable requests. Differences below are relative to Single over
both rounds. Token counts alone do not establish the invoice amount.

| Strategy | Strict passes | Requests | Request difference | Tokens | Token difference |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single | 19/24 | 90 | 0 | 373,123 | 0 |
| Checked sequential | 17/24 | 186 | +96 | ≥339,232 | Incomplete usage |
| Checked parallel | 13/24 | 184 | +94 | ≥321,238 | Incomplete usage |
| Adaptive projection | 18/24 | 152 | +62 | ≥330,268 | Incomplete usage |

Round 1 projected 10/12 passes with a median of 10.60 s. Round 2 projected 8/12 passes with a median of 10.78 s.

### Outcomes by case

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| gallery | Pass | Pass | Review | Pass | Review | Review |
| bottles | source_lines | Pass | Review | Pass | Pass | Pass |
| ferry | Pass | Review | Pass | Pass | Pass | Pass |
| kiln | Pass | Pass | Pass | Pass | Review | Review |
| shift | Pass | Pass | Pass | source_lines | Pass | Review |
| parcel | Pass | Pass | Review | Pass | Pass | Pass |
| labels | Pass | Review | Review | Pass | Review | Pass |
| curtain | Pass | Pass | Pass | source_lines | InvalidDataException | Review |
| roast | Pass | Pass | Pass | source_lines | Pass | InvalidDataException |
| exams | Pass | Pass | Pass | calculation | Review | Pass |
| binding | Pass | Pass | Review | Pass | Pass | Pass |
| rehearsal | Pass | Pass | Pass | Pass | Pass | Review |

Review means the host withheld the answer. A source_lines error means that Single
could not verify the required record lines. A calculation error means the calculator check
failed. In round two the final requests for curtain (sequential, request 8) and roast
(parallel, request 7) failed with InvalidDataException. Both timelines lack the final
token count. The ≥ figures include the earlier recorded requests in those attempts.
All these outcomes count as incomplete.

### Findings

- Single used 90 requests. The projected mix used 152 and missed four attempts where
  Single passed (gallery twice, labels and kiln). It recovered three attempts that
  Single missed (bottles, shift and exams). Its median time was higher in both rounds.
  Keep the new control optional.
- Some checked runs obtained the right records and still stopped on formatting.
  For example, the first parallel bottles attempt computed 1125 but returned the
  result and two records on one line. The first sequential ferry attempt omitted the result label.
- In both sequential labels attempts the lookup could not satisfy the planned operand.
  The first returned a compact sheet before the requested standard sheet.
  A follow-up should bind operands to verified records and render the requested lines
  directly from saved facts when all required fields are unambiguous.
- These twelve cases now have observed outcomes. Use fresh pairs for any future independent
  release evaluation.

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
