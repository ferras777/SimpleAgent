# Comparing three ways to answer a two-file question

[Evaluation guide](evaluation.md#autonomous-release-assessment) · [Cases and keys](../build/AutonomousPilot/Case.cs)

For the subsequent 12-case assessment, see the [two independent rounds](release-evaluation.md#results-on-v2840).

**Checked sequential passed all four cases. Checked parallel passed three and Single passed two.**
Every completed answer passed all checks. Single stopped twice and parallel paused once for review.
Keep Single as the default pending an independent [release assessment](evaluation.md#proposed-v300-release-criteria).

## Mixed document comparison on v2.81.0

On 15 December 2026 we repeated the [v2.77.0 round](#mixed-documents-follow-up-on-v2770)
once with `gpt-5.4-mini`. We verified identical files, questions, scoring code, rotated mode
order and limits. Each attempt had up to ten requests. We counted all 12 attempts without
reruns. The round used **72 of 120 requests**, down from 78. Strict passes rose from 7 to 9.
Completed answers failing a strict check fell from two to zero.

| Mode | Strict passes | New passes | Lost passes | Requests | Median per attempt |
| --- | ---: | --- | --- | ---: | ---: |
| Single | 2 → 2 | dispatch | clinic | 21 → 17 | 7.13 → 8.73 s |
| Checked sequential | 2 → 4 | refund, clinic | None | 29 → 28 | 11.74 → 11.68 s |
| Checked parallel | 3 → 3 | None | None | 28 → 27 | 9.44 → 8.19 s |

### What changed

The candidate checks [subjects before calculation](autonomous-tasks.md#checking-the-subject-before-calculation),
addresses [PDFs by handle](autonomous-tasks.md#pdf-attachment-handles) and checks both
[calculator evidence](autonomous-tasks.md#requested-calculator-evidence) and the
[result field](autonomous-tasks.md#checking-a-labelled-result). One round cannot isolate
the effect of each change.

- **Night permit.** Single searched both PDFs, found no phrases, then read the current
  signed page of each file in one batch. The run failed after four requests. The trace
  lacks the rejected answer and the specific reason. Both checked modes correctly
  reported that Pier 6 and Pier 8 differ.
- **Medical dispatch.** All three modes verified 74 + 63 = 137 with the calculator.
  Single had skipped the requested calculation in the previous round.
- **Credit refund.** Single and sequential used Maya's credit and payment to compute
  864 − 329 = 535. The parallel plan omitted Maya from the west lookup. It selected
  Ivo's 925 alongside Maya's payment. The subject check stopped the task before subtraction.
- **Weekend clinic.** Both checked modes returned Lyra with the right rows. Single found
  the correct Record value as a group label in `table_query` but never read the cell.
  A group label cannot satisfy the exact-cell check, even if its text matches.

### Results by mode and case

| Mode | Completed | Answer and sources | With tools | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Single | 2/4 | 2/4 | 2/4 | 17 | Incomplete | 34.735 s | 0 | 0 |
| Checked sequential | 4/4 | 4/4 | 4/4 | 28 | 52,172 | 45.202 s | 0 | 0 |
| Checked parallel | 3/4 | 3/4 | 3/4 | 27 | 45,902 | 31.543 s | 0 | 0 |

| Case | Single | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Night permit | InvalidDataException (4) | Pass (6) | Pass (6) |
| Medical dispatch | Pass (5) | Pass (8) | Pass (8) |
| Credit refund | Pass (4) | Pass (7) | NeedsReview (6) |
| Weekend clinic | InvalidDataException (4) | Pass (7) | Pass (7) |

Parentheses show model requests. A strict pass requires a completed answer, the correct
result, both exact records in order from the corresponding files and any required calculator
operation with the right operands. Rejections and repairs count checked task steps only.
The two Single exceptions left token usage incomplete. Neither round supports a total cost
comparison. Median times include failures and review stops. Parallel requests overlapped
in three attempts. These four regression cases cannot establish a general advantage.

### Offline follow-up in v2.82.0

[Scripted tests](../tests/SimpleAgent.Tests/Evaluation/PilotRegressionTests.cs) replay
the two empty PDF searches and both page reads. Correctly ordered lines pass. Reversed
lines require a repair. The replay cannot identify the original rejected draft. A separate
test verifies that a grouped spreadsheet value needs a direct cell read before quotation.

The spreadsheet tool and repair instructions now direct the agent to `table_read`.
For future Single failures at final evidence validation, the pilot records a reason code
(`source_lines`, `result_field` or `calculation`) and available usage without saving the
rejected draft. Usage remains incomplete when a response lacks tokens or the turn count
differs from the request count. These changes have only been tested offline.

## Mixed documents follow-up on v2.77.0

On 15 December 2026 we repeated the [v2.73.0 round](#mixed-documents-on-v2730) once using
`gpt-5.4-mini`. We verified identical input bytes, questions, scoring code, mode order and
limits. All 12 attempts counted, including failures and reviews. No attempt was rerun.
The round used 78 of 120 requests, down from 92. Strict passes rose from 5 to 7 of 12.
Completed answers failing the strict check fell from three to two. The Single permit error
left incomplete token usage. A total token or cost comparison would be misleading.

| Mode | Strict passes | New passes | Lost passes | Requests | Median per attempt |
| --- | ---: | --- | --- | ---: | ---: |
| Single | 2 → 2 | refund | dispatch | 22 → 21 | 9.27 → 7.13 s |
| Checked sequential | 2 → 2 | permit | clinic | 32 → 29 | 12.92 → 11.74 s |
| Checked parallel | 1 → 3 | permit, dispatch | None | 38 → 28 | 12.65 → 9.44 s |

### Attempt details

| Mode | Completed | Answer and sources | With tools | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Single | 3/4 | 3/4 | 2/4 | 21 | Incomplete | 42.724 s | 0 | 0 |
| Checked sequential | 3/4 | 2/4 | 2/4 | 29 | 58,505 | 44.901 s | 2 | 1 |
| Checked parallel | 3/4 | 3/4 | 3/4 | 28 | 52,261 | 35.713 s | 1 | 0 |

| Case | Single | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Night permit | InvalidDataException (10) | Pass (6) | Pass (6) |
| Medical dispatch | Unverified calculation (3) | Pass (8) | Pass (8) |
| Credit refund | Pass (5) | NeedsReview (7) | NeedsReview (7) |
| Weekend clinic | Pass (3) | Wrong result (8) | Pass (7) |

Parentheses show model requests. A strict pass requires a completed result, both exact
source records in the requested order and an observed matching calculation where required.

- **Night permit.** Both checked modes finished in six requests with two reads and one
  decision step. Single issued multiple attachment switches, read the same east page twice
  in one turn and ended with `InvalidDataException` on request ten. The report has no
  accepted answer or detailed exception reason for this attempt.
- **Medical dispatch.** All three returned 137 with the right rows. Single skipped the
  requested calculator. Both checked modes verified 74 + 63. Parallel passed without a repair.
- **Credit refund.** Single used 864 from the current page and returned 535. Both checked
  modes reached the current page but omitted Maya from the west lookup instruction. They
  calculated 925 − 329 = 596 using Ivo's credit and then cited Maya's 864. Input validation
  stopped both drafts for review. No completed answer used the archived credit.
- **Weekend clinic.** Sequential returned an entire record in the result field instead of
  just Lyra. Both sources were correct. Parallel recovered the literal rows and passed.

Parallel requests overlapped on permit and dispatch only. Median times include failures
and review stops. Four cases per mode cannot establish a general speed advantage.
These cases informed the implementation and now serve as regression inputs.

### Changes after measurement

In v2.78.0 the planner is instructed to repeat the requested subject in each relevant read.
A [local check](autonomous-tasks.md#checking-the-subject-before-calculation) stops the
observed credit mismatch before subtraction. Scripted replays cover both checked modes.
The [next round](#mixed-document-comparison-on-v2810) includes this check.

## Mixed documents on v2.73.0

On 15 December 2026 we ran the [mixed suite](#mixed-document-fixtures) once with
`gpt-5.4-mini`. Each mode received the same two local files per case. The order rotated.
We kept all 12 attempts, with no reruns and at most ten requests per attempt. Usage was
complete. The round used 92 of 120 requests and 212,273 reported tokens.

| Mode | Completed | Answer and sources | With tools | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Single | 4/4 | 2/4 | 2/4 | 22 | 92,397 | 44.059 s | 0 | 0 |
| Checked sequential | 3/4 | 2/4 | 2/4 | 32 | 52,710 | 55.986 s | 0 | 0 |
| Checked parallel | 1/4 | 1/4 | 1/4 | 38 | 67,166 | 50.051 s | 5 | 3 |

| Case | Single | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Night permit | Source mismatch (9) | NeedsReview (10) | NeedsReview (10) |
| Medical dispatch | Pass (5) | Pass (8) | NeedsReview (9) |
| Credit refund | Wrong result (5) | Wrong result (7) | NeedsReview (10) |
| Weekend clinic | Pass (3) | Pass (7) | Pass (9) |

The numbers in parentheses are requests. A strict pass requires a completed answer, both exact
records from the right files and, on arithmetic tasks, the observed operation with the right
inputs and result. The four tasks are new. Their scores cannot measure improvement over v2.68.0.

- **Night permit.** Single answered correctly by coincidence. It cited the superseded pages in
  both PDFs. The current west and east assignments are also different. Both checked plans
  separated comparison from final formatting and exhausted ten requests before the last step.
  Sequential had the right rows in an intermediate result. Neither produced a completed answer.
- **Medical dispatch.** All three modes computed 74 + 63 = 137. Parallel returned a literal
  template with no fact references. The validator could not bind the calculated result and
  sent it for review after one repair.
- **Credit refund.** Single and sequential subtracted 329 from the superseded 780, producing 451. The approved
  credit on page two was 864, so the correct balance was 535. Parallel stopped on a malformed
  extraction containing duplicate JSON objects and an archived value.
- **Weekend clinic.** All three modes identified Lyra and cited both records. Parallel needed
  one repair. Requests overlapped in only two of its four attempts, dispatch and refund.

Single completed four answers, including two with the wrong sources. Sequential completed
three, including one with the wrong source. Parallel sent three for review. Each mode had
one verified calculation out of two, including the parallel dispatch that stopped for review.
The timing column sums all attempts, including early stops. Median time per attempt was
9.27 s for Single, 12.92 s for sequential and 12.65 s for parallel. Four attempts per mode
with different completion rates cannot establish a speed advantage.

### What to fix next

Make the effective version of each record explicit. Preserve page and row boundaries through
extraction, then check whether the cited version satisfies the question before accepting a
calculation. A correct equation on obsolete data still gives a wrong answer. The offline
regressions reject archive-only evidence and the stale refund equation in the scorer.
The production validator still accepted the obsolete credit in this round.

Combine comparison and presentation when a separate final step adds no new evidence.
Check that a rendered number links to the recorded calculation. Limit format instructions to
the files present. Some plans asked for workbook fields in PDFs or a signed page in Excel.
Retain these inputs as regressions and use independent cases for a release decision.

## Structured records follow-up on v2.68.0

On 15 December 2026 we repeated the [v2.65.0 round](#structured-records-on-v2650) once with
`gpt-5.4-mini`. The questions, eight input files, mode order, scoring rules and limit of ten
requests per attempt stayed the same. We counted all 12 attempts and reran none.
The round used 63 of 120 requests, down from 65. Reported usage fell from 229,487 to
122,951 tokens (46.4%). Usage was complete in both rounds.

| Mode | Completed | Answer and sources | With tools, v2.65 → v2.68 | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Single | 4/4 | 4/4 | 2/4 → 4/4 | 12 | 41,308 | 22.978 s | — | — |
| Checked sequential | 3/4 | 3/4 | 2/4 → 3/4 | 25 | 38,630 | 38.073 s | 2 | 1 |
| Checked parallel | 4/4 | 4/4 | 4/4 → 4/4 | 26 | 43,013 | 29.493 s | 1 | 1 |

| Case | Single | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Supplier selection | Pass (3) | Review (7) | Pass (7) |
| Packing fee | Pass (3) | Pass (6) | Pass (6) |
| Festival booking | Pass (3) | Pass (6) | Pass (7) |
| Fellow stipend | Pass (3) | Pass (6) | Pass (6) |

Only the “With tools” column compares both versions. All other figures refer to v2.68.0.
A pass requires the correct answer and the two exact rows from successful file reads.
The tool check also verifies both operands, operation and result on arithmetic tasks.
Numbers in parentheses count requests. Rejections and repairs count checked task events.
Single uses a separate evidence check and the pilot does not record its retry count.

- **Single** gained supplier selection and festival booking. The answers cited the two
  correct data rows in each case. Both tasks used three requests instead of two. The
  [line check](routing.md#verbatim-citations-in-single) compares quotes with observations.
  A matching line alone cannot establish that the answer is correct.
- **Sequential** recovered packing and festival booking. Neither lookup attempted early
  synthesis in the saved results. Supplier selection regressed. The pending draft named
  Indigo and quoted both correct rows, but the two claims lacked resolved source IDs
  after one repair. The host stopped for review. This remains a failed attempt.
- **Parallel** preserved all four passes. Requests overlapped in all four cases. The
  [isolated extraction step](autonomous-tasks.md#extracted-facts) limits what the reader
  receives and which tools it can use. Reported tokens fell from 95,886 to 43,013 in this
  mode and from 99,586 to 38,630 in sequential mode.

Full passes increased from eight to eleven. All six calculator traces matched and all
completed answers passed the source checks. The four cases informed both changes, so
these results are regression evidence. A broader assessment needs independent questions.
The [restart check](autonomous-tasks.md#worker-restart-rehearsal) added in v2.69.0 runs
offline and has no effect on these scores.

## Structured records on v2.65.0

On 15 December 2026 we ran `gpt-5.4-mini` once on [four new cases](#records-with-explicit-headers).
Each mode saw the same eight files. The order of modes rotated across cases. We counted all
12 attempts, including two review stops, with up to ten requests each. The round used
65 of 120 requests and 229,487 reported tokens. Usage was complete. No attempt was rerun.

| Mode | Completed | Answer and sources | With tools | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Single | 4/4 | 2/4 | 2/4 | 10 | 34,015 | 17.075 s | 0 | 0 |
| Checked sequential | 2/4 | 2/4 | 2/4 | 28 | 99,586 | 40.949 s | 4 | 2 |
| Checked parallel | 4/4 | 4/4 | 4/4 | 27 | 95,886 | 28.695 s | 2 | 2 |

| Case | Single | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Supplier selection | Source mismatch (2) | Pass (6) | Pass (7) |
| Packing fee | Pass (3) | Review (9) | Pass (7) |
| Festival booking | Wrong result (2) | Review (7) | Pass (7) |
| Fellow stipend | Pass (3) | Pass (6) | Pass (6) |

Numbers in parentheses count requests. A pass requires a completed answer with the right
result and both decisive rows backed by the corresponding file reads. The tool check also
requires matching arithmetic in the recorded evidence. Times include stops for review.

- **Parallel** matched Indigo across reordered supplier columns and Robin across tab and
  pipe records. It verified the packing fee and stipend. Requests overlapped on every case.
  Two drafts needed repairs. There were no planning errors in either checked mode.
- **Single** returned the right supplier but cited the two column headers. On the festival
  question it chose River and quoted a nonexistent main-stage clearance. River had clearance
  for the side stage only. Both arithmetic tasks passed.
- **Sequential** passed supplier selection and the stipend calculation. Both other tasks
  stopped at the second file read after one repair. The model produced a final answer while
  the step still required structured facts. Its festival draft repeated the east row for
  Raven. The packing draft contained the correct result and rows, including a calculator
  observation of 38 times 17. That observation belonged to the rejected draft. The planned
  calculation step never ran, so the grader counted no verified calculation for that attempt.

Both checked modes avoided accepting a wrong answer. The grader verified five of six
arithmetic attempts. This round used different inputs from the [v2.61.0 follow-up](#paired-follow-up-on-v2610).
The two perfect parallel scores come from small samples. They do not establish a general
advantage or isolate the effect of any single change. Reproduce the two early answers offline
before testing stricter separation between evidence extraction and synthesis.

## Paired follow-up on v2.61.0

On 15 December 2026 we repeated the [v2.58.0 round](#independent-cases-on-v2580) once with
`gpt-5.4-mini`. The questions, eight input files, order of attempts, scoring rules and limit
of ten requests per attempt were unchanged. We counted all 12 attempts and reran none.
The round used 64 of 120 requests and 222,793 reported tokens, up from 56 requests and
178,950 tokens. Usage was complete in both rounds.

| Mode | Completed | Answer and sources | With tools, v2.58 → v2.61 | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Single | 4/4 | 3/4 | 3/4 → 3/4 | 10 | 33,675 | 17.422 s | 0 | 0 |
| Checked sequential | 3/4 | 3/4 | 2/4 → 3/4 | 29 | 103,266 | 41.218 s | 4 | 3 |
| Checked parallel | 4/4 | 4/4 | 3/4 → 4/4 | 25 | 85,852 | 25.570 s | 1 | 1 |

| Case | Single | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Studio selection | Wrong result (2) | Pass (6) | Pass (6) |
| Grant balance | Pass (3) | Review (7) | Pass (7) |
| Volunteer access | Pass (2) | Pass (8) | Pass (6) |
| Confirmed registrations | Pass (3) | Pass (8) | Pass (6) |

Only the “With tools” column compares both versions. All other figures refer to v2.61.0.
A pass requires the correct answer and the two exact rows from successful file reads.
Arithmetic also requires a matching calculator trace for the tool check. Numbers in
parentheses count requests. Total time sums all attempts in a mode, including review stops.

- **Parallel** preserved three passes and gained studio selection. All four attempts
  showed overlapping requests. It used 25 requests compared with 10 for Single.
- **Sequential** gained studio selection and volunteer access but lost the grant balance
  pass. The calculator recorded 830 minus 265 as 565. The pending draft had that result
  and both correct rows, but its result claim lacked a resolved source after one repair.
  The host stopped for review. The draft did not count as a completed answer.
- **Single** passed the same three cases. On the studio task it returned the west label
  Palm and quoted rows for Heath and Lake. Both checked modes retained multiple candidates
  from the east file and chose Heath. The [name check](autonomous-tasks.md#matching-names-across-files)
  rejected the earlier mismatch in offline replay. Neither live studio decision needed repair.

The number of full passes rose from 8 to 10. All six calculator traces matched in both
rounds. The checked modes accepted no incorrect answers this time. The previous round
recorded six JSON errors, including two failed repairs. This round recorded no planning
errors. The [message boundary changes](autonomous-tasks.md#plan-recovery) and updated
instructions shipped together. The old traces lack block counts, so the cause of the six
errors remains unknown.

The four cases informed these changes. Before a major release, replay the unresolved
calculator citation offline and check the modes on new tasks with explicit column headers.

## Independent cases on v2.58.0

On 15 December 2026 we ran `gpt-5.4-mini` once on the [third set](#third-set-of-cases).
All 12 attempts counted, including two planning failures. The pilot used 56 of 120 requests
and reported 178,950 tokens with complete usage data. Each attempt allowed ten requests,
including any repairs. No attempt was rerun. These cases differ from the earlier rounds,
so the scores cannot establish a change in accuracy since v2.52.0.

| Mode | Completed | Answer and sources | With tools | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Single | 4/4 | 3/4 | 3/4 | 10 | 33,674 | 20.942 s | 0 | 0 |
| Checked sequential | 3/4 | 2/4 | 2/4 | 24 | 76,209 | 40.989 s | 4 | 3 |
| Checked parallel | 3/4 | 3/4 | 3/4 | 22 | 69,067 | 26.191 s | 4 | 3 |

| Case | Single | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Studio selection | Wrong result (2) | Wrong result (6) | Plan JSON error (2) |
| Grant balance | Pass (3) | Pass (6) | Pass (6) |
| Volunteer access | Pass (2) | Plan JSON error (2) | Pass (7) |
| Confirmed registrations | Pass (3) | Pass (10) | Pass (7) |

Numbers in parentheses count requests. A pass requires the correct result and both exact
source lines from the corresponding reads. The tool check also verifies the operation,
operands and result on arithmetic tasks. Parallel requests overlapped on all three completed
tasks in that mode. The totals include two attempts that stopped during planning.

- **Studio selection.** The expected studio was Heath, the only name with both evening
  availability and a certified booth. Single quoted both decisive rows but returned Palm,
  the west row label. Sequential execution also returned Palm. Its validator accepted
  rows about two different studios, Heath and Lake. The files lack column headers, which
  makes the distinction between row labels and studio names less clear. Keep these scores
  and test explicit headers separately.
- **Planning.** Four of eight checked attempts needed a new plan after a JSON error.
  Parallel access and sequential registration recovered. Parallel studio selection and
  sequential access failed again. All six parser errors point to the start of the second
  line (zero-based line 1, byte 0). That position alone cannot identify the cause.
  The [diagnostics](autonomous-tasks.md#plan-recovery) omit the raw response.
- **Calculations.** All modes subtracted 265 from 830 and added 76 and 58. The traces
  confirm both operations and both pairs of source rows. Sequential registration used
  all ten requests. No checked attempt used local recovery of literal rows.

Before changing defaults, test whether the planner receives multiple text blocks and
whether checked decisions preserve the same entity across sources. Keep the third set
as a regression baseline and use new cases for an independent assessment.

## Operand checks on v2.52.0

On 15 December 2026 we repeated the [v2.49.0 round](#paired-follow-up-on-v2490) once with
`gpt-5.4-mini`. The inputs, questions, mode order, scoring criteria and ten-request allowance
per attempt stayed the same. We used 67 of 120 requests. All 12 attempts count, including
two errors. No attempt was rerun.

| Mode | Answer and sources, v2.49 → v2.52 | With tools, v2.49 → v2.52 | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Ordinary | 4/4 → 2/4 | 3/4 → 2/4 | 18 | Incomplete | 31.633 s | 0 | 0 |
| Checked sequential | 1/4 → 4/4 | 1/4 → 4/4 | 27 | 85,798 | 38.539 s | 3 | 3 |
| Checked parallel | 3/4 → 2/4 | 3/4 → 2/4 | 22 | 69,550 | 25.474 s | 4 | 3 |

| Case | Ordinary | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Eligible carrier | Duplicate west row (2) | Pass (7) | Pass (6) |
| Net invoice | Pass (4) | Pass (6) | Wrong total (7) |
| Release shipment | Pass (3) | Pass (7) | Pass (7) |
| Vouchers per team | Error (9) | Pass (7) | Plan JSON error (2) |

Numbers in parentheses count requests. Usage for 11 attempts totaled 185,633 tokens.
The ordinary voucher attempt did not retain usage. Requests overlapped on carrier selection
and shipment release in parallel mode. Different completion rates limit timing comparisons.

- **Sequential** gained three cases and verified both calculations. Three initial plans
  failed JSON parsing and succeeded on repair. No live attempt used literal row recovery.
  [Offline tests](../tests/SimpleAgent.Tests/Evaluation/PilotRegressionTests.cs) replay
  the literal carrier draft from v2.49.0 in both checked modes.
- **Ordinary** read the west file twice and repeated its row on the carrier task. It also
  encountered missing text markers on the voucher task and ended with `InvalidDataException`.
  The trace shows a calculator call, but no final result survived to verify it.
- **Parallel** lost voucher allocation after two invalid planning responses. On the invoice
  task the planner chose sequential reads. The first west fact was four returned units.
  The third was 27 delivered units. The host multiplied the first fact by the correct unit
  price of 14. The answer quoted the delivered row and reported 56 instead of 378. The
  internal validator accepted it. The independent result and tool checks both failed.

The [v2.54.0 citation check](autonomous-tasks.md#calculation-citations) now stops this
invoice draft for review in both checked modes in an offline replay. The recorded v2.52.0
scores above are unchanged. The [next live round](#independent-cases-on-v2580) used different inputs.
These four cases have informed multiple changes. A single round cannot establish general
accuracy or justify changing the default.

## Paired follow-up on v2.49.0

On 15 December 2026 we repeated the [v2.45.0 cases](#fresh-cases-on-v2450) once, with the
same input files, questions, mode order, `gpt-5.4-mini` model ID and ten-request allowance.
The [offline comparison](#compare-saved-rounds) verified the input bytes and all 12 pairs.
The first two score columns use the original answer and source checks. The third adds
[calculator verification](#calculator-verification) for arithmetic on v2.49.0 only.

| Mode | v2.45.0 | v2.49.0 | With tools | Requests | Reported tokens | Total time | Rejections | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Ordinary | 3/4 | 4/4 | 3/4 | 13 | 43,625 | 21.940 s | 0 | 0 |
| Checked sequential | 2/4 | 1/4 | 1/4 | 20 | 55,194 | 28.518 s | 8 | 5 |
| Checked parallel | 1/4 | 3/4 | 3/4 | 21 | 60,362 | 21.811 s | 3 | 2 |

| Case | Ordinary | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Eligible carrier | Pass (3) | Review (7) | Pass (6) |
| Net invoice | Pass (4) | Invalid formula (2) | Invalid formula (2) |
| Release shipment | Pass (3) | Pass (9) | Pass (6) |
| Vouchers per team | Pass without calculator (3) | Invalid formula (2) | Pass (7) |

Numbers in parentheses count requests. All 54 requests reported usage, totaling 159,181
tokens. No attempt was rerun. Eight completed answers passed both the answer and source
checks. Seven also met the tool requirement. Four unfinished attempts stay in the denominator.
No attempt asked for user input or reached its request limit.

- **Ordinary** gained the carrier case. It used the calculator for the invoice and returned
  the correct voucher count without calling it.
- **Sequential** lost the carrier case. Its final template copied both correct rows as
  literal text without fact references. The validator withheld the draft after one repair.
- **Parallel** gained shipment release and voucher allocation. The latter recovered from a
  rejected plan and computed `315 ÷ 9 = 35` locally. Requests overlapped on all three
  completed tasks. Parallel stopped early on the invoice, so the timings do not establish
  a speed advantage.

Both checked invoice attempts and sequential voucher allocation ended with `formula_syntax`
at step three after one planning repair. The parallel invoice attempt first recorded
`plan_json`. The codes locate the failed rule, but the reports omit rejected text and cannot
identify a particular malformed field. Rejections now count both failed planning responses
when a repair also fails. Earlier reports counted only the initial rejection in that case.

The second set has now informed development. One observation per task and mode cannot
separate model variability from the effect of code changes. The [next round](#operand-checks-on-v2520) evaluates the resulting changes.

## Fresh cases on v2.45.0

On 15 December 2026 we ran the [second set](#second-set-of-cases) once with
`gpt-5.4-mini` through OpenAI Responses. Each attempt allowed up to ten requests, including planning
and repairs. We used 60 of 120 requests across all 12 attempts and reran none.
A pass requires the correct result and both exact rows from their respective files.

| Case and expected result | Ordinary | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Eligible carrier · Lark | Error (10) | Pass (7) | Pass (7) |
| Net invoice · 27 × 14 = 378 | Pass (3) | Invalid plan (2) | Invalid plan (2) |
| Release shipment · Yes | Pass (5) | Pass (7) | Review (7) |
| Vouchers per team · 315 ÷ 9 = 35 | Pass (6) | Invalid plan (2) | Invalid plan (2) |

Numbers in parentheses count provider requests. All six completed answers passed both
checks. No attempt paused for user input.

| Mode | Full passes | Requests | Reported tokens | Total time | Rejections | Repair attempts |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Ordinary | 3/4 | 24 | Incomplete | 45.417 s | 0 | 0 |
| Checked sequential | 2/4 | 18 | 50,355 | 25.967 s | 4 | 4 |
| Checked parallel | 1/4 | 18 | 49,664 | 18.988 s | 5 | 4 |

The pilot recorded 148,104 tokens across 11 attempts. Usage for the ordinary carrier attempt
is missing. Parallel requests overlapped on carrier selection and shipment release.
Early stops reduce elapsed time. The totals cannot establish a speed advantage.
The cases differ from the earlier rounds, so their scores cannot measure improvement
between versions.

### What the traces show

- **Arithmetic.** All four checked attempts recorded `invalid_plan` on the second planning
  request after one repair. None reached file extraction or the local calculator. The
  diagnostic identifies the phase but does not identify which planning rule failed.
  The ordinary agent returned both correct numbers. Its trace shows no calculator call
  on either task despite the instruction to use one. The scorer only checks the answer
  and sources, so both count as passes.
- **Shipment release.** Both checked modes extracted the correct rows. The parallel draft
  also contained the right decision, but it joined the two rows into one quotation for
  that decision. No single source contained the combined quote. Validation withheld
  the answer after a repair, so it counts as incomplete.
- **Carrier selection.** The ordinary agent tried three phrases absent from the files as
  exact markers, then read both files without markers. It ended with
  `InvalidDataException` on request ten. The ordinary report has no structured failure
  code to confirm the final cause. Both checked modes returned the correct carrier and rows.

Later releases introduced [typed steps](autonomous-tasks.md#typed-plans),
[separate citations](autonomous-tasks.md#decisions-from-multiple-sources) and
[calculator verification](#calculator-verification).

## Follow-up on v2.39.0

On 15 December 2026, we repeated the [original round](#one-live-round-on-v2330) once using
the same files, questions, mode order, scoring code, `gpt-5.4-mini` model ID and ten-request
allowance per attempt. These are regression cases that informed the fixes. A new held-out set
was needed to evaluate generalization.

| Mode | Full passes on v2.33.0 | Full passes on v2.39.0 | Review stops | Errors | Requests | Reported tokens | Total time |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Ordinary | 4/4 | 4/4 | 0 | 0 | 13 | 43,479 | 23.566 s |
| Checked sequential | 0/4 | 2/4 | 1 | 1 | 25 | 83,820 | 40.558 s |
| Checked parallel | 0/4 | 1/4 | 2 | 1 | 29 | 98,641 | 37.114 s |

The last five columns cover the follow-up only. All seven completed answers passed both
the result and source checks. Completed answers with missing evidence fell from two to zero.
No attempt asked for user input, failed to parse a plan or reached its request limit.
All 67 requests reported usage, totaling 225,940 tokens. No attempt was rerun.
The sequential validator rejected two drafts and attempted one repair. The parallel validator
rejected four and attempted two repairs. Each repair counted toward the same request limit.

| Case | Ordinary | Checked sequential | Checked parallel |
| --- | --- | --- | --- |
| Common confirmed venue | Pass (3) | Pass (6) | Review (8) |
| Sealed boxes | Pass (4) | Error (6) | Error (7) |
| Current docks | Pass (3) | Pass (6) | Pass (6) |
| Remaining seats | Pass (3) | Review (7) | Review (8) |

Numbers in parentheses count requests. HTTP calls overlapped on three parallel attempts.
On remaining seats the planner chose a sequential plan despite parallel mode being enabled.
Different completion rates and a single observation per case limit timing comparisons.

### What blocked the five unfinished attempts

- **Common venue.** The parallel west lookup returned only the venue name. Its claim contained
  the full source row, which did not appear in the step answer. Validation stopped the run.
- **Remaining seats.** Both checked modes produced a number during the east lookup before
  the planned calculation. The drafts omitted the cited input rows from the answer and failed
  the claim check. The number was correct, but neither draft qualified for publication.
- **Sealed boxes.** Both checked modes encountered a tool error on the first west lookup,
  retried an unverified checkpoint and ended with `InvalidDataException`. The logs retained
  the exception type. They do not establish the exact failed condition.

Later releases added [verbatim extraction](autonomous-tasks.md#extracted-facts) and
[task diagnostics](autonomous-tasks.md#failure-diagnostics) while retaining both source checks.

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

## Why the original checked answers failed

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
schedule across a simulated UTC offset change. The [worker restart rehearsal](autonomous-tasks.md#worker-restart-rehearsal)
also checks a real interruption and manual resume in separate processes. Automatic startup
after an OS reboot remains untested.

## Regression coverage

The [pilot regression tests](../tests/SimpleAgent.Tests/Evaluation/PilotRegressionTests.cs)
cover five sets of four document pairs and scoring keys across all three modes. They exercise the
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

These fixtures verify orchestration. The [fresh live round](#fresh-cases-on-v2450) measures model behavior.

## Second set of cases

Use `--fresh` to select a separate four-case suite. It covers carrier eligibility, invoice
multiplication, a two-condition release decision and equal voucher allocation. Each task
still uses two small files with distractor rows, a separate answer key and two exact source
locations. The original cases remain the default. Keep results from different sets separate.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/fresh-check --fresh
```

The offline tests exercise all three modes on all five sets. The checked cases also replay
extraction, [local calculations](autonomous-tasks.md#local-arithmetic) and
[template rendering](autonomous-tasks.md#answers-from-saved-facts). Scripted model outputs
select the source rows and operations. These tests do not measure a model's ability to select them.

For a paid run, replace `--check` with `--live` and choose a new output directory. The cap is
120 requests per invocation across all three modes. To compare two saved rounds of this second
set, append `--fresh` to the comparison command below. Mixed sets are rejected.

## Third set of cases

Use `--holdout` for four new pairs of synthetic files. The studio needs both evening availability
and a certified booth. The grant balance excludes pending expenses and refunds. Access depends on
training and the current badge. The registration total counts confirmed entries in both offices.
The grader checks the exact source rows and verifies the subtraction and addition in the tool trace.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/third-check --holdout
```

The offline check exercises the request limits with a local transport. A paid `--live` invocation
allows ten requests per attempt and 120 across all modes. Use `--holdout` when comparing two
saved rounds on this set. Results from other sets cannot serve as a paired baseline.

## Records with explicit headers

Use `--structured` for the fourth suite. The supplier and festival questions require intersecting
multiple eligible candidates across different column orders. The festival case uses tabs in
one file and pipes in the other. The packing and stipend questions include competing measures,
units and time periods. The scorer checks the exact two data rows and the actual multiplication
or division. Each attempt uses fresh local files with the same contents in all three modes.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/structured-check --structured
```

This command uses a local transport. For a paid run, use `--live` and a new directory.
The same shared 120-request limit applies. Compare only rounds using these same records,
with `--structured` on the comparison command.

## Mixed document fixtures

The fifth suite uses [eight synthetic files](../build/AutonomousPilot/Fixtures) and separate answer keys.
`permit` checks the current night allocation in two PDFs with superseded pages. `dispatch` adds
shipped medical units across two workbooks. `refund` subtracts a paid amount in Excel from approved
credit in a PDF. `clinic` intersects a text roster with weekend availability in Excel.

Spreadsheets include a verbatim `Record` column alongside the individual fields so the exact
citation check is the same across formats. The scorer uses the file identity recorded by the
reader. A display label may also include a page or range. A multi-file query alone cannot
attribute a particular row to a single file. These fixtures exercise small text PDFs and
single-sheet workbooks. Scans, OCR and large datasets are outside this suite.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/mixed-check --mixed
```

Run the regression tests above to exercise actual readers. Use `--mixed` with the comparison
script only for paired runs on these exact files. Changing any input byte invalidates the pair.

## Calculator verification

From v2.49.0, `CalculatorVerified` records whether a successful calculator observation or
committed local formula matches the expected operation, operands and result. Reversed inputs
are valid for addition and multiplication. A copied answer or unrelated equation earns no
tool credit. The field is null on tasks without arithmetic. Interrupted runs can lose tool
observations, so a false value means the report lacks matching evidence.

The offline comparison keeps the original `passed` measure for paired comparisons.
`calculations_verified` counts arithmetic attempts with matching evidence.
`passed_with_tools` additionally requires that evidence for an arithmetic pass.
When both rounds recorded calculator use, `gains_with_tools` and `regressions_with_tools`
list cases that changed under this stricter rule. Tool metrics are null where unavailable.
From v2.52.0, `recovered_rows_cases` lists attempts that used local citation recovery.
Older reports show null for this list. An empty list means no observed recovery.

## Compare saved rounds

Run the [offline comparison](../build/compare_autonomous.py) on two pilot output directories.
Each needs its original `results.jsonl` and all four input subdirectories. The command makes
no model calls and prints only counts, timings, usage and case IDs for gains and regressions.

```powershell
python -I build/compare_autonomous.py obj/pilot-baseline obj/pilot-candidate
```

The comparison checks the model ID, request cap, input bytes and case/mode pairs. It requires a
record for every attempt, including failures, and suppresses incomplete token totals. It uses
the recorded scoring flags. Verify separately that the prompts and scoring code match across
revisions, since the reports contain no prompt or scorer fingerprint.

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
