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

On the [structured records in v2.65.0](autonomous-pilot.md#structured-records-on-v2650),
checked parallel execution passed all four new cases with 27 requests. Single passed two
with 10 requests. Checked sequential execution passed two with 28 requests and stopped
twice for review when a lookup returned a final answer. The checked modes accepted no
incorrect answers. Keep checked execution opt-in and defer v3.0.0 until the sequential
failures and the remaining restart rehearsal are addressed.

The [offline task suite](autonomous-tasks.md#offline-evaluation)
checks orchestration. [Integration tests](../tests/SimpleAgent.Tests/Integration/WorkTests.cs) also cover
mixed document origins, concurrent branches, one-use MCP decisions, schedule priority, missed periods and
UTC reservations. These tests use scripted inference and disposable data.

Before a major release, compare the ordinary agent, checked sequential tasks and checked parallel
tasks on the same held-out document and arithmetic cases. Use one fixed model and equal total request
allowances per attempt including planning, repairs and review. Score against independent answers and
source locations. Record wall time, requests, reported tokens, missing usage, rejected drafts and
incorrectly accepted answers. Keep incomplete attempts in the report. Never repeat a failed attempt
to select a better answer. Do not run external writes during a model comparison.

A promotion decision needs complete, comparable runs. Check that the candidate preserves previously
correct answers and improves correctness or latency without increased false acceptance. Also rehearse
a stopped worker, a changed source, a lost approval and a time-zone change in a disposable profile.
[Regression tests](autonomous-pilot.md#regression-coverage) exercise sixteen cases in all three modes.
The four sets have two, three, two and one live rounds respectively. Keep them for regression testing and
reserve new inputs for a generalization check. An unattended OS restart rehearsal remains open.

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
