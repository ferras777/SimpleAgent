# SimpleAgent 3.0 RC2 evaluation

[Protocol](rc2.md) · [Release criteria](evaluation.md#proposed-v300-release-criteria) · [RC1 results](rc1-evaluation.md)

**All three strategies met the quality and usage targets.** Single passed 11/12 in each
round. Both checked strategies passed 12/12 twice. All 70 completed answers passed every
required check. The two remaining attempts stopped before returning a report.

The [frozen candidate](https://github.com/ntulenev/SimpleAgent/tree/v3.0.0-rc.2)
ran 72 attempts on 12 new pairs of documents with `gpt-5.4-mini`. Both rounds together
used 419 of 720 allowed HTTP requests and 781,113 tokens. Every send reported usage.
The busiest attempt used nine of ten requests. These cases differ from RC1, so the
difference in totals cannot isolate the effect of the code changes.

## Results

| Round | Strategy | Strict passes | Completed | Completed failures | Requests | Tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 11/12 | 11 | 0 | 48 | 210,594 | 6.39 s |
| 1 | Checked sequential | 12/12 | 12 | 0 | 81 | 90,175 | 10.64 s |
| 1 | Checked parallel | 12/12 | 12 | 0 | 83 | 100,881 | 7.92 s |
| 1 | Adaptive projection | 12/12 | 12 | 0 | 68 | 125,576 | 8.15 s |
| 2 | Single | 11/12 | 11 | 0 | 43 | 187,069 | 6.12 s |
| 2 | Checked sequential | 12/12 | 12 | 0 | 84 | 103,130 | 12.64 s |
| 2 | Checked parallel | 12/12 | 12 | 0 | 80 | 89,264 | 11.01 s |
| 2 | Adaptive projection | 11/12 | 11 | 0 | 68 | 126,073 | 9.51 s |

The projection reuses measured attempts and is excluded from totals. Median times include incomplete attempts.

| Both rounds | Strict passes | Requests | Difference from Single | Tokens | Difference from Single |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single | 22/24 | 91 | 0 | 397,663 | 0 |
| Checked sequential | 24/24 | 165 | +74 | 193,305 | -204,358 |
| Checked parallel | 24/24 | 163 | +72 | 190,145 | -207,518 |
| Adaptive projection | 23/24 | 136 | +45 | 251,649 | -146,014 |

Single remains the default. Both checked strategies retained every Single pass and
completed two additional tasks, meeting the quality condition for a possible switch.
They used about half the tokens, but needed 72–74 additional requests over 24 attempts
and had higher median latency in both rounds. Checked parallel overlapped work in
17 of 24 attempts. The projection estimates a fixed choice among existing attempts.
It cannot measure Adaptive recovery.

## Individual attempts

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| stage | Pass | Pass | Pass | Pass | Pass | Pass |
| library | Pass | Pass | Pass | Pass | Pass | Pass |
| lodging | Pass | Pass | Pass | Pass | Pass | Pass |
| interpreters | Pass | Pass | Pass | Pass | Pass | Pass |
| fencing | Pass | Pass | Pass | Pass | Pass | Pass |
| tulips | Pass | Pass | Pass | InvalidDataException | Pass | Pass |
| coasters | Pass | Pass | Pass | Pass | Pass | Pass |
| climbing | InvalidDataException | Pass | Pass | Pass | Pass | Pass |
| shelving | Pass | Pass | Pass | Pass | Pass | Pass |
| marbles | Pass | Pass | Pass | Pass | Pass | Pass |
| tracks | Pass | Pass | Pass | Pass | Pass | Pass |
| journal | Pass | Pass | Pass | Pass | Pass | Pass |

### Why Single stopped

- **Climbing, round one.** A search for `weekend course` missed the wording in the
  second PDF. The next page read still specified `weekend`. Resolving a speculative
  miss requires an unfiltered reread. The draft named Anya, but the checkpoint stayed open.
- **Tulips, round two.** Both files used `yellow` where the agent had expected
  `yellow tulips`. The draft correctly said `unknown` after unfiltered reads. The
  text-file recovery rule only covers name requests, so it blocked this count question.

Both stops count as failures. Exact offline replay reproduced all 72 recorded outcomes
and request sequences. A separate check matched the two decisive lines in each of
70 completed answers, including 57 current signed PDF readings. The arithmetic cases
verified 36 operations, including intermediate steps. Keep the recordings private.

## Offline release checks

The [Windows workflow](https://github.com/ntulenev/SimpleAgent/actions/runs/49830805256)
passed at commit `83c2e9d`. The initial guest job stalled during dependency installation.
[Rehearsing the same tag](https://github.com/ntulenev/SimpleAgent/actions/runs/49833787998)
confirmed recovery across a guest reboot. Local checks covered 1,372 .NET tests, 31 Python
tests, 15 offline suites, worker interruption and both framework-dependent Windows packages.

| SealBot measurement | RC2 | RC1 | Limit |
| --- | ---: | ---: | ---: |
| Startup | 668.43 ms | 668.98 ms | Informational |
| Trace burst | 3.03 ms | 2.18 ms | Informational |
| Scroll revisit | 816.60 ms | 778.28 ms | Informational |
| Reset memory | 7.69 MiB | 11.23 MiB | 32 MiB |
| Previous documents and cards retained | 0 and 0 | 0 and 0 | 2 each |

All resource limits passed. The two timings for trace and scroll work increased in
this sample. Compare future runs before treating that difference as a trend.
