# Evidence across files and archives

[README](../../Readme.md) · [All examples](../agent-tools.md#tool-calls-in-action) · [GAIA setup](../gaia.md)

- [Find evidence across opened documents](#find-evidence-across-opened-documents)
- [Open selected files from a ZIP](#open-selected-files-from-a-zip)
- [Follow a chain of references across files](#follow-a-chain-of-references-across-files)

Run commands from the repository root after [setting your API key](../getting-started.md#ask-a-live-question).

## Find evidence across opened documents

How much did parcel PKG-214 exceed its carrier's weight limit? The dispatcher recorded the weight in pounds in a text file. The carrier published its limit in grams in a PDF. Both files also mention another parcel. [Download the sample ZIP](../../examples/evidence-search/parcel.zip)

```powershell
dotnet run --project src/SimpleAgent -- ask "For parcel PKG-214, open the packing slip and carrier terms. Use evidence_find to quote its weight and limit together, then unit_convert and calculator to find the excess in grams. Round the answer to two decimal places." --file examples/evidence-search/parcel.zip --no-web
```

The screenshot shows excerpts from a live run with that prompt. A literal search for `PKG-214 weight limit` found nothing. Searching for the shared identifier `PKG-214` returned both sources in one call. Line 4 of the packing slip gives **2 lb** and page 1 of the carrier terms gives **900 g**. The converter returned **907.18474 g**. The calculator subtracted the limit, giving **7.18 g** excess after rounding. This run took five model turns and 9,165 reported tokens.

![Live inspector showing the cited packing-slip line and carrier PDF page for PKG-214, the conversion from pounds to grams and the calculator subtraction.](../evidence-search.png)

`evidence_find(query)` searches the eligible documents available at the start of the model turn. It can search an attached TXT, Markdown or selectable-text PDF, eligible ZIP members opened with `archive_open`, and PDFs opened with `open_document`. Each result identifies the document and its one-based line or physical page. Search is literal and case-insensitive, collapses whitespace and accepts 1–80 characters after normalization. The inspector reports the total matching locations and returns up to five quotes of up to 180 characters each. Each line or page contributes at most one quote. Each matching file gets a turn before any file contributes a second quote. PDF excerpts share the task's 4,096-character PDF allowance.

### Comparison with v0.27.0

Both versions ran the same two locally authored GAIA-style questions with `gpt-5.4-mini`, web access disabled, up to eight model turns per task and sixteen requests per batch. The official scorer accepted **2/2 answers on each version**. [Questions and expected answers](../../examples/evidence-search/metadata.jsonl)

| Task | v0.27.0 answer | Feature answer | Model turns, baseline → feature | Responses tokens, baseline → feature |
| --- | ---: | ---: | ---: | ---: |
| Binding lead time for PO-1842 after the signed amendment | 15 days | 15 days | 5 → 4 | 8,687 → 7,152 |
| Excess weight of PKG-214 over its carrier limit | 7.18 g | 7.18 g | 8 → 6 | 15,917 → 11,671 |

In both ordinary feature runs the model chose `read_file` and `pdf_search` to gather evidence. The shorter runs therefore do not measure a gain from `evidence_find`. After the comparison, the ZIP-open receipt was updated to mention the new search. The separate demonstration above explicitly requested it. [Order and signed amendment](../../examples/evidence-search/purchase-order.zip) · [Packing slip and carrier terms](../../examples/evidence-search/parcel.zip)

To repeat the two-task comparison, activate the [scoring environment](../gaia.md#evaluate-a-gaia-split) and choose unused output paths.

```powershell
$env:SimpleAgent__Model = "gpt-5.4-mini"
$env:SimpleAgent__MaxTurns = "8"
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/evidence-search/metadata.jsonl --limit 2 --max-requests 16 --no-web --output obj/evidence-answers.jsonl --report obj/evidence-report.jsonl
```

## Open selected files from a ZIP

A dispatch team needs to count the shipments that qualify for compensation. The effective date and delay threshold are in a PDF. The shipment records are in a separate CSV inside the same ZIP. Run the example from PowerShell with a live API key:

```powershell
$env:SimpleAgent__MaxTurns = '8'
dotnet run --project src/SimpleAgent -- ask --file examples/archive-reader/dispatch-claims.zip --no-web "Using the compensation policy in the attached dispatch package, how many shipments meet both its effective date and its delay threshold? Give only the count."
```

![Live console trace showing archive_open opening policy/terms.pdf as zip1 and data/dispatch.csv as zip2.](../archive-reader.png)

The inspector prints `ZIP entry` when the agent lists a filename and `Opened` when it successfully opens a member. In this run the agent read the PDF and applied both thresholds to the CSV. Shipments S02, S04 and S06 qualified.

### Comparison with v0.15.0

Both releases received the same two locally authored GAIA Level 2-style tasks, the same ZIP files, the same model (`gpt-5.4-mini`) and an eight-turn limit per task. Hosted web search was disabled. The GAIA scorer checked the final answers against the bundled answer key.

| Task | v0.15.0 | v0.16.0 | Evidence used in v0.16.0 | Model requests | Local calls | Reported tokens |
| --- | --- | --- | --- | ---: | ---: | ---: |
| Which region gained the most net sales over 2023 using the approved release? | Empty prediction | East | The release note identified `releases/ledger-B.xlsx` as approved. Compared with `archive/2023.csv`, East gained 33,400. | 8 | 10 | 10,878 |
| How many shipments meet the policy's date and delay thresholds? | Empty prediction | 3 | `policy/terms.pdf` specified June 1, 2024 and 45 minutes, both inclusive. Three rows in `data/dispatch.csv` met both conditions. | 8 | 9 | 10,715 |

The score went from **0/2 to 2/2** on these examples. v0.15.0 tried to load each ZIP as UTF-8 text and failed before its first model request. The archive run used 16 requests and 21,593 reported tokens in total. To repeat the comparison, keep a checkout of v0.16.0 or later for the fixtures. When running v0.15.0, point `--dataset` at the absolute path to that checkout’s `metadata.jsonl`. Keep the eight-turn setting above and choose a fresh output filename for each run.

```powershell
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/archive-reader/metadata.jsonl --limit 2 --max-requests 16 --no-web --output archive-answers.jsonl
```

## Follow a chain of references across files

The [three original GAIA-style tasks](../../examples/long-workflows/metadata.jsonl) each start with a ZIP containing more readable files than the six allowed opens. The next filename depends on a previous lookup or calculation. Selecting every revision can exhaust the allowance before the decisive document is available.

| Task | Evidence to follow | Expected answer |
| --- | --- | --- |
| Night roster | The signed release selects a station and revision. Follow the shift to an operator, a clock log and a grade. The Berlin clock change leaves 210 elapsed minutes. Deduct the 25-minute break. | `Vega, 185` |
| Freight invoice | Sum cleared lines by ID. K17 has 15 pieces across two lines. Use its slip and tariff, convert 40 net pounds to kilograms, multiply by 3.75 and add 8.50 before rounding. | `K17, 76.54` |
| Branch rebate | Aggregate sales and refunds separately by outlet. Pool the adjusted balances by branch and apply schedule F to Juniper's 840 units. | `Juniper, 84` |

Run the [offline integration tests](../../tests/SimpleAgent.Tests/Integration/LongWorkflowTests.cs) without an API key. They script the model turns and exercise the real archive readers, SQL engine, time zone rules, conversion and arithmetic. They check intermediate values across 11–14 requests per task. The [fixture builder](../../examples/long-workflows/build_fixtures.py) reproduces the bundled ZIPs with the Python standard library.

```powershell
dotnet test tests/SimpleAgent.Tests -c Release --filter FullyQualifiedName~LongWorkflowTests
```

For a live comparison, complete the [GAIA setup](../gaia.md#evaluate-a-gaia-split) and choose fresh output names on each run. The model chooses its own actions and can read small files during the open call.

```powershell
$env:SimpleAgent__MaxTurns = '10'
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/long-workflows/metadata.jsonl --limit 3 --max-requests 30 --no-web --output long-answers.jsonl --report long-report.jsonl
```

### Live results on these three tasks

The official scorer accepted **0/3** predictions on the original code (`f7be01c`) and **3/3** in the last run. Both batches used `gpt-5.4-mini`, ten turns per task, a 30-request cap and web access disabled. The tasks were used during development. These results cover a small local example set and do not estimate performance on the official GAIA split.

| Last run | Model turns | Local calls | Tool errors | Reported tokens | Prediction |
| --- | ---: | ---: | ---: | ---: | --- |
| Night roster | 9 | 8 | 0 | 27,533 | Vega, 185 |
| Freight invoice | 10 | 9 | 0 | 26,254 | K17, 76.54 |
| Branch rebate | 5 | 9 | 1 | 11,253 | Juniper, 84 |

The roster originally ended with a failed literal check. The freight and rebate tasks exhausted their six opens before obtaining the applicable rules. In the last batch, the rebate run still attempted a seventh file, but the correct schedule was already open.

Scores varied during development. The six intermediate batches scored 0/3, 1/3, 1/3, 3/3, 1/3 and 2/3 in order. The fourth and fifth used identical code. In the 2/3 run the freight answer included a simulated calculator call alongside the correct amount. Only the freight task reached the reserved answer turn in the final batch. It also took a different sequence of actions, so the change in score cannot be attributed to answer formatting alone.
