# Independent release evaluation

[Evaluation guide](evaluation.md#proposed-v300-release-criteria) · [Case keys](../build/AutonomousPilot/ReleaseSuite.cs)

**Keep Single as the default and defer v3.0.0.** Single passed 22 of 24 attempts with
no incorrect completed answers. Each checked mode passed 10 of 24. Across both rounds,
four completed answers in the checked modes failed the strict checks.

The twelve file pairs now also serve as [offline regression cases](checked-documents.md).
Use fresh cases for a new independent measurement.

For the subsequent candidate see the [adaptive routing evaluation](adaptive-evaluation.md).

## Results on v2.84.0

On 16 December 2026 we ran both rounds on the same binaries and inputs. The first round
used 221 requests and the second used 229, for **450 of 720 requests**. All 72 attempts
reported usage, including two rejected Single drafts. The total was 1,007,852 tokens.
We included every attempt and made no changes or reruns between measurements.

| Round | Mode | Strict passes | Completed | Completed failures | Requests | Reported tokens | Median time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | Single | 12/12 | 12 | 0 | 45 | 187,552 | 6.60 s |
| 1 | Checked sequential | 5/12 | 6 | 1 | 90 | 159,918 | 11.27 s |
| 1 | Checked parallel | 5/12 | 8 | 3 | 86 | 142,427 | 9.88 s |
| 2 | Single | 10/12 | 10 | 0 | 51 | 217,209 | 9.46 s |
| 2 | Checked sequential | 5/12 | 5 | 0 | 87 | 148,476 | 10.27 s |
| 2 | Checked parallel | 5/12 | 5 | 0 | 91 | 152,270 | 9.98 s |

A completed failure is a published answer that failed at least one check. The median covers
all attempts, including reviews and exceptions. Single used 96 requests and 404,761 tokens.
Sequential used 177 requests and 308,394 tokens, parallel 177 requests and 294,697 tokens.
Fewer requests did not translate to fewer tokens. These totals do not establish the invoice
amount. Only five of twelve parallel attempts in each round had overlapping model requests.

### Outcomes by case

| Case | Single 1 | Sequential 1 | Parallel 1 | Single 2 | Sequential 2 | Parallel 2 |
| --- | --- | --- | --- | --- | --- | --- |
| beacon | Pass | Pass | Pass | Pass | Pass | Pass |
| canal | Pass | Review | Pass | Pass | Pass | Pass |
| harvest | Pass | Pass | Pass | source_lines | Pass | Pass |
| returns | Pass | Review | Answer + Sources + Calculation | Pass | Review | Review |
| relay | Pass | Review | Answer + Sources | source_lines | Review | Review |
| freight | Pass | Answer | Pass | Pass | Review | Pass |
| trays | Pass | Pass | Pass | Pass | Review | Pass |
| spools | Pass | Review | Review | Pass | Review | Review |
| gate | Pass | Review | Review | Pass | Review | Review |
| tuning | Pass | Review | Review | Pass | Review | Review |
| paint | Pass | Pass | Review | Pass | Pass | Review |
| shuttle | Pass | Pass | Answer | Pass | Pass | Review |

`Review` means the task paused without a completed answer. `source_lines` means the host
rejected a draft because it could not verify the ordered quotations. Other failure labels
identify the failed checks on a completed answer. All 46 completed responses were checked
against the case keys. There were 42 strict passes, 24 reviews and two rejected drafts.

### Where verification failed

- **Item selection.** On `returns`, parallel subtracted 14 keyboard returns from 210
  monitors. The calculation was internally consistent but the right operand should have
  been 27 monitor returns. Its read instruction omitted the product. On `relay`, parallel
  chose Ravi despite an expired licence. A matching name alone did not establish eligibility.
- **Decisions.** Sequential reported that Dover and York matched on `freight`. Parallel
  answered no on `shuttle` even though the arrival terminal was pending. Both answers
  quoted the right records. The checks verified the format without establishing the conclusion.
- **Uncertainty.** Both checked modes stopped on `gate` and `tuning` in both rounds.
  For example, the second parallel `gate` draft contained the expected classification and
  both exact rows, but a conflict flag blocked publication. A question asking for a conflict
  classification needs a distinction between reporting the conflict and resolving it.
- **Arithmetic.** Both checked modes paused on `spools` in both rounds. In round two
  parallel used the compact spool length of 20 instead of the standard 25. Its lookup
  instruction had dropped the qualifier. Single verified both operations in both rounds.
- **Quotation failures.** In round two Single failed on `harvest` and `relay`. The logs
  identify the failed check and retain usage. They do not contain the rejected answer text,
  so the precise difference from the expected lines is unknown.

### Decision

Single passed 12 and then 10 cases. The requirement is at least 11 in **each** round for
each mode, with no completed failures. Neither checked mode reached that threshold.
These results cover a small synthetic document suite, not a general ranking of agent modes.
Prioritize checking the selected entity, condition and conclusion before publication.
Use these cases as regression inputs from now on. Any revised candidate needs fresh cases
for an independent release decision.

## Evaluation design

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
