# Run outside CI on an idle Windows desktop. Each sample starts a new process.
#Requires -Version 7.0
param(
    [ValidateRange(1, 20)]
    [int]$Repetitions = 3,
    [ValidateRange(1, 100)]
    [int]$KeepResults = 5
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Import-Module (Join-Path $PSScriptRoot 'BuildArtifacts.psm1') -Force
$project = Join-Path $PSScriptRoot 'SealBot.Performance'
$probe = Join-Path $project 'bin/Release/net10.0-windows/SealBot.Performance.exe'
$relative = "obj/measure-sealbot/$([Guid]::NewGuid().ToString('N'))"
$output = Get-ArtifactPath $relative
$scenarios = @('plain', 'markdown', 'checklist')

dotnet build $project -c Release -m:4 -v:q
if ($LASTEXITCODE -ne 0) { throw "Probe build failed." }
$rows = for ($round = 0; $round -lt $Repetitions; $round++) {
    # Rotate first position to spread file-system and font cache effects across fixtures.
    $sequence = for ($index = 0; $index -lt $scenarios.Count; $index++) {
        $scenarios[($index + $round) % $scenarios.Count]
    }
    foreach ($scenario in ($sequence + 'topics')) {
        $iteration = $round + 1
        Write-Host "Run $iteration/$Repetitions - $scenario"
        $json = & $probe $scenario
        if ($LASTEXITCODE -ne 0 -or !$json) { throw "Probe failed for $scenario." }
        $data = $json | ConvertFrom-Json
        $expected = if ($scenario -eq 'topics') { 'repeat' } else { 'settled' }
        if ($data[-1].Phase -ne $expected) { throw "Incomplete sample for $scenario." }
        $data | Select-Object @{ Name = 'Run'; Expression = { $iteration } },
            @{ Name = 'Scenario'; Expression = { $scenario } }, *
    }
}
[void](New-Item -ItemType Directory -Path $output)
try {
    $rows | Export-Csv -LiteralPath (Join-Path $output 'pending.csv') -Encoding utf8
    Rename-Item -LiteralPath (Join-Path $output 'pending.csv') -NewName 'results.csv'
} catch {
    Remove-TemporaryBuild $relative
    throw
}
Write-Output "Results directory: $output"
Limit-MeasurementHistory -Keep $KeepResults
