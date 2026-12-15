# Autonomous research tasks

[README](../Readme.md) · [CLI reference](cli-reference.md) · [Single-run checkpoints](durable-execution.md)

A task starts with a goal. One structured model request creates a plan. A fresh Microsoft Agent
Framework Harness session runs each step with the original goal, approved inputs and prior results.
The last step produces the deliverable. Completed steps survive restarts.

## SealBot

Open the checklist icon beside **Trace**. Choose **New task**, give it a unique name, describe the
deliverable and select any files. **Allow web research** is off by default. **Start task** makes
a planning request. Leave the review checkbox selected to inspect the plan before execution.

![A paused task in SealBot with two example results and one pending step](sealbot-tasks.png)

Use **Edit plan** to change the remaining steps, one per line. **Save steps** keeps completed results.
**Resume** advances the task. **Pause** stops after the current step. **Retry** restarts a failed step.
**Cancel task** requires confirmation and is permanent. **Export Markdown** writes the final answer
to a new file you select. Closing the task window pauses active work. Select the saved task to resume.
The CLI and desktop use the same local database. Use **Refresh** to see changes from another process.

## Try a task

The following example makes live model calls during start and resume. All inspection, editing and
export commands work offline.

```powershell
dotnet run --project src/SimpleAgent -- task start sales --plan-only --file examples/data-query/orders.csv "Summarize monthly orders and flag surprising months."
dotnet run --project src/SimpleAgent -- task show sales
dotnet run --project src/SimpleAgent -- task edit sales "Count orders by month." "Write a Markdown summary, including the totals and any anomalies."
dotnet run --project src/SimpleAgent -- task resume sales
dotnet run --project src/SimpleAgent -- task export sales sales.md
```

Omit `--plan-only` to continue immediately. Web access requires `--web` before the goal.
Repeat `--file` for up to eight distinct local TXT, MD, PDF, DOCX, CSV, XLSX or JSON files.
Normal reader limits apply. Keep the originals in place. The worker verifies their SHA-256 digests
before each attempt. A changed input stops execution. Use a fresh name for a new task.

| Command after `task` | Effect |
| --- | --- |
| `list` or `show NAME` | Inspect saved tasks or read the plan and all completed results. |
| `pause NAME` | From another terminal, ask the executor to stop after the current step. |
| `resume NAME` | Continue the next unfinished step with the original provider and model. |
| `edit NAME "step" ...` | Replace the entire pending portion of a paused or failed plan. Keep at least one pending step. |
| `retry NAME` | Retry a failed attempt with the remaining budget. |
| `cancel NAME` | Permanently prevent further commits. A provider request already sent may still be billed. |
| `export NAME report.md` | Publish the completed answer to a new Markdown file. Existing files are never replaced. |

Ctrl+C requests an immediate pause. A paused execution returns exit code 3. An interrupted or
retried step starts from its beginning. Previously committed steps are never automatically rerun.
The [lower-level journal](durable-execution.md) separately supports replaying individual tool calls
within one `ask` invocation.

## Limits and data

| Environment setting | Default | Scope |
| --- | ---: | --- |
| `SimpleAgent__Tasks__MaxRequests` | 24 | Started model turns, including planning and retries |
| `SimpleAgent__Tasks__MaxTokens` | 100000 | Cumulative reported tokens |
| `SimpleAgent__Tasks__MaxTools` | 48 | Hosted searches and local tool calls |
| `SimpleAgent__Tasks__MaxMinutes` | 20 | Active time across attempts |

The task saves these limits at creation. The normal research turn and tool policies also apply per
step. Set `SimpleAgent__UseWorkflow=true` before creation to require the existing evidence workflow
per step. The plan holds up to eight steps. Reported token limits are checked between requests.
A response can cross the limit. Missing usage stops the run. Unreported charges and time since
the last checkpoint after a crash cannot be reconstructed. These limits cannot guarantee a price.

Only the user selects files and enables web access. The planner has no tools. The worker has no
MCP connections, report writer, chat history, memory profile or interactive approvals. Exporting is
a separate user action. A provider may receive the goal, filenames, document evidence and prior
results. The unencrypted database under `%LOCALAPPDATA%\SimpleAgent\tasks\tasks-v1.sqlite` contains
goals, paths, digests, plans and responses. Treat it as sensitive and trusted local data.
