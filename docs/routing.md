# Research modes

[README](../Readme.md) · [CLI](cli-reference.md) · [SealBot](sealbot.md)

Choose a mode next to **Attach** in SealBot or pass a flag to `ask` or `eval gaia`.
The CLI selects **Single** when no flag is supplied. SealBot starts in **Single**.

| Mode | CLI | When to use it |
| --- | --- | --- |
| Single | Default | One research agent, with all available turns. |
| Auto | `--auto` | Choose a strategy per task without a model call. |
| Workflow | `--workflow` | Require [evidence and one bounded repair](workflows.md) when necessary. |
| Team | `--team` | Reserve a request for [experimental independent review](team-review.md). |

```powershell
dotnet run --project src/SimpleAgent -- ask --auto --no-web --file examples/data-query/orders.csv "Verify the January order count."
```

The [router](../src/SimpleAgent.Logic/Workflows/ResearchRouter.cs) uses the user question and attachment metadata.
It never reads file contents to select a mode. Auto applies the first matching rule.

1. External tools or report export keep the task in Single.
2. On a fresh task with at least three turns and a reviewer, phrases such as “second opinion” or
   “второе мнение” select Team. Matching is literal and can include a quote or a negation.
3. With at least four turns, multiple attachments or a ZIP select Workflow. One document also qualifies
   if the question contains a verification cue such as “verify”, “audit” or “сверь”.
4. Otherwise use Single.

Auto uses no learned classifier. The [first conflict pilot](conflicting-evidence.md#first-pilot) showed
regressions with Team. Complexity alone never sends a draft to a reviewer. Select Single explicitly
in SealBot or omit `--auto` in the CLI to keep a task on one agent.

CLI Auto accepts standalone research without MCP, report export, clarification, session, memory or
checkpoint options. In SealBot, Team needs at least two turns and no connected MCP server.
A reviewer gets the current question, draft and selected evidence. It has no chat history.
[SealBot](sealbot.md) continues from the worker response ID and adds the displayed answer as assistant
context if it differs from the worker's latest answer. An uncertain review can request
[one evidence repair](team-review.md#evidence-repair) within the existing task budget.

Inspect **Research mode** in Activity or the CLI trace. Evaluation JSONL records `research_mode`.
The `research.run` span exposes `agent.mode`. The mode decision does not consume any model requests.
