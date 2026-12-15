# Comparing three ways to answer a two-file question

[Evaluation guide](evaluation.md#autonomous-release-assessment) · [Cases and keys](../build/AutonomousPilot/Case.cs)

**Keep the ordinary agent as the default. Defer v3.0.0.** On 15 December 2026 the ordinary runner
returned the correct result and both source lines in all four cases. Each checked mode finished
one case and accepted a duplicated source. A correct value alone would have hidden that error.

## One live round on v2.33.0

| Mode | Completed | Exact result line | Result and both sources | Accepted with incomplete evidence | Requests | Reported tokens | Total time |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Ordinary | 4/4 | 4/4 | 4/4 | 0 | 16 | 54,214 | 26.388 s |
| Checked sequential | 1/4 | 0/4 | 0/4 | 1 | 22 | 69,737 | 35.143 s |
| Checked parallel | 1/4 | 1/4 | 0/4 | 1 | 14 | 39,247 | 15.161 s |

All 12 attempts used `gpt-5.4-mini` through OpenAI Responses. The pilot used 52 requests
and 163,198 reported tokens. Usage was available for every request. The transport allowed ten
requests per attempt, including planning and repairs, with a round ceiling of 120. No attempt
was repeated. No attempt exhausted its allowance. Early stops reduce elapsed time, so the parallel
total cannot establish a speed advantage. Four synthetic cases in one round cannot estimate general accuracy.

| Case and expected result | Ordinary | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Common confirmed venue · Quarry | Pass (3) | Duplicate west row (9) | Duplicate west row (7) |
| Sealed boxes · 47 + 68 = 115 | Pass (4) | Asked for input (4) | Plan JSON error (1) |
| Current docks · No | Pass (3) | Needs review (6) | Plan JSON error (1) |
| Remaining seats · 203 − 127 = 76 | Pass (6) | Asked for input (3) | Asked for input (5) |

Numbers in parentheses count provider requests. The sequential validator rejected three drafts
and attempted two repairs across venue and docks. The parallel validator recorded no rejections
or repairs. HTTP calls overlapped on venue and remaining seats. The other two parallel attempts
ended with `JsonReaderException` after the planning request, before any file read.
The pilot did not retain the raw planning responses, so the precise parse failures remain undiagnosed.

## Why the checked answers failed

Both checked venue runs named Quarry. The sequential answer added Markdown bullets, so its
first line failed the exact format check. Both repeated `Beech | confirmed | Quarry` from
`west.txt` in place of `Lilac | confirmed | Quarry` from `east.txt`. Every saved document
observation for both runs came from the west file. The validator can match individual claims
to real quotes while missing a required document. Neither mode produced a wrong venue name.

The three questions for the user arose while processing files that were already available.
On the docks case the sequential task stopped with `Goal incomplete` during its first lookup.
Before the next trial, verify the selected file on each branch, require coverage of explicitly
requested sources, distinguish a finished lookup from a finished task and diagnose planning
format failures. Use fresh cases for the next release decision.

The [recovery tests](../tests/SimpleAgent.Tests/Integration/WorkTests.cs) use temporary stores.
They cover changed input, loss of a running executor with pending approval and reopening the
schedule across a simulated UTC offset change. A real unattended OS restart remains untested.

## Regression coverage

The [pilot regression tests](../tests/SimpleAgent.Tests/Evaluation/PilotRegressionTests.cs)
reuse these four pairs of documents and scoring keys across all three modes. They exercise the
actual file readers, attachment selection, calculator and step validation with scripted provider
responses. They check that both source rows were retrieved from the corresponding files.
Two additional runs replay the exact duplicated west row from the live pilot. Both checked
modes must stop for review after one unsuccessful repair and refuse to export the draft.
The [task integration tests](../tests/SimpleAgent.Tests/Integration/WorkTests.cs) also cover
duplicated west quotes, unknown bindings, malformed plans, missing lookups and human decisions.

Run the regression tests locally without credentials.

```powershell
dotnet test tests/SimpleAgent.Tests -c Release --filter FullyQualifiedName~PilotRegressionTests
```

These fixtures verify execution and scoring. A fresh live round is needed to measure model behavior
after the fixes. Keep the original results above as the baseline.

## Method and reproduction

Each attempt starts a separate host with the same two short local files and the same question.
The order of modes rotates across cases. No reference answer is in the prompt. The harness
disables web tools, MCP and file writes. Checked tasks generate their own plans. Timing starts
immediately before invoking the runner or task engine and ends when it returns or throws.
Task persistence and validation are included. Host startup, fixture preparation and scoring are excluded.

The first nonempty line must match `Result: <answer>` ignoring case. The next two lines
must match the exact reference rows in west/east order and occur in successful observations from
the corresponding files. Outer whitespace and blank lines are ignored. A full pass requires both
checks and completion. Pauses and errors stay in the denominator.

The offline check exercises the scoring keys and request limits using an in-memory transport.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/pilot-check
```

The following command makes paid calls with `OPENAI_API_KEY`. Each invocation has a fresh budget.
Use a new output directory. Keep the local SQLite databases, logs and `results.jsonl` private.
The report includes model answers and one row per attempted case and mode.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --live obj/pilot-live
```
