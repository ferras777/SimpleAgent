# Two-document evaluation for v2.111.0

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Case keys](../build/AutonomousPilot/StabilitySuite.cs) · [Scoring code](../build/release_evaluation.py)

## Decision

**Defer v3.0.0. Keep Single as the default.** Each checked strategy passed all 24 attempts.
Single passed 10 of 12 in round one, below the required 11, and 11 of 12 in round two.
Every completed answer passed all checks. Three Single attempts stopped at validation.

On 16 December 2026 both rounds used the same [v2.111.0 build](https://github.com/ntulenev/SimpleAgent/tree/v2.111.0)
and the same 24 files. All 72 attempts counted. The model handled **410 requests out of 720**
(203 and 207) and reported **722,305 tokens** with no gaps. The largest attempt used nine requests.
[Guest reboot recovery](https://github.com/ntulenev/SimpleAgent/actions/runs/49784601496) passed.
The first [offline CI run](https://github.com/ntulenev/SimpleAgent/actions/runs/49784541911)
timed out during Chromium and local MCP startup. A rerun passed on the same commit.
The follow-up patch isolates those tests from other collections without increasing their deadlines.

## Results

| Round | Strategy | Strict passes | Completed | Completed failures | Requests | Tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 10/12 | 10 | 0 | 43 | 177,762 | 6.58 s |
| 1 | Checked sequential | 12/12 | 12 | 0 | 80 | 86,803 | 9.51 s |
| 1 | Checked parallel | 12/12 | 12 | 0 | 80 | 87,070 | 7.12 s |
| 1 | Adaptive projection | 11/12 | 11 | 0 | 67 | 114,523 | 7.72 s |
| 2 | Single | 11/12 | 11 | 0 | 47 | 195,874 | 7.17 s |
| 2 | Checked sequential | 12/12 | 12 | 0 | 82 | 89,446 | 10.11 s |
| 2 | Checked parallel | 12/12 | 12 | 0 | 78 | 85,350 | 8.39 s |
| 2 | Adaptive projection | 11/12 | 11 | 0 | 68 | 120,532 | 8.47 s |

The projection reuses measured attempts and is excluded from totals. Median times include incomplete attempts.

| Both rounds | Strict passes | Requests | Difference from Single | Tokens | Difference from Single |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single | 21/24 | 90 | 0 | 373,636 | 0 |
| Checked sequential | 24/24 | 162 | +72 | 176,249 | -197,387 |
| Checked parallel | 24/24 | 158 | +68 | 172,420 | -201,216 |
| Adaptive projection | 22/24 | 135 | +45 | 235,055 | -138,581 |

Both checked modes retained every Single pass. Checked parallel used about 54% fewer tokens
than Single, at the cost of 68 extra requests. It was faster than sequential in each round,
but slower than Single by median elapsed time. Only 13 of 24 parallel attempts had overlapping
HTTP requests. The host rendered all 48 checked answers from verified facts. These results
apply to this narrow record format and do not establish an advantage on general chat.

The adaptive projection selects one of the measured attempts per case, before reading files.
It does not run the adaptive fallback. None of its scores replace a fixed mode's score.

## Where Single stopped

| Round | Case | Observed rejection |
| --- | --- | --- |
| 1 | workshop | The model appended the source row to the correct name in the first field, even after repair. |
| 1 | curator | Both PDF citations omitted the record codes, including after reading the current signed pages. |
| 2 | locker | The spreadsheet quote included a cell address, then repeated the record after repair. |

All three drafts had the intended conclusion. The validator rejected the output format or
the incomplete citation. The same three cases passed in the other round. Each now belongs
in regression tests. A prospective fix should reconstruct formatting only from an unambiguous
complete observation and still reject conflicting values or missing page verification.

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| stewards | Pass | Pass | Pass | Pass | Pass | Pass |
| costumes | Pass | Pass | Pass | Pass | Pass | Pass |
| berth | Pass | Pass | Pass | Pass | Pass | Pass |
| postage | Pass | Pass | Pass | Pass | Pass | Pass |
| lantern | Pass | Pass | Pass | Pass | Pass | Pass |
| reserves | Pass | Pass | Pass | Pass | Pass | Pass |
| canvas | Pass | Pass | Pass | Pass | Pass | Pass |
| workshop | Rejected | Pass | Pass | Pass | Pass | Pass |
| locker | Pass | Pass | Pass | Rejected | Pass | Pass |
| edition | Pass | Pass | Pass | Pass | Pass | Pass |
| tiles | Pass | Pass | Pass | Pass | Pass | Pass |
| curator | Rejected | Pass | Pass | Pass | Pass | Pass |

## Offline verification of the traces

The initial strict replay stopped during the parallel costumes case when a branch reached
a later request early. The v2.111.1 replay transport waits for preceding frames in parallel
mode while requiring exact request digests. Both rounds then replayed offline. All 410 frames
were consumed and all 72 observation files matched byte for byte. Scored rows matched after
excluding elapsed time and HTTP overlap. No paid attempt was retried or replaced. The raw
captures stay local. The change to offline scheduling does not affect the frozen scores.

## Offline regression in v2.112.0

The [offline rescore](evaluation.md#reassess-a-rejected-single-answer-offline) of both recordings
passed 72 of 72 attempts. Observations for the other 69 attempts matched byte for byte.
The agent used 408 recorded responses and made zero paid requests. This is a regression check
on known inputs. The original v2.111.0 scores and the decision above stand.

| Earlier rejection | Verified correction | Recorded responses used |
| --- | --- | ---: |
| workshop, round 1 | Separated the name from a complete attached row after finding one matching tutor. | 2 of 3 |
| curator, round 1 | Restored the two record codes after reading the current signed pages. Search hits alone were insufficient. | 4 of 4 |
| locker, round 2 | Verified the address and complete record against the same worksheet read. | 4 of 5 |

## Frozen protocol

Use the same v2.111.0 build and `gpt-5.4-mini` for two rounds. Each round visits 12 new file pairs.
For each pair run Single, Checked sequential and Checked parallel once, rotating the starting
mode by case. A transport cap of 10 requests per attempt and 360 per round limits the two rounds
to 720 requests. Include every attempt. Keep the case keys out of model requests.

The pairs cover two name intersections, two equality checks, two conflicts, two missing values
and four calculations, including two chains. Each input is a text file, workbook or two-page PDF.
Earlier release pairs are regression data. New pairs follow the same record format and cannot
measure general performance on unstructured documents.

| Route chosen before any reads | Cases |
| --- | --- |
| Single | berth, reserves, locker, curator |
| Checked sequential | costumes, lantern, workshop, tiles |
| Checked parallel | stewards, postage, canvas, edition |

The projection reuses these preselected attempts. It adds zero requests and cannot qualify a
failed mode for release. Each mode must pass at least 11 of 12 cases in each round with complete
token usage. A completed answer that fails any check blocks release. Scoring checks the result,
both exact records in order, successful reads and any required calculator operations.
Reviews and exceptions count as incomplete. The default has separate quality and latency criteria.

## Reproduce

The rehearsal uses an offline transport. Choose a new output directory.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/stability-check --stability
python -m unittest discover -s build -p 'test_*.py'
```

Live runs require a separate budget. Replace `--check` with `--record` and use separate directories
on the same compiled build. Replay a recorded round offline with
`--replay obj/replay-one --stability obj/stability-one`. Keep raw records local. Score both rounds together.

```powershell
python build/release_evaluation.py --stability obj/stability-one obj/stability-two
```
