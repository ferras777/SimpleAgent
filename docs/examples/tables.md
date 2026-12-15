# CSV, Excel and JSON analysis

[README](../../Readme.md) · [All examples](../agent-tools.md#tool-calls-in-action) · [GAIA setup](../gaia.md)

- [Filter CSV rows and compare Excel regions](#filter-csv-rows-and-compare-excel-regions)
- [Join orders to carriers and count late deliveries](#join-orders-to-carriers-and-count-late-deliveries)
- [Query two worksheets with SQL](#query-two-worksheets-with-sql)
- [Query JSON records and join them to a CSV](#query-json-records-and-join-them-to-a-csv)
- [Read the last cell of a wide table](#read-the-last-cell-of-a-wide-table)
- [Inspect a task checkpoint](#inspect-a-task-checkpoint)
- [Compare two annual tables by region](#compare-two-annual-tables-by-region)

Run commands from the repository root after [setting your API key](../getting-started.md#ask-a-live-question).

## Filter CSV rows and compare Excel regions

From the repository root, ask a single question about the bundled Excel workbook.

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/gaia-tables/orders.xlsx --no-web "On the Orders sheet, which region has the largest total Units for orders with Status Shipped?"
```

After the [GAIA setup](../gaia.md), this command runs both original portfolio tasks and writes submission-format predictions. It uses the project API key. [CSV and Excel fixtures](../../examples/gaia-tables)

```sh
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/gaia-tables/metadata.jsonl --output table-answers.jsonl --limit 2 --max-requests 10 --no-web
```

Selected lines from a live run with `gpt-5.4-mini` follow. On the dispatch task the model initially guessed the wrong sheet name, listed the available sheets, then repeated the query on `CSV`. The successful query counted three matching rows.

```text
Task 1/2 · sample-csv-dispatch
  8.929s  │   Table  CSV · A1:D7 · 3/6 rows matched · sum Units
  8.929s  │   Result  {"matched":3,"scanned":6,"result":23}

Official GAIA scorer · 2/2 labeled answers correct
```

The following excerpt renders the recorded console output for the Excel task.

![Live Excel trace showing table_list, table_read and table_query and the final answer West.](../spreadsheet-trace.png)

The second query grouped shipped orders by region and returned East 20, West 22 and North 12. The two predictions were `23` and `West`. These fixtures exercised the official scorer with nine model requests, 5,115 reported tokens and web search disabled. The score applies only to the two bundled tasks.

## Join orders to carriers and count late deliveries

A delivery register records when each order arrived. A separate shipment workbook assigns carriers to order IDs. Which carrier delivered the most orders after the June 1 deadline? The two files are in the [delivery package](../../examples/table-join/deliveries.zip). The records appear in different orders, and each file contains one ID missing from the other.

```powershell
$env:SimpleAgent__MaxTurns = '8'
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/table-join/metadata.jsonl --limit 1 --max-requests 8 --no-web --output carrier-answers.jsonl
```

The inspector showed `orders.csv` opening as `zip1` and `shipments.xlsx` as `zip2`. The join line identifies the source ranges and the `OrderId` key. Seven orders matched assignments. One order had no assignment and one assignment had no order.

![Recorded console trace showing the OrderId join, seven matched orders, four late deliveries and the answer Kestrel, 3.](../table-join.png)

The tool applied `left.DeliveredOn > 2024-06-01` to the joined rows and counted orders by `right.Carrier`. Kestrel had three late deliveries and Larch had one. The scorer accepted **Kestrel, 3** on this original Level 2-style task. The run used eight model requests, ten local calls and 12,796 reported tokens with `gpt-5.4-mini`. Two earlier `table_read` calls requested out-of-range cells. The model corrected the ranges and completed the join.

## Query two worksheets with SQL

Which region lost the most revenue between consecutive calendar months? The agent opens the sales workbook and store directory from the ZIP, maps each store to a region, and totals revenue by region and month. A window function finds the preceding observation. The query checks that it belongs to the preceding calendar month so gaps do not count as declines.

```powershell
$env:SimpleAgent__MaxTurns = "8"
dotnet run --project src/SimpleAgent -- ask "Which region had the largest revenue drop from the immediately preceding calendar month? Sum stores by region. Return the region and the positive dollar amount." --file examples/data-query/regional-sales.zip --no-web
```

The inspector shows the files behind `t1` and `t2`, the executed SQL, its column names and the returned row. In this example, Harbor's total fell from $900 in March to $520 in April.

![Live console excerpt showing the Sales and CSV inputs, the query that checks consecutive months, and the result Harbor | 380.](../data-query.png)

### Comparison with v0.23.0

Each release ran the same two locally authored tasks once with `gpt-5.4-mini`, web access disabled, eight model turns per task and a batch cap of 16 requests. The official GAIA scorer accepted **0/2 on v0.23.0** and **2/2 on v0.24.0**. These measurements cover the two bundled examples.

| Task | v0.23.0 answer | v0.24.0 answer | Model turns, old → new | Responses tokens, old → new |
| --- | --- | --- | ---: | ---: |
| Longest monthly purchase streak in a CSV, counting each customer-month once | Linden, 6 | Maple, 7 | 5 → 3 | 10,553 → 5,580 |
| Largest regional revenue decline across an XLSX and a CSV in a ZIP | Turn limit reached | Harbor, 380 | 8 → 6 | 15,352 → 11,484 |

With the [evaluation environment](../gaia.md#evaluate-a-gaia-split) active, run the same two fixtures with the comparison limits on the current checkout.

```powershell
$env:SimpleAgent__Model = "gpt-5.4-mini"
$env:SimpleAgent__MaxTurns = "8"
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/data-query/metadata.jsonl --limit 2 --max-requests 16 --no-web --output obj/data-query-answers.jsonl --report obj/data-query-report.jsonl
```

## Query JSON records and join them to a CSV

Which city had the most late deliveries? The ZIP contains a JSON dispatch log and a CSV mapping warehouse codes to cities. Ask the question from the repository root with `OPENAI_API_KEY` set.

```powershell
$env:SimpleAgent__MaxTurns = "8"
dotnet run --project src/SimpleAgent -- ask "Which city had the most late deliveries? A delivery is late only if it arrived after its promised date. Use the warehouse directory. Return the city and the number of late deliveries, separated by a comma." --file examples/json-reader/deliveries.zip --no-web
```

In this run, `json_list` found 67 records at `$/log/deliveries`. The agent passed that path and the warehouse sheet to `data_query`. SQLite matched the warehouse codes, compared delivery dates with promised dates and counted late deliveries by city. York had 12. The two excerpts below come from the same live run.

![Live console excerpts showing the JSON array, its four fields, the join to the CSV warehouse directory, the executed SQL and the result York | 12.](../json-reader.png)

For a standalone JSON file, try the [orders fixture](../../examples/json-reader/orders.json).

```powershell
dotnet run --project src/SimpleAgent -- ask "Which customer spent the most on paid orders in March 2024? Return the customer and their total in whole dollars." --file examples/json-reader/orders.json --no-web
```

### Comparison with v0.24.0

Each version ran the two [locally authored tasks](../../examples/json-reader/metadata.jsonl) once with `gpt-5.4-mini`, web access disabled, eight model turns per task and a batch cap of 16 requests. The official GAIA scorer accepted **0/2 on v0.24.0** and **2/2 with the JSON reader** on these examples.

| Task | v0.24.0 answer | JSON reader answer | Model turns, old → new | Responses tokens, old → new |
| --- | --- | --- | ---: | ---: |
| Highest total for paid orders in March | Hazel, 284 | Rowan, 572 | 3 → 5 | 16,624 → 37,239 |
| Most late deliveries by city | Leeds, 2 | York, 12 | 8 → 6 | 14,136 → 11,109 |

On the orders task, the model requested the complete JSON and guessed the array path. It recovered by calling `json_list`, then calculated the correct total in SQL. The release clarifies the tool descriptions and path error after that run. The figures above are the recorded usage before those wording changes. In the ZIP task, the model used the array listing and SQL directly, and the complete dispatch log stayed local.

To score the two examples, activate the [evaluation environment](../gaia.md#evaluate-a-gaia-split) and choose fresh output paths.

```powershell
$env:SimpleAgent__Model = "gpt-5.4-mini"
$env:SimpleAgent__MaxTurns = "8"
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/json-reader/metadata.jsonl --limit 2 --max-requests 16 --no-web --output obj/json-answers.jsonl --report obj/json-report.jsonl
```

## Read the last cell of a wide table

The rack audit has 12 rows and 27 columns. Its `table_list` entry includes `"range":"A1:AA12"`. The last cell can be read directly with `table_read` and `"range":"AA12"`. When a request extends beyond a sheet, the error includes both addresses, for example `Requested A1:B10. Available range: A1:B9.` The limit of 200 cells per read still applies.

```powershell
$env:SimpleAgent__MaxTurns = '8'
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/table-range-hints/metadata.jsonl --limit 1 --max-requests 8 --no-web --output rack-answers.jsonl
```

We compared two portfolio tasks with `gpt-5.4-mini`, web search disabled and eight model turns per task. The range error count includes out-of-bounds requests and reads over 200 cells.

| Task | v0.19.0 answer | With range hints | Range errors, old → new | Model turns, old → new |
| --- | --- | --- | ---: | ---: |
| Join orders to carriers and count late deliveries | Kestrel, 3 | Kestrel, 3 | 2 → 0 | 8 → 7 |
| Read the bottom-right tag in the rack audit | Empty after reaching the turn limit | T182011 | 4 → 1 | 8 → 4 |

The official scorer awarded **1/2 and 2/2** on these examples. The carrier baseline uses the previously recorded v0.19.0 run on the identical package. An intermediate build listed the bounds, but answered the rack question from row 7. We then added the bottom-right address to oversized-read errors and repeated the rack task. The carrier run had no oversized reads. Each table entry represents one observation per version.

## Inspect a task checkpoint

Which tag occupies the last column of the last data row? Run the rack audit with the same task and request budget as the live comparison.

```powershell
$env:SimpleAgent__MaxTurns = '8'
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/table-range-hints/metadata.jsonl --limit 1 --max-requests 8 --no-web --output rack-predictions.jsonl --report rack-metrics.jsonl
```

![Live console excerpt showing the physical cell AA12, its verified value T182011 and six remaining model turns.](../task-checkpoints.png)

A checkpoint runs inside the existing local tool call. The inspector shows the condition, source, observed evidence and remaining model requests. Successful checks travel back with the tool output. A mismatch returns a recoverable tool error with the condition to retry. The agent reminds the model of outstanding checks across turns. If an answer arrives before the checks pass, the agent allows one recovery attempt per task when at least two requests remain for a correction and a final answer. An unresolved mismatch still fails the task. Each new task starts with a fresh set of checks. Recordings include the same checkpoint events for offline replay.

| Tool | Local check |
| --- | --- |
| `table_read` | With `bottom_right=true`, compares the read range with the physical sheet bounds. A read of row 7 in the rack fixture requests a retry at AA12. A single-cell read at the actual bottom-right corner also records its address and value automatically. |
| `table_query`, `table_join` | For a numeric grouped result, finds the highest aggregate across all groups, identifies ties and records the grouping column, filters and source ranges. A join also identifies the key on each side. |
| `read_file`, `pdf_read_page`, `read_web_page` | An optional `expected_text` checks a case-insensitive literal of up to 100 characters in the returned text. PDF checks use the page body. Static HTML checks exclude appended link destinations. For a required year, an excerpt from the wrong report can prompt a retry at another source. |

The model chooses which source to read and which explicit conditions to request. A verified checkpoint establishes the displayed fact. The final prediction is scored separately.

We ran each portfolio task once with `gpt-5.4-mini`, web disabled and an eight-request cap. For the pre-checkpoint comparison we reused the saved v0.20.0 live runs. The v0.21.0 release added evaluation reporting and retained the model requests and local table operations for these tasks. The figures below identify the version actually measured.

| Task | Accepted prediction in both runs | Model turns, v0.20.0 → v0.22.0 | Responses tokens, v0.20.0 → v0.22.0 | Tool errors, v0.20.0 → v0.22.0 |
| --- | --- | ---: | ---: | ---: |
| Last tag in the rack CSV | T182011 | 4 → 3 | 5,728 → 4,602 | 1 → 0 |
| Most overdue deliveries by carrier in the ZIP | Kestrel, 3 | 7 → 6 | 10,481 → 9,273 | 0 → 0 |

In the ZIP run the checkpoint identified `zip1/CSV!A1:B9 (OrderId)` and `zip2/Shipments!A1:B9 (OrderId)`. After the date and carrier filters, Kestrel had the largest count, **3**. The official scorer accepted both answers on these two examples.

## Compare two annual tables by region

The [sample workbook](../../examples/data-analysis/regional-units.xlsx) contains shipment counts for FY2023 and FY2024. The rows are in different orders, and each year includes one region absent from the other. From the repository root, ask a question that requires matching the records.

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/data-analysis/regional-units.xlsx --no-web "Which region present in both annual reports had the steepest percentage decline in units shipped from FY2023 to FY2024?"
```

In the recorded run, `table_compare` matched seven regions. Vale shipped 74 units in FY2023 (B7) and 48 in FY2024 (B3). Its 35.1% decline was the steepest, even though Forest lost more units. The trace shows each pair of source cells and the change calculated locally.

![Console showing table_compare joining FY2023 and FY2024 by region and ranking Vale first for a decline from 74 to 48 units.](../data-analysis.png)

### Comparison with v0.14.2

Both versions ran the [same two original GAIA Level 2-style tasks](../../examples/data-analysis/metadata.jsonl) once, with the same workbook, `gpt-5.4-mini`, web access disabled, six model turns per task and a twelve-request batch cap. The scores below apply to these portfolio examples. Official GAIA validation data was unavailable for this comparison.

| Question | Expected | v0.14.2 answer | v0.15.0 answer | Model requests, old → new | Local calls, old → new | Reported tokens, old → new |
| --- | --- | --- | --- | ---: | ---: | ---: |
| Largest increase in units | Ridge | Delta | Ridge | 4 → 6 | 4 → 5 | 3,554 → 7,001 |
| Steepest percentage decline | Vale, −35.1% | `Vale,-35.1` | `Vale,-35.1` | 4 → 4 | 24 → 4 | 4,852 → 4,681 |

The official scorer awarded **0/2 on v0.14.2** and **1/2 on v0.15.0**. For the first task, v0.15.0 initially guessed a column name, recovered by reading the headers and found Ridge's increase of 119 units. For the second, both predictions contained the right region and rounded value. The expected list element includes a literal percent sign, which both final answers omitted.

After the [GAIA evaluator setup](../gaia.md#evaluate-a-gaia-split), run both tasks and choose a fresh output filename for each version.

```sh
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/data-analysis/metadata.jsonl --output comparison-answers.jsonl --limit 2 --max-requests 12 --no-web
```
