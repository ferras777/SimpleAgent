# Measuring agent quality

[README](../Readme.md) · [Offline limits](../build/evaluation-baseline.json) · [Manual workflow](../.github/workflows/live-evaluation.yml)

Each push to main runs six scripted cases through the real harness. The tests inspect actual numeric and
document outputs. The PowerShell check requires every case exactly once and validates expected attempts,
recovery, citations, turns and synthetic token counts. A passing run says nothing about a live model's accuracy.

Eight [autonomous task checks](autonomous-tasks.md#offline-evaluation) run separately and produce
`autonomous.jsonl`. They cover complete plans, review stops, saved decisions, corrections and replanning.

For multi-step decisions with conflicting sources, use the separate
[paired evidence benchmark](conflicting-evidence.md). It keeps the original 30-task set unchanged.

## Autonomous release assessment

[3.0 release decision](rc2-evaluation.md) · 70/72 strict passes, two stops, zero incorrect completed reports.

[3.0 RC2](rc2.md) separates offline regression on RC1 recordings from a new live comparison.

[3.0 RC1](rc1-evaluation.md) passed 66 of 72 attempts across three modes.
Single missed the quality threshold in both rounds. Keep the stable release on hold.

In the [two v2.84.0 rounds](release-evaluation.md#results-on-v2840)
Single passed 12/12 and 10/12. Checked sequential and checked parallel each passed 5/12
in both rounds. Four completed answers failed the strict checks. All 72 attempts reported
usage and consumed 450 requests in total. The twelve pairs now serve as regression cases.

The [earlier v2.81.0 comparison](autonomous-pilot.md#mixed-document-comparison-on-v2810)
used four familiar cases. Its 4/4 sequential result did not carry over to the independent set.
The [offline regression suite](autonomous-pilot.md#regression-coverage) exercises 20 cases
across three modes. The five sets have two, three, two, two and three live rounds respectively.
The [supplier citation regression](autonomous-pilot.md#structured-records-follow-up-on-v2680)
now has an offline replay covering unique fact references and ambiguous citations. The mixed
suite uses different files, so it cannot establish a live fix for the supplier case.

The [worker rehearsal](autonomous-tasks.md#worker-restart-rehearsal) passed across processes
and [two Linux guest boots](https://github.com/ntulenev/SimpleAgent/actions/runs/49646268703).
[Integration tests](../tests/SimpleAgent.Tests/Integration/WorkTests.cs) cover changed files,
approval loss and UTC offsets. Guest startup runs a test worker with a local transport.
Windows login startup and sudden power loss remain untested.

## Independent Adaptive evaluation

[Adaptive on v2.118.0](independent-adaptive.md) passed 12/12 in each of two rounds
on fresh document pairs, using 135 requests. One attempt used the fallback from Single
to checked sequential. The scorer keeps these cases separate from the earlier regression suite.

## Measure actual Adaptive execution

[Results on v2.117.0](routed-evaluation.md) cover 24 real Adaptive attempts. They include
one rejected report and the offline regression check for its correction.

The [qualification projection](qualification-evaluation.md) selected scores from three separate
runs per case. The routed regression runs each original goal once through the autonomous task
engine with `Adaptive = true`. It records the initial and final strategies and any fallback.
Two rounds on these familiar documents measure regression only. They cannot qualify a release.

```powershell
dotnet build build/AutonomousPilot -c Release
dotnet run --project build/AutonomousPilot -c Release --no-build -- --check obj/routed-check --routed
```

With an approved budget and the OpenAI key configured, use two new output directories.
The next two commands make paid requests. Each round permits twelve tasks and ten HTTP
requests per task, including retries, planning and fallback. The total ceiling is 240.

```powershell
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/routed-one --routed
dotnet run --project build/AutonomousPilot -c Release --no-build -- --record obj/routed-two --routed
python build/routed_evaluation.py obj/routed-one obj/routed-two
```

The scorer checks both build identities, unique run IDs, source files, case order, route
decisions and per-task budgets. Each round needs at least 11 strict passes, zero completed
answers failing any required check and complete usage. Strict passes require the expected
answer, both exact records in order from their respective documents and the requested
calculator operations. To replay locally, use `--replay obj/replay-one --routed obj/routed-one`.

## Record and replay model traffic

For the synthetic document pilot, replace `--live` with `--record` to keep model responses
for subsequent offline regression checks. Recording is a paid run using the normal request caps.
A trace contains complete provider responses, tool outputs and task findings. Store it privately
in an ignored local directory. HTTP headers and credentials are excluded.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --record obj/capture --evidence
dotnet run --project build/AutonomousPilot -c Release -- --replay obj/replay --evidence obj/capture
```

Replay has no network sender. It runs the current harness and local tools on the suite fixtures.
It compares each request body digest in order, then checks the final observations, including
the checked plan, committed and pending evidence and rejection counts. In parallel mode a branch that
arrives early may wait up to five seconds per intervening frame for its sibling to advance.
It can only receive the next exact match. Changed inputs, a different date in the instructions,
missing frames and unused responses can invalidate a replay. The first divergence stops the run. Review the saved observations before
drawing conclusions. Replays cannot qualify as live rounds. Older result files without response
frames can only support targeted regression tests.

### Resume a recorded round

For a twelve-case suite started with `--record`, use the original Release binaries, directory
and suite flag. For example, after stopping a qualification run, continue with
`dotnet run --no-build --project build/AutonomousPilot -c Release -- --resume obj/round --qualification`.
The journal locks the directory, checks build and input fingerprints, then rebuilds the report
from completed scores. Only untouched slots can send requests. A started slot without a saved
score is marked interrupted with unknown usage. It cannot count as a pass or be run again
in that round. Keep the recordings and journal together.

The synthetic pilot can retry an explicit overload once within the same ten-request allowance.
Each HTTP send consumes a slot. A partial answer, ambiguous disconnect or authentication error
does not qualify for retry. Replay uses the recorded transport outcomes offline. Older traces
retain their original behavior. The retry policy is local to this pilot.

### Reassess a Single answer offline

Use `--rescore` to test a local correction without sending requests. Each consumed request
must match the next recorded digest. Single can recover a source or result rejection, or
an invalid-data stop after a recorded marker miss. The corrected report must pass the
case key, exact source and calculator checks. A successful answer can skip a redundant
repair only with the same answer and tools. Use `--replay` for strict reproduction.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --rescore obj/new-one --stability obj/stability-one
dotnet run --project build/AutonomousPilot -c Release -- --rescore obj/new-two --stability obj/stability-two
```

Use a fresh destination and private captures from the corresponding suite. A report produced
this way is marked offline. Keep the original live results for the release decision.
See the [v2.112.0 regression results](stability-evaluation.md#offline-regression-in-v21120).

## Proposed v3.0.0 release criteria

The [second 3.0 candidate](rc2.md) introduces a fresh twelve-pair suite
for comparing Single, checked sequential and checked parallel on identical inputs.

Run the [release readiness checklist](release-readiness.md) on the frozen candidate.

The [v2.118.0 evaluation](independent-adaptive.md) qualified Adaptive on new documents.
The [per-mode RC1 comparison](rc1-evaluation.md) missed the Single target. Single remains the default.

The [v2.113.0 evaluation](qualification-evaluation.md) missed the per-round target and had
incomplete usage after a provider interruption. Checked sequential passed all 24 attempts.
The [v2.111.0 evaluation](stability-evaluation.md) missed the per-round target for Single.
See the [previous evaluation](evidence-evaluation.md) for v2.105.0.
The [v2.99.0](candidate-evaluation.md) and [v2.92.0](adaptive-evaluation.md) reports cover earlier cases.

Treat autonomous tasks as opt-in while the checks below are open. Freeze the candidate,
case keys, model ID, mode order, scoring code and request limits before collecting results.
Keep the same inputs and rotate the mode order across cases. Include every attempt, including
timeouts, refusals and requests for review. A change to the candidate starts a new series.

| Check | Proposed threshold |
| --- | --- |
| Offline regression | All 20 fixture pairs pass scripted replay in each mode. All solution tests and worker rehearsals pass on the release commit. |
| Independent evaluation | Two complete rounds on a new set of at least 12 paired cases, including conflicting records, PDF, Excel and arithmetic. Use at most ten requests per attempt. |
| Quality | Each mode passes at least 90% of cases in each round with the right result, both exact sources and every required calculation. No completed answer may fail these checks. Count reviews as incomplete. |
| Cost and latency | Report requests, tokens and median elapsed time per mode with complete usage. For a default change, require no lost Single passes and either more strict passes or at least 20% lower median latency than Single in both rounds. Report the difference in requests and tokens alongside the decision. |
| Recovery | Verify restart after worker interruption, one catch-up, preserved quota and no replay of completed steps. Changed files and expired approvals must block use. Verify UTC scheduling across a time-zone change. |

The project used these thresholds for the 3.0.0 release. Changing the default is a
separate decision. Single remains the default. Each independent evaluation needs its
own approved budget. The five earlier suites and all nine sets of twelve release pairs
are now regression inputs and cannot serve as new held-out cases.

## Compare two revisions

Complete the [GAIA setup](gaia.md#evaluate-a-gaia-split) once. Run these commands from the repository
root. Staging copies 25 labeled attachment tasks and adds five controls. It refuses to overwrite a directory.
Keep the same staged dataset across revisions. Running the CLI sends questions and attachment content to
your configured provider and can incur charges.

```powershell
python -I build/evaluation.py stage obj/benchmark
$env:SimpleAgent__MaxTurns = '8'
dotnet run --project src/SimpleAgent -c Release -- eval gaia --no-web --dataset obj/benchmark/metadata.jsonl `
  --limit 30 --max-requests 240 --output obj/a-answers.jsonl --report obj/a.jsonl
# Repeat on the candidate with fresh b-answers.jsonl and b.jsonl files.
python -I build/evaluation.py compare obj/a.jsonl obj/b.jsonl
```

The comparison rejects duplicate, interrupted, ungraded and mismatched task sets. It reports per-task means
and counts of applicable observations. To estimate token cost, append `--per-million 1.2 1.5` with your
own blended prices per million tokens in a common currency. Missing usage suppresses the estimate.
This approximation excludes hosted fees and separate cached, input and output rates. Timing includes local
tools and model requests up to the grading step. Compare like-for-like runners and repeat noisy measurements.

The manual **Live model evaluation** workflow runs on main only. Set the repository secret `OPENAI_API_KEY`.
Choose 2, 10 or 30 tasks and a model. Each task allows eight turns and stops new work after 60,000 reported
tokens. The shared request ceiling is eight times the task count. These limits cannot guarantee a dollar cap.
The workflow posts aggregates only. It never runs automatically on a push or pull request.

## Optional labels

JSONL and Parquet support the following extra columns. Missing references produce null metrics.
Labels are excluded from model input. Reports retain predictions and may contain error text. Keep them private.

| Column | Metric | Rule |
| --- | --- | --- |
| `expected_tools` | `tool_selection_exact` | Exact set of distinct attempted names |
| `expected_sequence` | `tool_sequence_exact` | Ordered attempts including retries, hosted searches before local calls on a turn |
| `expected_arguments` | `tool_arguments_exact` | One JSON object per local attempt in order, compared structurally in memory |
| `expected_sources` | `expected_sources_present` | All reference URLs in the final response citations, or no citations for an empty list |
| `expected_evidence` | `evidence_coverage` | Fraction of distinct, case-insensitive literal excerpts found in successful local tool output |

## Evidence and efficiency

For the dispatch brief, `"expected_evidence": ["Elm Quay", "Sealed crates = 17"]` checks the location
and the value separately. Use nonempty, discriminating excerpts. The evaluator reports
`answer_with_reference_evidence` only for graded answers with evidence labels. It requires a correct
answer, full coverage and any requested citations. This is a retrieval check. It cannot prove the model
used the excerpts or that every claim follows from them. The evaluator makes no extra model requests.

`tool_attempts` counts all observed calls. `repeated_successful_calls` counts successful local calls
after the first with the same tool name and identical serialized arguments in that task. A repeated call
can be legitimate if the active document changed. The comparison script divides total reported tokens
and turns across **all** attempts by the number correct. It omits ratios with missing values or no correct
answers. Token counts are a usage proxy. They do not measure billed cost.

`tool_recovery` requires a later successful attempt of the same tool for every failed tool name.
Without failures it is null. Recovery does not prove that the answer is correct. The official scorer
compares answers to references. Citation matching checks URLs only and cannot establish factual entailment.
Use strict tool labels only where an exact solution path matters.

## Review outcomes

For completed Team runs the local JSONL report includes a `review` object. Keep these reports private.
They may contain sensitive text from intermediate answers. The report omits the reviewer's reasons and
quoted passages. The submission still contains just the task ID and final answer.

| Stage | Answer | Official score on labeled tasks |
| --- | --- | --- |
| First worker draft | `review.draft_answer` | `review.draft_correct` |
| Latest worker draft, including any repair | `review.worker_answer` | `review.worker_correct` |
| Published result | `model_answer` | `correct` |

`review.decisions` lists each verdict and its number of verified quotes. `review.changed` compares
the published answer with the original draft. A false-to-true score change indicates a recovered answer.
A true-to-false change indicates a regression. The local scorer processes the three predictions
together without extra model calls. Only the published result counts toward the batch score.

## Review rejections

Starting with v2.17.1, `review.decisions[].rejection` records the first failed local check.
The field is null for accepted decisions and absent in older reports. The same code is available
as `agent.review.rejection` in diagnostics. Neither field includes response text or quotations.

```json
{"verdict":"Invalid","quotes":0,"rejection":"QuoteMismatch"}
```

| Code | What failed |
| --- | --- |
| `MalformedPayload` | The strict JSON reader rejected the response, for example because of a missing required field. |
| `InvalidPayload` | The payload was null, the reason was blank or there were too many references. |
| `EmptyQuote` | A citation or its passage was empty. |
| `UnknownEvidence` | The cited ID was unavailable in the handoff. |
| `QuoteMismatch` | The passage did not occur verbatim in that output. |
| `MissingEvidence` | A replacement or an approved revision had no citation. |
| `InvalidVerdict` | The verdict was unknown or incompatible with the correction. |
| `InvalidWidget` | A desktop correction failed widget validation. |

`quotes` counts retained passages. Rejected decisions retain zero passages, even if an earlier
citation was valid. A provider failure before a complete decision has no rejection code.
