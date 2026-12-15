# Inspect and compare runs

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

A changed answer needs review against a reference. Use [evaluation reports](../Readme.md#inspect-a-gaia-evaluation-report)
for scoring. Recordings can include private questions, arguments and results. Keep them out of source control.
The comparison prints counts and comparisons only. Use `replay` to see the original content locally.
