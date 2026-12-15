# Compare agents on conflicting evidence

[README](../Readme.md) · [Task manifest](../examples/conflicting-evidence/metadata.jsonl) · [Original team pilot](team-review.md)

The original pilot left no room to improve on four correct answers. This separate benchmark uses
four synthetic cases, each with two variants. Both variants ask the same question. Their ZIP members
differ in one CSV cell. Each archive contains a signed policy, a competing desk summary and three tables.
The correct answer changes with the evidence.

| Case | What changes | Reasoning the task requires |
| --- | --- | --- |
| `settlement` | Signature status on a tariff | Resolve the applicable revision, aggregate shipments and claims separately, apply block pricing and rank suppliers. |
| `downtime` | Approval of an overlapping maintenance window | Merge outages, exclude approved intervals, deduct daily grace and apply the cap. |
| `dispatch` | Receipt time of a replacement transfer | Resolve revisions at a cutoff, reconcile both depots and round replenishment to whole cases. |
| `mandate` | Signature on a cancellation | Resolve authority, effective dates and ties. Escalate a conflict that the records cannot settle. |

## Verify the fixtures offline

These commands require Python 3.10+ and the .NET 10 SDK. They send no model requests.

```powershell
python -I examples/conflicting-evidence/build_fixtures.py --check
python -I build/test_team_pilot.py
dotnet test tests/SimpleAgent.Tests -c Release --filter FullyQualifiedName~ConflictingEvidenceTests
```

The [builder](../examples/conflicting-evidence/build_fixtures.py) checks the single-cell change and the
bytes of the committed archives and manifest. Omit `--check` to rebuild them. The
[integration tests](../tests/SimpleAgent.Tests/Integration/ConflictingEvidenceTests.cs) use scripted
model turns to open the files and run one SQLite query per family through the real tools. The query
must produce both reference answers from their respective inputs. The tests verify solvability.
They cannot tell whether a model will find the right query or choose the right policy.

## Plan a comparison

Build the CLI in Release and complete [GAIA setup](../Readme.md#evaluate-a-gaia-split) once. Run the
following checks from the repository root in the prepared Python environment. The local scorer must
accept each reference and reject the other variant's answer. No API key is needed for these checks.

```powershell
dotnet build src/SimpleAgent -c Release
python -I build/team-pilot.py --suite conflicts
python -I build/team-pilot.py --suite conflicts --family mandate --rounds 1 --max-requests 32
```

The [runner](../build/team-pilot.py) uses `gpt-5.4-mini` with web access disabled. Each task and mode
runs in a separate process with up to eight turns and eight HTTP requests. The team reserves the last
turn for review. In round one, the single agent goes first on variant A and the team goes first on B.
Round two reverses task order and swaps which mode goes first on each task.

| Scope | Tasks × modes × rounds | Maximum provider requests |
| --- | --- | ---: |
| One family, one round | 2 × 2 × 1 | 32 |
| All families, one round | 8 × 2 × 1 | 128 |
| All families, two rounds (default) | 8 × 2 × 2 | 256 |

For a **paid** comparison, add `--live` and an explicit `--max-requests` total to the selected command.
The runner refuses to start if the plan exceeds that ceiling. The ceiling does not specify a monetary
cost. The original four-task pilot remains the default without `--suite conflicts`.

Each run needs a fresh output directory. Use `--output` to override `obj/conflict-pilot`. Keep full
reports and logs private. A failure stops the comparison without retries. Do not select only successful
runs from an incomplete batch.

## Read the results

After a complete two-round run, recompute the report offline. For smaller runs supply the same
`--family` and `--rounds` used to generate the summary.

```powershell
python -I build/team-pilot.py --suite conflicts --analyze obj/conflict-pilot/summary.jsonl
```

- `correct / tasks` counts correct final answers per mode across the selected rounds.
- `both_correct / pairs` counts families solved on **both** variants in the same round. Getting just
  one variant right can mean that the agent ignored the change.
- `gains` lists round and task IDs where the team alone was correct. `regressions` lists the reverse.
  Equal totals can hide a regression.
- `model_turns`, `response_tokens`, `elapsed_ms` and `tool_errors` are sums per mode. A missing measurement
  leaves the corresponding total unknown.

Use the full schedule for a decision. Look for higher accuracy and more fully solved pairs with no
regressions before considering broader trials. The four families are public examples and the two
variants are correlated. Treat their scores as exploratory. A major release still needs independent
validation on unseen tasks.
