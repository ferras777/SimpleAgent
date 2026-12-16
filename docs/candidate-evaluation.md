# Two-document evaluation for v2.99.0

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Case keys](../build/AutonomousPilot/CandidateSuite.cs) · [Scoring code](../build/release_evaluation.py)

## Decision

**Keep Single as the default. Keep checked and adaptive execution opt-in. Defer v3.0.0.**

On 16 December 2026 both rounds completed on [v2.99.0](https://github.com/ntulenev/SimpleAgent/tree/v2.99.0).
The two runs used the same agent and runner builds. All 72 attempts count, including errors and reviews.
The transport recorded **430 of 720 requests** and **895,007 tokens** with complete usage.
Token counts alone do not determine the invoice amount.
[Offline verification](https://github.com/ntulenev/SimpleAgent/actions/runs/49765664830) and
[guest reboot recovery](https://github.com/ntulenev/SimpleAgent/actions/runs/49765941587) passed on the candidate.

| Round | Strategy | Strict passes | Completed | Completed failures | Requests | Tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 8/12 | 9 | 1 | 52 | 223,966 | 7.89 s |
| 1 | Checked sequential | 8/12 | 8 | 0 | 79 | 96,646 | 11.06 s |
| 1 | Checked parallel | 8/12 | 8 | 0 | 80 | 105,503 | 8.48 s |
| 1 | Adaptive projection | 7/12 | 7 | 0 | 69 | 148,930 | 9.27 s |
| 2 | Single | 9/12 | 9 | 0 | 58 | 251,083 | 9.47 s |
| 2 | Checked sequential | 8/12 | 8 | 0 | 82 | 101,775 | 10.58 s |
| 2 | Checked parallel | 8/12 | 8 | 0 | 79 | 116,034 | 9.85 s |
| 2 | Adaptive projection | 9/12 | 9 | 0 | 76 | 163,119 | 11.05 s |

The projection reuses measured attempts and is excluded from totals. Median times include incomplete attempts.

| Both rounds | Strict passes | Requests | Difference from Single | Tokens | Difference from Single |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single | 17/24 | 110 | 0 | 475,049 | 0 |
| Checked sequential | 16/24 | 161 | +51 | 198,421 | -276,628 |
| Checked parallel | 16/24 | 159 | +49 | 221,537 | -253,512 |
| Adaptive projection | 16/24 | 145 | +35 | 312,049 | -163,000 |

### What happened

The host rendered 30 of 48 checked attempts locally. Of those, 30 passed all checks.
The checked modes bound 17 operands and recorded no recovered reads.
Parallel model requests overlapped in 8 of the 24 parallel attempts.
These are different file pairs from the [previous evaluation](adaptive-evaluation.md).
The difference in scores cannot isolate the effect of the implementation changes.

- Single rejected six attempts during source-line verification. On `tunnel` in round one, it
  returned `yes` while quoting `clay` and `stone` correctly. The [result check](../src/SimpleAgent.Models/Tools/RequestedResult.cs)
  accepts a yes/no choice without testing equality. The next regression should compare the two
  verified values for explicit equality questions, with missing values handled separately.
- Checked execution completed 32 attempts, all correct. Fourteen needed review and two failed
  during planning. Locally rendered answers accounted for 30 of those 32 successes. This is a
  selected subset of tasks with enough evidence to render locally. No read recovery was observed,
  so this run provides no live evidence of its benefit.
- The two multi-step calculations (`rope` and `mosaic`) passed in only one of eight checked
  attempts. Seven attempts triggered at least one `formula_dividend` rejection. Test construction
  of the intermediate result reference by the host before asking the planner for another plan.
- In both parallel attempts on `signal`, the plan asked the settings workbook for the required
  signal. That value was in the other document. Test discovery of available fields before assigning
  a condition to a specific reader. Preserve genuine conflicts for review.
- Both checked modes lost some cases Single passed in each round. Neither met the default-change
  criteria. The preselected projection lost three Single passes in round one. The new pairs are
  now regression inputs. A future release decision needs fresh cases.

### Outcomes by case

A pass includes all required calculations. Review means the task stopped for human review.
Failed means a completed answer did not meet the strict criteria. Exception names identify
attempts that ended without a published result.

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| orchard | InvalidDataException | Pass | Pass | Pass | Review | Pass |
| gloves | Pass | Review | Pass | Pass | Pass | Pass |
| tram | InvalidDataException | Pass | Pass | Pass | Pass | Pass |
| pottery | Pass | Pass | Pass | Pass | Pass | Pass |
| signal | Pass | Pass | Review | Pass | Pass | Review |
| wetland | InvalidDataException | Pass | Pass | InvalidDataException | Review | Review |
| rope | Pass | Review | InvalidDataException | InvalidDataException | Review | Review |
| recital | Pass | Pass | Review | Pass | Pass | Review |
| tapestry | Pass | Pass | Pass | Pass | Pass | Pass |
| tunnel | Failed | Review | Pass | Pass | Pass | Pass |
| mosaic | Pass | InvalidDataException | Review | InvalidDataException | Review | Pass |
| costume | Pass | Pass | Pass | Pass | Pass | Pass |

## Frozen protocol

Use the same v2.99.0 build and `gpt-5.4-mini` for two rounds. Each round visits 12 new file pairs.
For each pair run Single, Checked sequential and Checked parallel once, rotating the starting
mode by case. A transport cap of 10 requests per attempt and 360 per round limits the two rounds
to 720 requests. Include every attempt. Keep the case keys out of model requests.

The pairs cover two name intersections, two equality checks, two conflicts, two missing values
and four calculations, including two chains. Each input is a text file, workbook or two-page PDF.
Earlier release pairs are regression data. New pairs follow the same record format and cannot
measure general performance on unstructured documents.

| Route chosen before any reads | Cases |
| --- | --- |
| Single | tram, wetland, tapestry, costume |
| Checked sequential | gloves, signal, recital, mosaic |
| Checked parallel | orchard, pottery, rope, tunnel |

The projection reuses these preselected attempts. It adds zero requests and cannot qualify a
failed mode for release. Each mode must pass at least 11 of 12 cases in each round with complete
token usage. A completed answer that fails any check blocks release. Scoring checks the result,
both exact records in order, successful reads and any required calculator operations.
Reviews and exceptions count as incomplete. The default has separate quality and latency criteria.

## Reproduce

The rehearsal uses an offline transport. Choose a new output directory.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/candidate-check --candidate
python -m unittest discover -s build -p 'test_*.py'
```

Live runs require a separate budget. Replace `--check` with `--live` and use separate directories
on the same compiled build. Keep raw records local. Score both rounds together.

```powershell
python build/release_evaluation.py --candidate obj/candidate-one obj/candidate-two
```
