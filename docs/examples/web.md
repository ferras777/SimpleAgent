# Web search, pages and downloads

[README](../../Readme.md) · [All examples](../agent-tools.md#tool-calls-in-action) · [GAIA setup](../gaia.md)

- [Find a source with web search](#find-a-source-with-web-search)
- [Select a Sunday timetable or open a yearly sales workbook](#select-a-sunday-timetable-or-open-a-yearly-sales-workbook)
- [Compare historical ticket prices](#compare-historical-ticket-prices)
- [Read an HTML table row or follow a workbook link](#read-an-html-table-row-or-follow-a-workbook-link)
- [Read a public PDF or Excel workbook by URL](#read-a-public-pdf-or-excel-workbook-by-url)

Run commands from the repository root after [setting your API key](../getting-started.md#ask-a-live-question).

## Find a source with web search

```sh
dotnet run --project src/SimpleAgent -- ask "Search NASA's Mars moons page. Name the two moons and cite the source in one sentence."
```

The `Web search` rows show the hosted search starting and completing. The answer names **Phobos and Deimos** and cites NASA. The footer reports `0 local calls` because OpenAI hosted the search. [NASA’s Mars moons reference](https://science.nasa.gov/mars/moons/)

![Web search starts and completes, followed by the answer naming Phobos and Deimos and a NASA source URL.](../web-search.png)

## Select a Sunday timetable or open a yearly sales workbook

`interact_web_page` operates a visible select, button or tab and reads the resulting page. On the departures board it selected **Sunday**, found two York services and returned the later one at **22:36**, platform **4**. On the sales page it selected **2024**, opened the revealed workbook and read `Annual sales!A1:B5`. **Central** led with **478,250** in net sales, ahead of West at 462,150.

![Live console showing one of three page actions used to select 2024, the resulting XLSX link, the sheet and range read, and the final answer Central.](../interactive-web-reader.png)

Replay either recorded run from the repository root. Playback works offline without an API key or browser installation.

```sh
dotnet run --project src/SimpleAgent -- replay examples/interactive-web/sunday-york.jsonl
dotnet run --project src/SimpleAgent -- replay examples/interactive-web/annual-sales.jsonl
```

For live browsing, install the matching Playwright Chromium headless shell once after building. These PowerShell commands also prepare the browser-backed tests. On Linux, add `--with-deps` to install the browser's system dependencies. [Playwright browser installation](https://playwright.dev/dotnet/docs/browsers#install-browsers)

```powershell
dotnet build src/SimpleAgent -c Release
pwsh src/SimpleAgent/bin/Release/net10.0/playwright.ps1 install chromium --only-shell
dotnet test SimpleAgent.slnx -c Release --filter FullyQualifiedName~Interactive
```

To try the same questions with your API key, serve the contents of the sample site from a public HTTPS directory and enter its base URL below. The HTML, scripts, JSON and workbook must share that directory. [Sample site files](../../examples/interactive-web/site)

```powershell
$site = (Read-Host "Public HTTPS URL of the sample directory").TrimEnd('/')
dotnet run --project src/SimpleAgent -- ask "On $site/departures.html select Sunday. What time is the last train to York?"
dotnet run --project src/SimpleAgent -- ask "On $site/reports.html select 2024 and open that year's workbook. Which region had the highest annual sales?"
```

### Comparison with v0.13.0

Both versions received identical questions and files. A fixture HTTP handler served the sample pages under the reserved `north-quay.example.org` address shown in the recording. The OpenAI requests were live on `gpt-5.4-mini`. Chromium executed the page scripts, and the spreadsheet reader opened the XLSX bytes. [Questions and reference answers](../../examples/interactive-web/metadata.jsonl)

| Task | v0.13.0 | v0.14.0 | Model requests, old → new | Reported tokens, old → new |
| --- | --- | --- | ---: | ---: |
| Last Sunday train to York | Static reader returned no Sunday departures. Answer `unavailable` | `Selected Day = Sunday` → `22:36 \| York \| 4` | 2 → 2 | 1,214 → 1,659 |
| Leading region in the 2024 workbook | Static reader found the year selector. Answer `unavailable` | `Selected Year = 2024` → `open_document` → `table_list` → `table_read` → `Central` | 3 → 5 | 1,926 → 14,289 |

The GAIA scorer marked **0/2** correct on v0.13.0 and **2/2** on v0.14.0 for these two original fixtures. Each successful run used **one of three** available page actions.

## Compare historical ticket prices

How much did a standard adult ticket to the Whitney increase between June 19, 2021 and December 4, 2025? The agent read the **Adults** entry in two archived copies of the museum's visitor page. The first listed **$25** and the second **$30**. The local calculator subtracted the two prices and returned **$5**. [June 2021 capture](https://arquivo.pt/noFrame/replay/20210619072739id_/https://whitney.org/visit) · [December 2025 capture](https://arquivo.pt/noFrame/replay/20251204160400id_/https://whitney.org/visit)

![Selected lines from the live Whitney run showing both UTC capture times, adult ticket prices and the local calculator subtracting 25 from 30.](../historical-web-reader.png)

Run both [portfolio tasks](../../examples/historical-web/metadata.jsonl) from the repository root with fresh output filenames.

```powershell
$env:SimpleAgent__Model = 'gpt-5.4-mini'
$env:SimpleAgent__MaxTurns = '5'
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/historical-web/metadata.jsonl --limit 2 --max-requests 10 --output archive-web-answers.jsonl --report archive-web-metrics.jsonl
```

### Comparison with v0.22.0

Each release ran both questions once with identical prompts, web access, model and limits. The official scorer accepted **0/2 on v0.22.0** and **2/2 on v0.23.0** for these two locally authored tasks.

| Task | v0.22.0 prediction | v0.23.0 prediction | Model turns, old → new | Responses tokens, old → new |
| --- | --- | --- | ---: | ---: |
| Who held the Andrew W. Mellon Director role in the Smithsonian museum's June 2021 leadership snapshot? | unavailable | Kevin Young | 2 → 2 | 6,884 → 2,514 |
| How many dollars did Whitney adult admission increase between the two snapshots? | Empty prediction | 5 | 2 → 3 | 6,664 → 8,524 |

On the leadership task the baseline tried a page read and hosted search. The new reader returned the name and title together from the June 3 capture. On the ticket task the baseline read the current visitor page twice and ended with unresolved year checks. The new run completed two archive reads and one calculator call. All three live captures came from Arquivo.pt. The offline suite also exercises Internet Archive fallback and rejection of a mismatched replay date. [Smithsonian leadership capture](https://arquivo.pt/noFrame/replay/20210603023041id_/https://nmaahc.si.edu/about/leadership)

## Read an HTML table row or follow a workbook link

Give the agent the page URL and describe the row or link you want. These two examples start with the publication page as the only input.

```sh
dotnet run --project src/SimpleAgent -- ask "On https://www.w3.org/WAI/tutorials/tables/one-header/ read the concert table row for The Obelisks. What date and venue are listed? Return the date and venue."
dotnet run --project src/SimpleAgent -- ask "On https://learn.microsoft.com/en-us/power-bi/create-reports/sample-financial-download find the Financial Sample Excel workbook download link, then open the workbook and read Sheet1!E12. Return the cell value."
```

In the first run, `read_web_page` returned `Date = 24 March | Event = The Obelisks | Venue = West Wing`. In the second, it found the workbook link under “Download it directly”. The trace shows that same URL going into `open_document`, followed by `table_read` on handle `web1`, sheet `Sheet1`, range `E12`. The cell returned `2470`. [W3C concert table](https://www.w3.org/WAI/tutorials/tables/one-header/) · [Microsoft workbook download page](https://learn.microsoft.com/en-us/power-bi/create-reports/sample-financial-download)

![Live console showing the workbook link found in HTML, the document opened after a redirect, and Sheet1!E12 returning 2470.](../web-page-reader.png)

### Comparison with v0.10.0

Each build received each question once, using `gpt-5.4-mini`, web access and a five-turn ceiling. The expected answers were checked against the published HTML row and the saved value in the XLSX file.

| Task | Version | Observed tools and answer | Model turns | Reported tokens |
| --- | --- | --- | ---: | ---: |
| Concert row | v0.10.0 | Hosted web search returned **24 March, West Wing**. | 1 | 7,813 |
| Concert row | v0.11.0 | `read_web_page` returned the labeled row. Answer **24 March, West Wing**. | 2 | 1,050 |
| Workbook cell | v0.10.0 | Hosted web search found a download URL. The model ended the run without opening the workbook or verifying E12. | 1 | 9,085 |
| Workbook cell | v0.11.0 | `read_web_page` → `open_document` → `table_read`. Answer **2470**. | 4 | 7,288 |

Replay either v0.11.0 run offline, including its original tool arguments and results.

```sh
dotnet run --project src/SimpleAgent -- replay examples/web-pages/row.jsonl
dotnet run --project src/SimpleAgent -- replay examples/web-pages/xlsx.jsonl
```

## Read a public PDF or Excel workbook by URL

Paste a direct HTTPS document link into the question. For example, read one physical cell in the pandas test workbook.

```sh
dotnet run --project src/SimpleAgent -- ask "In the workbook at https://raw.githubusercontent.com/pandas-dev/pandas/v2.2.3/pandas/tests/io/data/excel/test1.xlsx what is the value of Sheet1!E3 rounded to four decimal places? Use the workbook as evidence. If you cannot verify it, say so."
```

The trace shows `open_document` returning handle `web1` for the four-sheet workbook. On the next turn, `table_read` requests `E3` on `Sheet1` and returns `{"E3":"0.212549316967"}`. The final answer is **0.2125**. [Workbook used in the run](https://raw.githubusercontent.com/pandas-dev/pandas/v2.2.3/pandas/tests/io/data/excel/test1.xlsx)

![Live console showing the HTTPS workbook download, the read of Sheet1!E3, the exact cell value and the rounded answer.](../web-document-reader.png)

The PDF example asks for a table entry and its physical page.

```sh
dotnet run --project src/SimpleAgent -- ask "In the PDF at https://www.w3.org/WAI/WCAG21/working-examples/pdf-table/table.pdf how many ballots were completed in the Mobility row, and on which physical page? Use the document as evidence. If you cannot verify it, say so."
```

### Comparison with v0.9.0

Both builds received the questions above with web access enabled, no local attachment, the same `gpt-5.4-mini` model and a five-turn ceiling. The PDF is 66,887 bytes and the workbook is 12,074 bytes. The expected answers were checked against the W3C table and the workbook's saved E3 value. [W3C source PDF](https://www.w3.org/WAI/WCAG21/working-examples/pdf-table/table.pdf)

| Task | Version | Observed tools and answer | Model turns | Reported tokens |
| --- | --- | --- | ---: | ---: |
| PDF, Mobility row | v0.9.0 | Hosted web search found **3 completed ballots, page 1**. | 1 | 5,175 |
| PDF, Mobility row | v0.10.0 | `open_document` → `pdf_search` → `pdf_read_page`. The reader rejected page 0, then returned page 1. Answer **3 completed ballots, page 1**. | 5 | 16,401 |
| XLSX, Sheet1!E3 | v0.9.0 | Hosted web search attempted to open the workbook. The model reported that it could not verify the cell. | 1 | 4,914 |
| XLSX, Sheet1!E3 | v0.10.0 | `open_document` → `table_read`. Answer **0.2125**. | 3 | 6,254 |

Replay the two recorded v0.10.0 runs offline without an API key or another download.

```sh
dotnet run --project src/SimpleAgent -- replay examples/web-documents/pdf.jsonl
dotnet run --project src/SimpleAgent -- replay examples/web-documents/xlsx.jsonl
```
