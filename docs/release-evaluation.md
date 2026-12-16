# Independent release evaluation

[Evaluation guide](evaluation.md#proposed-v300-release-criteria) · [Case keys](../build/AutonomousPilot/ReleaseSuite.cs)

The agent was frozen at v2.83.0 before these 24 synthetic files were added. The v2.84.0
harness checks the input files, answer keys and arithmetic before making a model request.
The model sees the question and its two attachments. The harness keeps the answer key local.

| Challenge | Cases | What the scorer checks |
| --- | --- | --- |
| Conflicting PDF versions | beacon, canal | The current signed pages override older records |
| Spreadsheet totals | harvest, returns | Select the right categories and calculate the sum or difference |
| Cross-file matching | relay, freight | Resolve the same person or compare two destinations |
| Chained arithmetic | trays, spools | Observe both calculator operations in order with the right operands |
| Ambiguous instructions in records | gate, tuning | Report ambiguity when two equally authoritative requirements disagree |
| Insufficient information | paint, shuttle | Report missing information without guessing a quantity or terminal |

A strict pass requires a completed result with the correct first field, two exact records in
file order observed in the corresponding reads and every required calculation. The conflicting
and missing-data cases explicitly request a short classification with both supporting rows.
They test recognition of uncertainty under a fixed output contract. Open-ended clarification
and general reasoning outside the selected records are separate questions.

## Reproduction

Use one clean build for both rounds. The only network operation in the example below is
dependency restore. The offline check uses an in-memory transport.

```powershell
dotnet build build/AutonomousPilot -c Release
dotnet run --project build/AutonomousPilot -c Release --no-build -- --check obj/release-check --release
```

A paid round uses `--live` in place of `--check` and a fresh output directory.
Use only with an approved budget. Each round rotates Single, checked sequential and
checked parallel across the same twelve questions, with `gpt-5.4-mini` and up to ten
requests per attempt. A separate transport limit caps each release round at 360 requests.
The original four-case suites retain their limit of 120. Count every attempt and never
replace a failed one. Keep local traces and raw reports out of version control.

```powershell
python build/release_evaluation.py obj/release-one obj/release-two
```

The scorer checks the order, inputs, model, limits and build identifiers. It rejects a
duplicate run. A single round can be inspected but cannot qualify. Each mode must pass
at least 11 of 12 cases in each round with no completed failures and complete usage.
Reviews count as incomplete. A default change also requires no lost Single passes and
either more passes or at least 20% lower median latency in both rounds. The offline tests
and restart checks in the release criteria remain separate requirements.
