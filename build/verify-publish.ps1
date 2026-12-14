# Run after the Release solution build. Each invocation verifies a fresh publish directory.
#Requires -Version 7.0
param([switch]$KeepOutput)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'BuildArtifacts.psm1') -Force
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$relative = "obj/publish-checks/$([Guid]::NewGuid().ToString('N'))"
$output = Get-ArtifactPath $relative
$cli = Join-Path $output 'cli/SimpleAgent.dll'
$oldKey = $env:OPENAI_API_KEY
$oldNative = $PSNativeCommandUseErrorActionPreference
[void](New-Item -ItemType Directory -Path $output)
try {
    $PSNativeCommandUseErrorActionPreference = $true
    foreach ($target in @('SimpleAgent', 'SealBot')) {
        $folder = if ($target -eq 'SimpleAgent') { 'cli' } else { 'desktop' }
        $destination = Join-Path $output $folder
        dotnet publish (Join-Path $root "src/$target") -c Release --no-build -o $destination
        foreach ($asset in @("$target.dll", 'tessdata/eng.traineddata', '.playwright/package/package.json',
            'SimpleAgent.Presentation.dll', 'SimpleAgent.Tools.dll', 'SimpleAgent.Documents.dll',
            'SimpleAgent.Web.dll', 'SimpleAgent.Mcp.dll', 'SimpleAgent.Hosting.dll', 'SimpleAgent.Logic.dll',
            'Microsoft.Agents.AI.Harness.dll', 'Microsoft.Agents.AI.dll', 'Microsoft.Extensions.AI.dll')) {
            if (!(Test-Path -LiteralPath (Join-Path $destination $asset) -PathType Leaf)) {
                throw "Missing $target asset $asset"
            }
        }
    }

    if (Test-Path -LiteralPath (Join-Path $output 'desktop/SimpleAgent.dll')) {
        throw 'SealBot unexpectedly includes the CLI executable.'
    }

    $env:OPENAI_API_KEY = $null
    $demo = dotnet $cli demo --plain
    if (($demo -join ' ').Contains([char]27)) { throw 'Plain mode emitted an ANSI escape sequence.' }
    if (($demo -join ' ') -notmatch '2 model turns') { throw 'Demo did not complete both turns.' }
    dotnet $cli replay (Join-Path $root 'examples/ecb-trip/run.jsonl') --plain | Out-Null
    $PSNativeCommandUseErrorActionPreference = $false
    dotnet $cli ask 'setup check' --no-web --plain 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 2) { throw 'A missing API key must fail at setup.' }

    # The missing attachment exercises Python input, reporting and batch recovery before any HTTP request.
    $PSNativeCommandUseErrorActionPreference = $true
    $env:OPENAI_API_KEY = 'offline-fixture'
    $dataset = Join-Path $output 'metadata.jsonl'
    $report = Join-Path $output 'report.jsonl'
    $submission = Join-Path $output 'submission.jsonl'
    Set-Content -LiteralPath $dataset -Value '{"task_id":"offline","Question":"Read","file_name":"missing.txt"}'
    dotnet $cli eval gaia --dataset $dataset --output $submission --report $report --no-web --plain
    $result = Get-Content -LiteralPath $report | ConvertFrom-Json
    if ($result.status -ne 'failed' -or $result.started_turns -ne 0 -or $result.task_id -ne 'offline') {
        throw 'Unexpected offline evaluation result.'
    }
    Write-Output "Verified both published outputs in $output"
}
finally {
    $env:OPENAI_API_KEY = $oldKey
    $PSNativeCommandUseErrorActionPreference = $oldNative
    if (!$KeepOutput) { Remove-TemporaryBuild $relative }
}
