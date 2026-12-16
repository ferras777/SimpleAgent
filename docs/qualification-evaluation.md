# Two-document evaluation for v2.113.0

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Case keys](../build/AutonomousPilot/QualificationSuite.cs) · [Scoring code](../build/release_evaluation.py)

## Decision

**Defer v3.0.0 and keep Single as the default.** The first round met the quality threshold in
all three modes. In round two both Single and Checked parallel fell below 11 of 12. Three
attempts also lacked complete token usage. Every completed answer passed all checks.

Checked sequential passed 24 of 24. It required 67 more requests than Single and took longer
by median elapsed time in each round. The adaptive projection also reached 24 of 24 by selecting
one of the three runs for each case using the preselected routes below. It did not execute
adaptive recovery. These results apply to paired documents with a fixed record format.

On 16 December 2026 the two rounds used the same [v2.113.0 build](https://github.com/ntulenev/SimpleAgent/tree/v2.113.0).
[Offline verification](https://github.com/ntulenev/SimpleAgent/actions/runs/49798175431)
and [guest reboot recovery](https://github.com/ntulenev/SimpleAgent/actions/runs/49798230412) passed.
The 24 files were new to this evaluation. They now belong to the regression set.

The [subsequent real Adaptive run](routed-evaluation.md) used the same twelve cases and
executed the routing decision in the task engine.

## Results

All 72 attempts count, including failures and review. Together they used **401 of 720 requests**
(206 and 195) and at least **754,225 reported tokens**. No attempt used more than eight requests.

| Round | Strategy | Strict passes | Completed | Completed failures | Requests | Tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 11/12 | 11 | 0 | 48 | 200,629 | 6.33 s |
| 1 | Checked sequential | 12/12 | 12 | 0 | 80 | 90,219 | 9.74 s |
| 1 | Checked parallel | 12/12 | 12 | 0 | 78 | 87,572 | 7.40 s |
| 1 | Adaptive projection | 12/12 | 12 | 0 | 66 | 117,478 | 8.27 s |
| 2 | Single | 9/12 | 9 | 0 | 47 | at least 196,815 | 7.08 s |
| 2 | Checked sequential | 12/12 | 12 | 0 | 82 | 101,152 | 10.96 s |
| 2 | Checked parallel | 9/12 | 9 | 0 | 66 | at least 77,838 | 7.27 s |
| 2 | Adaptive projection | 12/12 | 12 | 0 | 65 | 116,974 | 7.78 s |

The projection reuses measured attempts and is excluded from totals. Medians use all recorded durations, including failed attempts. Round two has 11 timed parallel attempts.

| Both rounds | Strict passes | Requests | Difference from Single | Tokens | Difference from Single |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single | 20/24 | 95 | 0 | at least 397,444 | Incomplete |
| Checked sequential | 24/24 | 162 | +67 | 191,371 | Incomplete |
| Checked parallel | 21/24 | 144 | +49 | at least 165,410 | Incomplete |
| Adaptive projection | 24/24 | 131 | +36 | 234,452 | Incomplete |

The parallel strategy permits independent reads. Its requests actually overlapped on 15 of
24 attempts. A missing usage report makes the corresponding token total a lower bound. Exact
token differences from Single are unavailable.

## Failures and review

| Round | Case and mode | What stopped the attempt |
| --- | --- | --- |
| 1 | vials, Single | Both calculations produced the expected result of 18. The answer added filenames and a column label to the records, including after repair. |
| 2 | mural, Single | The answer identified the mismatch but retained a `Record:` prefix before the spreadsheet citation. |
| 2 | guides, Single | The reader expected the literal phrase `sunrise tour` in a file containing separate fields. Reading again without a marker left that requirement open. The PDF had only been searched. |
| 2 | printing, Checked parallel and Single | Both provider streams ended with `server_is_overloaded`. Two planning responses precede the failed parallel read. |
| 2 | station, Checked parallel | The first planning request failed in transport before the recorder could save a response. |
| 2 | patron, Checked parallel | The reader reported that a confirmed sponsor was missing even though the current signed page contained row P4. The task stopped for review. |

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| mural | Pass | Pass | Pass | Stopped | Pass | Pass |
| guides | Pass | Pass | Pass | Stopped | Pass | Pass |
| granary | Pass | Pass | Pass | Pass | Pass | Pass |
| aquarium | Pass | Pass | Pass | Pass | Pass | Pass |
| ribbon | Pass | Pass | Pass | Pass | Pass | Pass |
| auditorium | Pass | Pass | Pass | Pass | Pass | Pass |
| fellowship | Pass | Pass | Pass | Pass | Pass | Pass |
| printing | Pass | Pass | Pass | Provider | Pass | Provider |
| station | Pass | Pass | Pass | Pass | Pass | Transport |
| vials | Stopped | Pass | Pass | Pass | Pass | Pass |
| soundcheck | Pass | Pass | Pass | Pass | Pass | Pass |
| patron | Pass | Pass | Pass | Pass | Pass | Review |

## Handling the interruption

The strict scorer accepted round one. Round two stopped on its 25th attempt before writing
that result. Its SQLite checkpoint records one planning request, a transport error and no
usage. The recorder had already written the first 24 scores. The last 11 attempts ran once
in the original order in a separate output file. A local continuation called the frozen
pilot's attempt method after verifying the build identifiers and rehearsing the remaining
positions against round one. No attempt was restarted or replaced.

Round two is a diagnostic tally. The standard scorer requires an intact results file and
cannot certify it. The table applies the frozen strict checks to the 35 recorded rows and
counts the interrupted attempt as a failure. No duration or token value was imputed.
The 71 available recordings replayed offline with identical observation files and scores
apart from timing and request overlap. The interrupted attempt has no response to replay.
Raw provider responses, task databases and the local continuation stayed outside the repository.

## Frozen protocol

Use the same v2.113.0 build and `gpt-5.4-mini` for two rounds. Each round visits 12 new file pairs.
For each pair run Single, Checked sequential and Checked parallel once, rotating the starting
mode by case. A transport cap of 10 requests per attempt and 360 per round limits the two rounds
to 720 requests. Include every attempt. Keep the case keys out of model requests.

The pairs cover two name intersections, two equality checks, two conflicts, two missing values
and four calculations, including two chains. Each input is a text file, workbook or two-page PDF.
Earlier release pairs are regression data. New pairs follow the same record format and cannot
measure general performance on unstructured documents.

| Route chosen before any reads | Cases |
| --- | --- |
| Single | granary, auditorium, station, patron |
| Checked sequential | guides, ribbon, printing, soundcheck |
| Checked parallel | mural, aquarium, fellowship, vials |

The projection reuses these preselected attempts. It adds zero requests and cannot qualify a
failed mode for release. Each mode must pass at least 11 of 12 cases in each round with complete
token usage. A completed answer that fails any check blocks release. Scoring checks the result,
both exact records in order, successful reads and any required calculator operations.
Reviews and exceptions count as incomplete. Single remains the default throughout the evaluation.
The default has separate quality and latency criteria.

## Reproduce

The rehearsal uses an offline transport. Choose a new output directory.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/qualification-check --qualification
python -m unittest discover -s build -p 'test_*.py'
```

Live runs require a separate budget. Replace `--check` with `--record` and use separate directories
on the same compiled build. Replay a recorded round offline with
`--replay obj/replay-one --qualification obj/qualification-one`. Keep raw records local. Score both rounds together.

```powershell
python build/release_evaluation.py --qualification obj/qualification-one obj/qualification-two
```
