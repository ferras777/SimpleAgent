# Inspect and compare runs

[README](../Readme.md) · [Getting started](getting-started.md) · [Tool guide](agent-tools.md)

- [Run the dashboard locally](#run-the-dashboard-locally)
- [Interpret the comparison](#interpret-the-comparison)
- [Reading the timeline](#reading-the-timeline)
- [Local diagnostics](#local-diagnostics)

## Run the dashboard locally

From the repository root, start the [standalone Aspire dashboard](https://aspire.dev/dashboard/standalone/)
in PowerShell. The script installs Aspire CLI 13.6.5 under `obj` on first use. The CLI may download
the dashboard. Use the private login link printed in this terminal. Keep the terminal open.

```powershell
./build/dashboard.ps1
```

In a second terminal, send the offline demo to the dashboard. The demo uses bundled events and needs no API key.
Use fresh recording paths for each run.

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT = 'http://127.0.0.1:4317'
dotnet run --project src/SimpleAgent -- demo --plain --record before.jsonl
dotnet run --project src/SimpleAgent -- demo --plain --record after.jsonl
$env:OTEL_EXPORTER_OTLP_ENDPOINT = $null
dotnet run --project src/SimpleAgent -- compare before.jsonl after.jsonl
```

Open **Traces** and select a `research.run`. Follow `model.request` and `tool.invoke` spans.
Check `agent.turn`, `agent.tool` and `agent.outcome`. A completed invocation can return a tool error.
The `agent.tools` counter distinguishes those failures. For `ask --workflow` check
`agent.workflow.verdict` and, if a repair ran, `agent.workflow.repaired`.
The prompt revision identifies the embedded research templates by a shortened SHA-256 digest.
It excludes runtime data, tool selection and instructions assembled in C#.

The browser on port 18888 requires sign-in. OTLP ingestion on 4317 (gRPC) and 4318 (HTTP) accepts local
writers. All three ports bind to IPv4 loopback. Keep them private. Stop the dashboard with Ctrl+C.
The launcher disables dashboard persistence.

## Interpret the comparison

`compare` reads two complete versioned JSONL recordings offline. It reports exact equality of the displayed
question, model label, prompt revision, stage sequence and answer. Older recordings without a revision show
`unknown`. Deltas are the second value minus the first. Tool calls count local tool stages and exclude
checkpoint events and provider-hosted searches. Elapsed time includes any waits for user input.

A changed answer needs review against a reference. Use [evaluation reports](gaia.md#inspect-a-gaia-evaluation-report)
for scoring. Recordings can include private questions, arguments and results. Keep them out of source control.
The comparison prints counts and comparisons only. Use `replay` to see the original content locally.

## Reading the timeline

`Available tools` lists the tools enabled at the start of the task. After a successful download, the model receives the PDF or table functions for the parsed format. For a supplied page or supported document link, the initial turn offers the local readers. Hosted search is also omitted from the turn immediately after a successful page read or document open. Below `Model answer`, each `Calculator` row shows an operation the local calculator actually executed, such as `4 × 2 = 8`, or a failed attempt. `Calculator  Not called` means the model returned its answer without invoking the local calculator, even if its answer contains an equation.

The left column measures seconds from the start of the trace. A diamond opens a model turn or local function. Indented rows show the observed events, arguments and results. Model rows carry response IDs and request durations. Function rows carry call IDs so a result can be matched to the request that produced it. The terminal keeps completed rows visible while a spinner marks the active request. With `--clarify`, the trace stays static so you can type a reply.

One task can span several model turns. With the default provider the client posts to `https://api.openai.com/v1/responses` with streaming enabled. It reads server-sent events until a terminal event arrives. For a completed response containing local function calls, it executes each call and posts the outputs together with their original `call_id` values and `previous_response_id`. When the response contains an answer and no pending calls, the run ends. [Function calling](https://developers.openai.com/api/docs/guides/function-calling) · [Streaming events](https://developers.openai.com/api/docs/guides/streaming-responses)

Research requests using OpenAI Responses set `store: true` so OpenAI can continue the previous response. The question, any invoked file contents and subsequent tool outputs become part of the API session. The utility writes its trace to standard output. Redirect it to keep a local transcript. [OpenAI conversation state and storage](https://developers.openai.com/api/docs/guides/conversation-state)

## Local diagnostics

[Start Aspire Dashboard and compare two recordings](#run-the-dashboard-locally) with the bundled offline demo.

The CLI and SealBot export traces and metrics only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set.
Start a [standalone Aspire Dashboard](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/dashboard/standalone)
with its OTLP gRPC port mapped to localhost port 4317. Then launch the application from that shell.

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT = 'http://localhost:4317'
dotnet run --project src/SimpleAgent -- demo
Remove-Item Env:OTEL_EXPORTER_OTLP_ENDPOINT
```

In the dashboard, select **SimpleAgent**. Inspect `research.run`, `plan.run`, `model.request` and
`tool.invoke` spans. The `SimpleAgent.Operations` meter records `agent.duration` in seconds,
reported `agent.tokens`, `agent.tools` outcomes and `agent.recoveries`. A tool can return a domain
error even when its invocation completes. Check the tool outcome counter for those failures.
[Autonomous tasks](autonomous-tasks.md#usage-and-costs) also emit `task.phase` spans for planning,
replanning and execution. `task.duration` measures each phase in seconds. `task.requests`,
`task.tokens`, `task.tool.errors` and `task.estimated.usd` count started requests, reported tokens,
observed tool failures and known token estimates. Task totals include worker usage already present
in agent metrics. Do not add these two sets of counters together.

These instruments omit prompts, file data, arguments and results. Keep sensitive data collection
disabled. Use HTTPS for a remote collector. The separate CLI recording option can include content.
