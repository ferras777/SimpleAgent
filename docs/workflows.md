# Evidence workflows

[README](../Readme.md) · [Graph](../src/SimpleAgent.Logic/Workflows/ResearchWorkflow.cs) · [Tests](../tests/SimpleAgent.Tests/Logic/ResearchWorkflowTests.cs)

Select `--workflow` on a research or evaluation command that needs observable evidence. Plain `ask`
continues to use the ordinary harness. Both modes use the selected provider and the same tool policies.

```powershell
dotnet run --project src/SimpleAgent -- ask --workflow --no-web --file examples/docx/dispatch-brief.docx "How many sealed crates went to Elm Quay?"
dotnet run --project src/SimpleAgent -- eval gaia --workflow --no-web --dataset examples/docx/metadata.jsonl --output obj/docx-answers.jsonl --report obj/docx-report.jsonl
```

Complete the [evaluation setup](../Readme.md#evaluate-a-gaia-split) before the second command.
Both examples use live inference.

```mermaid
flowchart LR
    P[Choose evidence rule] --> G[Gather with HarnessAgent]
    G --> V{Evidence present?}
    V -->|Yes| A[Return answer]
    V -->|Missing and budget available| R[Request new evidence once]
    R --> G
    V -->|Still missing| X[Reject draft]
```

The [Microsoft workflow graph](https://learn.microsoft.com/en-us/agent-framework/concepts/workflows/builder-and-execution?pivots=programming-language-csharp)
passes routing labels between executors. Each invocation has its own task, decisions and result.
File tasks require a successful document operation with output. A calculator result or a web citation
alone cannot satisfy that condition. Other tasks require a source or a successful substantive tool result.
The check establishes that evidence was obtained. It cannot prove the answer follows from it.

A repair needs room for at least one tool turn and the final answer. It continues the same provider
history, with the original token, tool and turn budgets. External functions, clarification and report
writes are unavailable during repair. Export a reviewed answer separately. Workflow mode rejects `--out`
to avoid writing a draft before verification. A plain conversational answer without evidence will fail this gate.

## Predeclared team comparison

For the initial pilot, compare the ordinary agent with the proposed specialist team using the same model,
no web and four model requests per task including any review. These four existing fixtures cover elapsed
time, filtered aggregation, percentage change and consecutive-month analysis.

| Task | Example |
| --- | --- |
| `night-shift` | [date-time](../examples/date-time/metadata.jsonl) |
| `sample-xlsx-orders` | [gaia-tables](../examples/gaia-tables/metadata.jsonl) |
| `regional-percent-decline` | [data-analysis](../examples/data-analysis/metadata.jsonl) |
| `purchase-streak` | [data-query](../examples/data-query/metadata.jsonl) |

Use the official local GAIA scorer. Require a strict increase in correct answers, no loss of any previously
correct task and complete, comparable runs before promoting the team. A single four-task pilot is exploratory.
See the [recorded results and release decision](team-review.md#pilot-results).
Record usage and latency separately. Do not retry failed tasks to select a favorable outcome.
