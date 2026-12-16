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

## Adaptive saved tasks

Use `task start --adaptive` to let the host choose a strategy for a saved local task.
Chat Auto, manual task options and all defaults stay unchanged.

```powershell
dotnet run --project src/SimpleAgent -- task start audit --adaptive --plan-only --file a.txt --file b.pdf "Read each independently. Quote both records and compare the totals."
dotnet run --project src/SimpleAgent -- task stats audit
dotnet run --project src/SimpleAgent -- task resume audit
```

The [router](../src/SimpleAgent.Hosting/Tasks/WorkRoute.cs) reads the goal, file extensions
and configured limits. It makes no model request and never inspects file contents.
Its first matching rule wins.

| Condition | Strategy |
| --- | --- |
| Anything other than two TXT, PDF or XLSX documents | Single |
| No explicit evidence cue or labelled result with both named documents | Single |
| The first line explicitly permits unknown or ambiguous | Single, to keep both sources together |
| Fewer than eight requests, two turns per read or four tools (five for a recognized chained division) | Single |
| One worker, an ordering cue or no explicit independence cue | Checked sequential |
| Independent reads requested and capacity available | Checked parallel |

The estimate reserves planning, two read turns per file, one two-turn repair and synthesis.
It does not guarantee completion. Checked parallel permits concurrency only for independent
steps marked by the planner. The English and Russian phrase rules can miss paraphrases or
match quoted instructions. Use manual options for mandatory checks, web, MCP, a profile,
knowledge or a skill. Combining those options with `--adaptive` is rejected.

Single executes the original goal directly through one research session. Plan review saves a
local one-step plan without contacting the provider. A checked plan still needs a planning
request. The task saves the chosen strategy and reason across restarts. Editing or replanning
a direct step switches to manual planning. `task stats` reports `strategy` and `route_reason`
without embedding the goal or filenames.

An adaptive task can switch once to checked sequential execution. A failed independent read
keeps successful sibling drafts for normal validation. A direct evidence rejection on a supported
two-file, three-line question can start ordered checks. The host reuses eligible complete
observations and checks their claims before committing them. The original task retains all
request, token, tool and elapsed-time charges. Missing usage, cancellation, external tools or
insufficient budget prevent the switch. The saved route records `FallbackFrom`. A projection
over three fixed modes measures initial routing only and cannot measure this recovery.

The [v2.113.0 evaluation](qualification-evaluation.md) projected 24 strict passes in 24 attempts
for the initial route versus 20 for Single. Round two was interrupted and usage was incomplete.
The adaptive option stays off by default.

## Verbatim citations in Single

When a prompt asks for an `exact line from orders.txt` or a `verbatim row from rates.txt`,
Single checks for standalone lines in successful `read_file` observations from the named text
attachments. It also recognizes requests such as `точную строку из orders.txt`. Multiple rows
must appear in request order. The check ignores surrounding whitespace and recognizes common
name and measure headers in tab or pipe records. Request a header explicitly if needed.

A mismatch allows one read-only correction within the remaining turn and token limits.
Unresolved citations stop the run. For coded records, both execution paths check explicit
field selection and supported result formats. An explicit division of a sum or remainder must
use the corresponding intermediate calculation. These checks do not prove free-form conclusions.

For a labelled three-line answer with two named files, Single can restore the formatting
of a pair of coded records before asking for a repair and after receiving one. It requires
the subject and measure in the question and a unique pair of complete observations.
A name lookup can use multiple candidates if exactly one pair shares the requested name.
An omitted record code requires the remaining fields verbatim. Spreadsheet addresses must
match the cell returned by the reader. A repeated cell or an exact first citation attached
to the result field can also be separated. Search snippets and superseded pages cannot
supply a requested current signed record. The result still goes through the normal evidence
checks. The original model answer remains available as `RunResult.ResearchAnswer`.

Inspect **Research mode** in Activity or the CLI trace. Evaluation JSONL records `research_mode`.
The `research.run` span exposes `agent.mode`. The mode decision does not consume any model requests.
