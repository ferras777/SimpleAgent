# SimpleAgent 3.0 RC1 evaluation

[Protocol](release-candidate.md#frozen-comparison) · [Release criteria](evaluation.md#proposed-v300-release-criteria) · [Scorer](../build/release_evaluation.py)

## Decision

**Hold the stable 3.0 release.** Single passed only 9 of 12 tasks in round one, below
the required 11. The release gate applies to every mode in each round. The default remains
Single. A change to the default requires a passing candidate and a separate comparison
of paired passes and elapsed time.

Both rounds ran on 16 December 2026 on
[v3.0.0-rc.1](https://github.com/ntulenev/SimpleAgent/tree/f1955eb39b9610603d391c809557ef2eeab5acb5)
with `gpt-5.4-mini`. The agent code was unchanged from v2.118.1. The 24 new files were
distinct from all 176 previous fixture files by SHA-256. All strategies received the
same documents and questions, in separate task stores. The mode order rotated by case.
These 12 pairs are now regression inputs.

## Results

| Round | Strategy | Strict passes | Completed | Completed failures | Requests | Tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 9/12 | 9 | 0 | 47 | 202,690 | 6.74 s |
| 1 | Checked sequential | 12/12 | 12 | 0 | 79 | 89,156 | 10.88 s |
| 1 | Checked parallel | 12/12 | 12 | 0 | 78 | 87,742 | 7.44 s |
| 1 | Adaptive projection | 12/12 | 12 | 0 | 66 | 119,509 | 7.74 s |
| 2 | Single | 9/12 | 9 | 0 | 52 | 224,119 | 7.04 s |
| 2 | Checked sequential | 12/12 | 12 | 0 | 78 | 87,677 | 10.28 s |
| 2 | Checked parallel | 12/12 | 12 | 0 | 81 | 91,024 | 7.47 s |
| 2 | Adaptive projection | 11/12 | 11 | 0 | 68 | 129,046 | 8.38 s |

The projection reuses measured attempts and is excluded from totals. Median times include incomplete attempts.

| Both rounds | Strict passes | Requests | Difference from Single | Tokens | Difference from Single |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single | 18/24 | 99 | 0 | 426,809 | 0 |
| Checked sequential | 24/24 | 157 | +58 | 176,833 | -249,976 |
| Checked parallel | 24/24 | 159 | +60 | 178,766 | -248,043 |
| Adaptive projection | 23/24 | 134 | +35 | 248,555 | -178,254 |

The two rounds used **415 of 720 requests** (204 and 211), with at most eight requests
in an attempt. All 72 attempts reported usage, totalling **782,408 tokens**.
All 66 completed answers passed. Each cited both decisive records from the right files.
The 53 required PDF reads for those answers came from signed current pages. All 22 completed
arithmetic attempts used the required operations, including the intermediate results.

Both checked strategies passed 24 of 24. Parallel used two more requests and 1,933 more
tokens than sequential, with lower median time in both rounds. Requests actually overlapped
in 16 of 24 parallel attempts. Single used fewer requests but more tokens and left six tasks
incomplete. These timings include failed attempts and describe this workload only.

The Adaptive projection selects a measured strategy per task from the frozen routes.
It cannot exercise the fallback that ran in the earlier [live Adaptive evaluation](independent-adaptive.md).
That evaluation used different documents.

Both complete recordings replayed offline with identical saved observations, request counts,
usage and decisions. Replay timings and overlap are excluded. The original, private recordings
are required for replay.

## Incomplete attempts

| Round | Case and mode | Observation |
| --- | --- | --- |
| 1 | soloists, Single | The draft attributed a confirmed booking to Finn. The repair found Sofia and both correct records, but included the label in the scalar field. The host rejected the resulting duplicate label. |
| 1 | envelopes, Single | The scalar field contained the whole report. The citation fields were shifted and the required calculator calls were absent. The decoder rejected the response. |
| 1 | pipework, Single | The draft cited an archive page. After reading the current page, the model answered no despite quoting two diameters of 64. Validation rejected the contradiction. |
| 2 | seeds, Single | A literal search for `basil seeds` missed the coded `basil` row. The subsequent read and subtraction produced 357 with the right records. The earlier PDF checkpoint remained unresolved. |
| 2 | potatoes, Single | Both signed pages were read again after literal searches for `graded potatoes` missed the coded rows. The model returned the expected unknown result and both citations twice. The original phrase check still blocked completion. |
| 2 | pipework, Single | The draft again cited the archive. The repair found both current records but put `Result: yes` in the scalar field. The duplicated label failed validation. |

The observations above come from recorded calls, final responses and the validation path.
The unclassified invalid-data stops do not carry a structured rejection code.
No failed attempt was replaced or counted as a pass.

## Next candidate

1. Handle a repeated result label only when the scalar and both ordered citations can be
   independently validated. Reject extra lines and conflicting fields.
2. Distinguish speculative PDF search phrases from explicit user checks. Require the exact
   record on a later read of the correct signed page before resolving a speculative miss.
3. Exercise contradicted comparisons and absent calculator steps with the captured cases.
   A repair must still support the decision with the right page and every required operation.

After offline checks, run the matched comparison on new documents under a separate budget.

## Case outcomes

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| facade | Pass | Pass | Pass | Pass | Pass | Pass |
| seeds | Pass | Pass | Pass | InvalidDataException | Pass | Pass |
| classes | Pass | Pass | Pass | Pass | Pass | Pass |
| soloists | InvalidDataException | Pass | Pass | Pass | Pass | Pass |
| garland | Pass | Pass | Pass | Pass | Pass | Pass |
| potatoes | Pass | Pass | Pass | InvalidDataException | Pass | Pass |
| ceramics | Pass | Pass | Pass | Pass | Pass | Pass |
| instructors | Pass | Pass | Pass | Pass | Pass | Pass |
| residence | Pass | Pass | Pass | Pass | Pass | Pass |
| envelopes | InvalidDataException | Pass | Pass | Pass | Pass | Pass |
| pipework | InvalidDataException | Pass | Pass | InvalidDataException | Pass | Pass |
| harbour | Pass | Pass | Pass | Pass | Pass | Pass |

## Offline release checks

The [Windows verification run](https://github.com/ntulenev/SimpleAgent/actions/runs/49821358788)
and [Linux guest reboot](https://github.com/ntulenev/SimpleAgent/actions/runs/49821396758)
passed at the candidate commit. The candidate passed 1,357 .NET tests, 30 Python tests,
14 offline pilot suites and the worker restart rehearsal. Both Windows packages passed
the publish checks. The CLI and SealBot assemblies carry the candidate version and
commit hash. The packages are framework-dependent.

| SealBot measurement | RC1 | Previous successful main sample | Limit |
| --- | ---: | ---: | ---: |
| Startup | 668.98 ms | 585.94 ms | Informational |
| Trace burst | 2.18 ms | 3.62 ms | Informational |
| Scroll revisit | 778.28 ms | 609.54 ms | Informational |
| Reset memory | 11.23 MiB | 7.69 MiB | 32 MiB |
| Previous documents and cards retained | 0 and 0 | 0 and 0 | 2 each |

All resource limits passed. Startup, revisit time and reset memory increased in this
sample. Repeat them on the next candidate before drawing a trend from CI timings.
