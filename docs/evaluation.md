# Measuring agent quality

[README](../Readme.md) · [Offline limits](../build/evaluation-baseline.json) · [Manual workflow](../.github/workflows/live-evaluation.yml)

Each push to main runs six scripted cases through the real harness. The tests inspect actual numeric and
document outputs. The PowerShell check requires every case exactly once and validates expected attempts,
recovery, citations, turns and synthetic token counts. A passing run says nothing about a live model's accuracy.

For multi-step decisions with conflicting sources, use the separate
[paired evidence benchmark](conflicting-evidence.md). It keeps the original 30-task set unchanged.

## Compare two revisions

Complete the [GAIA setup](../Readme.md#evaluate-a-gaia-split) once. Run these commands from the repository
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

`tool_recovery` requires a later successful attempt of the same tool for every failed tool name.
Without failures it is null. Recovery does not prove that the answer is correct. The official scorer
compares answers to references. Citation matching checks URLs only and cannot establish factual entailment.
Use strict tool labels only where an exact solution path matters.
