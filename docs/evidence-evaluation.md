# Two-document evaluation for v2.105.0

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Case keys](../build/AutonomousPilot/EvidenceSuite.cs) · [Scoring code](../build/release_evaluation.py)

## Decision

**Keep Single as the default. Keep checked and adaptive execution opt-in. Defer v3.0.0.**

Checked sequential achieved the highest total with 20 strict passes out of 24. It missed the
11/12 threshold in round one, including two cases that Single passed. No mode met the threshold
in both rounds. Single also returned one incorrect completed answer.

On 16 December 2026 both rounds completed on [v2.105.0](https://github.com/ntulenev/SimpleAgent/tree/v2.105.0).
[Offline verification](https://github.com/ntulenev/SimpleAgent/actions/runs/49774991433) and
[guest reboot recovery](https://github.com/ntulenev/SimpleAgent/actions/runs/49775062218) passed.
The two completed runs used identical agent and runner builds. All 72 attempts in those rounds
counted, including reviews and exceptions. They used **457 model requests** and
**844,980 reported tokens** with complete usage.

An earlier launch stopped at authentication before the first model response. It was retained
separately and excluded from scoring. Counting its one rejected request and two non-inference
access checks gives 460 HTTP requests against a ceiling of 720. No successful attempt was replaced.

| Round | Strategy | Strict passes | Completed | Completed failures | Requests | Tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 9/12 | 9 | 0 | 51 | 220,854 | 9.09 s |
| 1 | Checked sequential | 9/12 | 9 | 0 | 84 | 93,395 | 9.85 s |
| 1 | Checked parallel | 10/12 | 10 | 0 | 91 | 99,220 | 8.89 s |
| 1 | Adaptive projection | 12/12 | 12 | 0 | 72 | 125,274 | 8.81 s |
| 2 | Single | 8/12 | 9 | 1 | 56 | 241,993 | 8.95 s |
| 2 | Checked sequential | 11/12 | 11 | 0 | 86 | 93,076 | 9.63 s |
| 2 | Checked parallel | 7/12 | 7 | 0 | 89 | 96,442 | 7.59 s |
| 2 | Adaptive projection | 6/12 | 7 | 1 | 73 | 133,976 | 8.94 s |

The projection reuses measured attempts and is excluded from totals. Median times include incomplete attempts.

| Both rounds | Strict passes | Requests | Difference from Single | Tokens | Difference from Single |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single | 17/24 | 107 | 0 | 462,847 | 0 |
| Checked sequential | 20/24 | 170 | +63 | 186,471 | -276,376 |
| Checked parallel | 17/24 | 180 | +73 | 195,662 | -267,185 |
| Adaptive projection | 18/24 | 145 | +38 | 259,250 | -203,597 |

### What the runs showed

- All 37 completed checked answers passed. Each used a locally rendered final report. Eleven
  attempts stopped for review. The logs recorded 28 bound operands and no recovered read selections.
  Parallel model requests overlapped in 14 of 24 parallel attempts.
- Checked execution passed all eight two-operation attempts across `cable` and `bulbs`.
  The planner reported no invalid dividends. The [previous evaluation](candidate-evaluation.md)
  used different files, so the scores cannot isolate the effect of the changes.
- In seven checked reviews, a PDF search excerpt repeated the quote found on the current signed
  page. The reader rejected multiple matches even though only one page qualified. This occurred
  on `auction`, `fleece` and `canopy` in round one and `relayteam`, `fleece`, `shipping` and
  `canopy` in round two. Other reviews included an archived page, missing structured findings
  and an exhausted budget.
- Single completed 18 attempts. On `census` in round two, it combined an occupied nest count
  from the coast with a marsh count. The other marsh count was unavailable. The expected result
  was `unknown`. Six other attempts ended in exceptions. No Single answer required a local
  comparison correction in the recorded results.
- The adaptive projection dropped from 12/12 to 6/12. Its first round alone is insufficient
  evidence for changing the default.

### Follow-up in v2.105.1

The patch resolves duplicate PDF hits against a unique complete line on the requested signed
page and checks for a missing measurement in the requested category before accepting a substitute.
[Offline regression tests](../tests/SimpleAgent.Tests/Evaluation/PilotRegressionTests.cs) use the
five affected PDF fixtures and the `census` inputs. These checks cover the specific failure
conditions. No live attempts were repeated on the patch. The scores above remain those of v2.105.0.

### Outcomes by case

A pass requires all strict checks, including any calculations. Review means a task stopped for
human review. Failed marks a completed answer that did not pass. Exceptions count as incomplete.

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| relayteam | InvalidDataException | Pass | Pass | Pass | Pass | Review |
| meal | Pass | Pass | Pass | Pass | Pass | Pass |
| auction | Pass | Pass | Review | Pass | Pass | Review |
| fleece | InvalidDataException | Review | Pass | InvalidDataException | Review | Review |
| pavilion | Pass | Pass | Pass | Pass | Pass | Pass |
| census | Pass | Review | Review | Failed | Pass | Pass |
| cable | Pass | Pass | Pass | Pass | Pass | Pass |
| seminar | Pass | Pass | Pass | Pass | Pass | Pass |
| shipping | Pass | Pass | Pass | InvalidDataException | Pass | Review |
| canopy | Pass | Review | Pass | Pass | Pass | Review |
| bulbs | InvalidDataException | Pass | Pass | Pass | Pass | Pass |
| timetable | Pass | Pass | Pass | InvalidDataException | Pass | Pass |

## Frozen protocol

Use the same v2.105.0 build and `gpt-5.4-mini` for two rounds. Each round visits 12 new file pairs.
For each pair run Single, Checked sequential and Checked parallel once, rotating the starting
mode by case. A transport cap of 10 requests per attempt and 360 per round limits the two rounds
to 720 requests. Include every attempt. Keep the case keys out of model requests.

The pairs cover two name intersections, two equality checks, two conflicts, two missing values
and four calculations, including two chains. Each input is a text file, workbook or two-page PDF.
Earlier release pairs are regression data. New pairs follow the same record format and cannot
measure general performance on unstructured documents.

| Route chosen before any reads | Cases |
| --- | --- |
| Single | auction, census, shipping, timetable |
| Checked sequential | meal, pavilion, seminar, bulbs |
| Checked parallel | relayteam, fleece, cable, canopy |

The projection reuses these preselected attempts. It adds zero requests and cannot qualify a
failed mode for release. Each mode must pass at least 11 of 12 cases in each round with complete
token usage. A completed answer that fails any check blocks release. Scoring checks the result,
both exact records in order, successful reads and any required calculator operations.
Reviews and exceptions count as incomplete. The default has separate quality and latency criteria.

## Reproduce

The rehearsal uses an offline transport. Choose a new output directory.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/evidence-check --evidence
python -m unittest discover -s build -p 'test_*.py'
```

Live runs require a separate budget. Replace `--check` with `--live` and use separate directories
on the same compiled build. Keep raw records local. Score both rounds together.

```powershell
python build/release_evaluation.py --evidence obj/evidence-one obj/evidence-two
```
