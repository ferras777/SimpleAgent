# Images, documents and audio

[README](../../Readme.md) · [All examples](../agent-tools.md#tool-calls-in-action) · [GAIA setup](../gaia.md)

- [Read a chart and verify the arithmetic](#read-a-chart-and-verify-the-arithmetic)
- [Find a time in a PDF and cite its page](#find-a-time-in-a-pdf-and-cite-its-page)
- [Read a scanned order and a departures board](#read-a-scanned-order-and-a-departures-board)
- [Find a paragraph or a labeled row in a Word document](#find-a-paragraph-or-a-labeled-row-in-a-word-document)
- [Calculate an order total from a voice note](#calculate-an-order-total-from-a-voice-note)

Run commands from the repository root after [setting your API key](../getting-started.md#ask-a-live-question).

## Read a chart and verify the arithmetic

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/media/orders.png --no-web "How many more online orders shipped in March than in January? Use the calculator for the difference and return only the number."
```

The chart labels online orders as 12 in January and 19 in March. In this live run, `inspect_image` supplied one 400 by 250 pixel JPEG preview (7,837 bytes). The next turn called `calculator` with 19 and 12 and returned **7**. The inspector reported 1,015 tokens across three model requests. [Sample chart](../../examples/media/orders.png)

![Recorded console trace showing image inspection followed by a local subtraction.](../image-inspection.png)

## Find a time in a PDF and cite its page

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/media/dispatch-note.pdf --no-web "Search the dispatch note for 'delivery window', then read the matching page to confirm the start time. Give the time and page number."
```

The two-page dispatch note is 3,132 bytes. In the recorded run, `pdf_search` found the phrase on page 2. The start time was outside the search snippet, so the model called `pdf_read_page` at the reported offset and answered **14:30 local time, page 2**. Three requests used 1,209 reported tokens. [Sample dispatch note](../../examples/media/dispatch-note.pdf)

![Recorded PDF search and page read from a live console run, followed by the confirmed start time.](../pdf-reader.png)

The chart and dispatch note also have an original two-task GAIA-format manifest. After the [GAIA setup](../gaia.md), use a fresh output filename for each evaluation. [Media task definitions](../../examples/media/metadata.jsonl)

```sh
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/media/metadata.jsonl --output media-answers.jsonl --limit 2 --max-requests 6 --no-web
```

## Read a scanned order and a departures board

`ocr_read` reads printed English locally. For the dispatch scan, ask for a physical page. For the departures board, name the tool to request a trace of the recognized text. [Scanned order](../../examples/ocr/dispatch-scan.pdf) · [Departures screenshot](../../examples/ocr/departures.png)

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/ocr/dispatch-scan.pdf --no-web "What is the order number on page 2 of the attached dispatch scan? Return only the order number."
dotnet run --project src/SimpleAgent -- ask --file examples/ocr/departures.png --no-web "Use ocr_read to read the departures board locally. What time is the last train to York? Return the 24-hour time."
```

The inspector shows the selected page, crop dimensions and recognized lines. Here the last York service leaves at **21:47** from platform 4. The later **22:12** service goes to Leeds. This live example used one local OCR call, two model requests and 1,227 reported tokens.

![Live OCR run with the full 720 × 405 board, the evidence rows for York and Leeds, and the final answer of 21:47.](../ocr-reader.png)

### Comparison with v0.12.0

Both versions received the same two original GAIA-format tasks and the same files with web access disabled. The PDF contains two raster pages and zero selectable characters. The PNG is a screenshot of a sample station board. The comparison prompts leave tool selection to `gpt-5.4-mini`. [Exact questions and reference answers](../../examples/ocr/metadata.jsonl)

| Task | v0.12.0 observed result | v0.13.0 observed result |
| --- | --- | --- |
| Read the order number on page 2 | PDF rejected before the first API call | `ocr_read` returned `Order number: NT-48271`. Answer **NT-48271**, 1,120 tokens |
| Find the last train to York | `inspect_image` → **21:47**, 1,021 tokens | `inspect_image` → **21:47**, 1,275 tokens |

The official GAIA scorer marked **1/2** correct on v0.12.0 and **2/2** on v0.13.0 for these fixtures. After refining the tool descriptions, one repeat of the original timetable question also chose the image preview (1,361 tokens). The explicit OCR example pictured above shows the alternate path on the same board. All runs together used 10 model requests and 6,004 reported tokens.

After the [GAIA setup](../gaia.md), run the comparison tasks with a fresh output filename.

```sh
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/ocr/metadata.jsonl --output ocr-predictions.jsonl --limit 2 --max-requests 8 --no-web
```

## Find a paragraph or a labeled row in a Word document

The dispatch brief contains a collection cutoff under **Evening handover** and a crate manifest under **Packing list**. Ask about either section using the local attachment. [Sample Word document](../../examples/docx/dispatch-brief.docx)

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/docx/dispatch-brief.docx --no-web "In the Packing list table of the attached dispatch brief, how many sealed crates are assigned to Elm Quay? Return only the number."
```

In the recorded run, `docx_find` first returned the packing instructions. A second lookup for `Elm Quay` returned **Table 1, row 3** under **Packing list**, including `Destination = Elm Quay | Sealed crates = 17 | Loading bay = C4`. The answer was **17**.

![Console showing the two Word lookups, the labeled Elm Quay row and the final answer of 17.](../docx-reader.png)

After the [GAIA setup](../gaia.md), run the two labeled examples as one batch. Use a fresh predictions filename for each run. [Task manifest](../../examples/docx/metadata.jsonl)

```sh
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/docx/metadata.jsonl --output docx-answers.jsonl --limit 2 --max-requests 8 --no-web
```

| Task | v0.11.0 | v0.12.0 with `gpt-5.4-mini` | Model requests | Reported tokens |
| --- | --- | --- | ---: | ---: |
| Find the collection cutoff | Attachment rejected before the first request | Paragraph 4 under **Evening handover** gave **18:35**. | 2 | 983 |
| Find Elm Quay's crate count | Attachment rejected before the first request | The labeled row gave **17**. | 3 | 1,570 |

Both versions received the same 37,339-byte file and the same two questions. v0.11.0 applied its 32 KiB text limit and produced two empty predictions. The official scorer scored the original portfolio examples **0/2** on v0.11.0 and **2/2** on v0.12.0. The official Level 1 validation split was unavailable for this comparison.

## Calculate an order total from a voice note

The bundled MP3 contains a short, locally synthesized English order. The question leaves both the quantity and the price in the recording. [Listen to the voice note](../../examples/audio/order-note.mp3)

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/audio/order-note.mp3 --no-web "What is the total cost of the order in this voice note? Use the calculator and give the total in euros."
```

In this live run, `transcribe_audio` sent the 6.984-second note to `gpt-transcribe` once. The transcript said “We ordered seven boxes. Each box costs twelve euros and fifty cents.” The next turn called `calculator` with `multiply`, `7` and `12.5`. It returned **€87.50**. Three Responses API turns used 903 reported tokens. Audio transcription was a separate request.

![Live console showing one OpenAI transcription, its text, and the local calculator multiplying 7 by 12.5.](../audio-transcription.png)

To watch the same run offline without an API key:

```sh
dotnet run --project src/SimpleAgent -- replay examples/audio/run.jsonl
```
