#Requires -Version 7.0
param([string] $Report)
$ErrorActionPreference = 'Stop'
if (!$Report) {
    $root = Join-Path $PSScriptRoot '../tests/SimpleAgent.Tests/bin/Release/net10.0/evaluation-results'
    $Report = (Get-ChildItem -LiteralPath $root -Recurse -Filter metrics.jsonl |
        Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1).FullName
}
if (!$Report) { throw 'The offline evaluation did not produce metrics.' }
$baseline = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'evaluation-baseline.json') -Raw |
    ConvertFrom-Json -AsHashtable
$tokensPerResponse = 7
foreach ($line in Get-Content -LiteralPath $Report) {
    $row = $line | ConvertFrom-Json
    $case = $baseline[$row.task_id]
    $metrics = $row.metrics
    $attempts = $row.tools.Count
    $rate = if ($attempts) { ($attempts - $case.errors) / $attempts }
    if (!$case -or $row.status -ne 'completed' -or $metrics.answer_correct -ne $true -or
        $metrics.tool_selection_exact -ne $true -or $metrics.tool_sequence_exact -ne $true -or
        $metrics.tool_arguments_exact -ne $true -or $metrics.tool_success_rate -ne $rate -or
        $metrics.tool_recovery -ne $case.recovered -or $metrics.expected_sources_present -ne $case.sources -or
        $row.tool_errors -ne $case.errors -or $row.model_turns -ne $case.turns -or
        $row.response_tokens -ne ($tokensPerResponse * $case.turns)) {
        throw "Unexpected or duplicate offline result for $($row.task_id). Inspect agent-evaluation."
    }
    $baseline.Remove($row.task_id)
    $row | Select-Object task_id, status, correct, model_turns, response_tokens, tool_errors
}
if ($baseline.Count) { throw "Missing scenarios: $($baseline.Keys -join ', ')" }
python -I "$PSScriptRoot/evaluation.py" validate
if ($LASTEXITCODE) { throw 'Invalid live suite.' }
python -I "$PSScriptRoot/../examples/conflicting-evidence/build_fixtures.py" --check
if ($LASTEXITCODE) { throw 'Invalid evidence pairs.' }
python -I "$PSScriptRoot/test_team_pilot.py"
if ($LASTEXITCODE) { throw 'Invalid paired evaluation.' }
python -I "$PSScriptRoot/test_compare_autonomous.py"
if ($LASTEXITCODE) { throw 'Invalid autonomous pilot comparison.' }
