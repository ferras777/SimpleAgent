# GAIA setup and evaluation reports

[README](../Readme.md) · [Getting started](getting-started.md) · [Tool guide](agent-tools.md) · [CLI reference](cli-reference.md)

## Evaluate a GAIA split

The `eval gaia` command accepts the official local `metadata.parquet` or legacy `metadata.jsonl`, with attachments beside the manifest under their original `file_name`. Obtain the split through your own authorized account. Keep benchmark files and submissions outside the public repository. [GAIA dataset and access conditions](https://huggingface.co/datasets/gaia-benchmark/GAIA)

Evaluation uses Python 3 on PATH for the upstream scorer and Parquet reader. From the repository root, prepare an environment once. Keep it activated when running the CLI.

```powershell
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install numpy pyarrow
python -I src/SimpleAgent/Evaluation/gaia_bridge.py prepare
```

Preparation caches a checksum-verified revision of the official scorer in the user's home directory. Ordinary `ask` and `demo` commands run entirely on .NET. [Official scoring implementation](https://huggingface.co/spaces/gaia-benchmark/leaderboard/blob/9f133d71362e77b3539f1514f31b9c101a545fec/scorer.py)

```powershell
dotnet run --project src/SimpleAgent -- eval gaia --dataset C:\data\GAIA\2023\validation\metadata.parquet --limit 2 --max-requests 8 --output gaia-answers.jsonl
```

Each task starts a fresh model conversation. The default limits are two tasks and eight outbound OpenAI requests for the entire batch. An audio transcription consumes one of those requests. Each Responses API request can consume up to 1,024 output tokens and one hosted tool call. Use `--no-web` for attachment-only tasks. To select particular tasks, repeat `--id ID` and set `--limit` at least as large as the number of IDs. A request cap controls attempts; the monetary cost depends on input, output and hosted tools.

The trace stays in the console. Each completed prediction is flushed to a **new** UTF-8 JSONL file with fields `task_id` and `model_answer`. Choose a fresh output path for each run. By default, the official scorer checks labeled answers locally after the batch. Hidden test answers remain unscored. Reference answers and annotator metadata are kept out of model requests. An unreadable supported attachment or a per-task turn limit produces an empty prediction for that task. Cancellation or an exhausted batch request budget preserves previously written rows.

On the reserved final turn with `gpt-5.4-mini`, the provider adapter requests one JSON string field named `answer`. It validates the response and passes the string to the evaluator, preserving decimal places and list order. Earlier answers, other models and ordinary chat retain their existing formats. The submission format and upstream scoring rules stay the same.

### Inspect a GAIA evaluation report

To keep [Microsoft evaluation records](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/evaluate-with-reporting),
pass `--evaluation-store obj/evaluation` together with `--report metrics.jsonl`. Each batch receives a
unique execution ID. Scenario names use a SHA-256 digest of the task ID. The local store includes
model answers and evaluation metrics. It omits the original question and the reference answer.
Treat the output directory as private. Keep it outside the repository or inside the ignored `obj` directory.

CI checks the [offline baseline](../build/evaluation-baseline.json) and uploads an `agent-evaluation`
artifact containing only synthetic results. It compares tool selection, answer correctness, tool
success, turn count and fixture tokens. Six scripted scenarios exercise arithmetic, retry, conversion, a Word table, a citation and a direct answer.
See the [evaluation guide](evaluation.md) for the 30-task benchmark and version comparisons.
Use the separate [conflicting evidence benchmark](conflicting-evidence.md) to compare single-agent
and team answers when one source record changes the decision.

Pass `--report` with a fresh JSONL filename to see how each task reached its answer. The submission and report have separate paths. This example evaluates the rack audit with the same eight-turn budget used in the range comparison.

```powershell
$env:SimpleAgent__MaxTurns = '8'
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/table-range-hints/metadata.jsonl --limit 1 --max-requests 8 --no-web --output predictions.jsonl --report metrics.jsonl
Get-Content metrics.jsonl | ForEach-Object { $_ | ConvertFrom-Json } | Format-Table task_id,status,correct,model_turns,response_tokens,tool_errors
```

With reporting enabled, the official scorer grades each labeled prediction locally. Each task gets a console summary and a flushed JSONL row. The `tools` array records the turn, name, source, status and any local error for each call. It includes hosted web searches reported in completed Responses and local tools that actually started. A tool request still pending on the final allowed turn does not count as an execution. The report uses the same model exchanges as the submission.

| Report field | How to read it |
| --- | --- |
| `status`, `correct` | Execution and scoring are independent. A completed answer can be incorrect. Hidden labels or interrupted tasks have `correct: null`. If local grading fails, `scoring_error` records why. |
| `started_turns`, `model_turns` | Model turns started and responses completed. A request blocked by the shared budget can start a turn without completing one. |
| `response_tokens` | Sum of reported Responses API tokens. A task that fails before its first turn reports zero. Missing usage or an unfinished turn yields `null`. Transcription and hosted tool fees are outside this metric. |
| `tool_errors`, `tools` | Count of failed or incomplete calls and their ordered details. A successful answer can include a recovered tool error. |
| `model_answer`, `error` | The submitted prediction and any task-level failure message. An interrupted task has a null answer in the report and no submission row. |
| `metrics` | Deterministic [Microsoft.Extensions.AI.Evaluation](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries) metrics for each scored or unscored result. Interrupted rows and scorer errors have no metrics. |

Add an optional `"expected_tools": ["web_search", "calculator"]` array to a JSONL task or a list column to Parquet.
`tool_selection_exact` compares the distinct attempted names with this set, ignoring order and retries.
Use `[]` to expect no tools. Omitting the field leaves this metric null.
`tool_success_rate` is the fraction of attempts that completed, or null without calls.
`answer_present` checks for nonblank text and `answer_correct` uses the official verdict, or null for hidden labels.
These checks use the existing trace. Labels stay out of prompts and predictions, with no extra model calls.

In an offline transport test, the agent used hosted search, called the calculator with an invalid operation and retried successfully. Its report showed three completed model turns, 21 fixture tokens and one tool error. Enabling the report produced identical request payloads and an identical submission file. A separate CLI check with a missing attachment exercised the official scorer. Its summary distinguishes an input failure from a tool error:

```text
Eval · missing-attachment · failed · incorrect · 0 turns · 0 Responses tokens · 0 tool errors · no tools
```

### Preserve the requested answer format

In evaluation mode the agent follows the question's field order, units, sign and decimal precision in its final response. A percentage change includes the percent symbol unless the question requests otherwise. A count is a bare number. The submission contains the model's answer. The answer key stays with the scorer.

We ran each task once per release with `gpt-5.4-mini`, web search disabled and a cap of eight requests per task. The two portfolio fixtures and the official scorer were identical in both runs.

| Task | v0.17.0 prediction | v0.18.0 prediction | Model requests, old → new | Reported tokens, old → new |
| --- | --- | --- | ---: | ---: |
| Region and steepest signed decline, one decimal place | `Vale,-35.1` | `Vale,-35.1%` | 3 → 3 | 3,503 → 4,072 |
| Number of shipments eligible for compensation | `3` | `3` | 7 → 7 | 9,604 → 8,994 |

The score on these two examples rose from **1/2 to 2/2**. The second release used the existing final model turn. To reproduce the check in PowerShell, activate the GAIA environment above and choose a fresh output filename on each release.

```powershell
$env:SimpleAgent__MaxTurns = '8'
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/data-analysis/metadata.jsonl --id regional-percent-decline --limit 1 --max-requests 8 --no-web --output decline.jsonl
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/archive-reader/metadata.jsonl --id archive-delay-claims --limit 1 --max-requests 8 --no-web --output count.jsonl
```
