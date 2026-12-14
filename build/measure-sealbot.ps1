# Run outside CI on an idle Windows desktop. Each sample starts a new process.
param(
    [ValidateRange(1, 20)]
    [int]$Repetitions = 3
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $PSScriptRoot 'SealBot.Performance'
$probe = Join-Path $project 'bin/Release/net10.0-windows/SealBot.Performance.exe'
$output = Join-Path $root "obj/measure-sealbot/$([Guid]::NewGuid().ToString('N'))"
$scenarios = @('plain', 'markdown', 'checklist')

dotnet build $project -c Release -m:4 -v:q
if ($LASTEXITCODE -ne 0) { throw "Probe build failed." }
[void](New-Item -ItemType Directory -Path $output)
Write-Output "Results directory: $output"
for ($round = 0; $round -lt $Repetitions; $round++) {
    # Rotate first position to spread file-system and font cache effects across fixtures.
    $sequence = for ($index = 0; $index -lt $scenarios.Count; $index++) {
        $scenarios[($index + $round) % $scenarios.Count]
    }
    foreach ($scenario in ($sequence + 'topics')) {
        $iteration = $round + 1
        Write-Output "Run $iteration/$Repetitions - $scenario"
        $json = & $probe $scenario
        if ($LASTEXITCODE -ne 0 -or !$json) { throw "Probe failed for $scenario." }
        $data = $json | ConvertFrom-Json
        $expected = if ($scenario -eq 'topics') { 'repeat' } else { 'settled' }
        if ($data[-1].Phase -ne $expected) { throw "Incomplete sample for $scenario." }
        $data | Select-Object @{ Name = 'Run'; Expression = { $iteration } },
            @{ Name = 'Scenario'; Expression = { $scenario } }, * |
            Export-Csv -LiteralPath (Join-Path $output 'results.csv') -Append -Encoding utf8
    }
}
