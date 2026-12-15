#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../tests/SimpleAgent.Tests/bin/Release/net10.0/evaluation-results'
$report = Get-ChildItem -LiteralPath $root -Recurse -Filter metrics.jsonl |
    Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
if (!$report) { throw 'The offline evaluation did not produce metrics.' }
$row = Get-Content -LiteralPath $report.FullName -Raw | ConvertFrom-Json
$baseline = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'evaluation-baseline.json') -Raw | ConvertFrom-Json
if ($row.task_id -ne $baseline.task_id -or $row.status -ne 'completed' -or
    $row.metrics.answer_correct -ne $true -or $row.metrics.tool_selection_exact -ne $true -or
    $row.metrics.tool_success_rate -lt $baseline.minimum_tool_success_rate -or
    $null -eq $row.response_tokens -or $row.response_tokens -gt $baseline.maximum_fixture_tokens -or
    $row.model_turns -gt $baseline.maximum_model_turns) {
    throw 'Offline agent baseline failed. Inspect the agent-evaluation artifact.'
}
$row | Select-Object task_id, status, correct, model_turns, response_tokens, tool_errors
