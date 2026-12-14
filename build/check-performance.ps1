#Requires -Version 7.0
# Run after the Release build. Each scenario owns its offscreen window and exits before the next starts.
[CmdletBinding()]
param([string]$Previous)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$probe = Join-Path $PSScriptRoot 'SealBot.Performance/bin/Release/net10.0-windows/SealBot.Performance.exe'
$output = Join-Path $root 'obj/performance'
[void](New-Item -ItemType Directory -Force -Path $output)

function Invoke-DesktopSample([string]$Scenario, [string]$Name) {
    $json = & $probe $Scenario
    if ($LASTEXITCODE -ne 0 -or !$json) { throw "Probe failed for $Scenario." }
    $json | Set-Content -LiteralPath (Join-Path $output "$Name.json") -Encoding utf8
    $json | ConvertFrom-Json
}

$startup = 1..3 | ForEach-Object { Invoke-DesktopSample startup "startup-$_" }
$trace = Invoke-DesktopSample trace trace | Where-Object Events -eq 10000
$scroll = Invoke-DesktopSample scroll scroll
$repeat = @($scroll | Where-Object { $_.Timing.Phase -in 'back', 'revisit' })
$history = Invoke-DesktopSample lifecycle lifecycle
if (!$trace.BurstBytes -or $repeat.Count -ne 6 -or $history[-1].Cycles -ne 50 -or
    @($startup | Where-Object StartupMs -gt 0).Count -ne 3) {
    throw 'Incomplete performance sample.'
}

$metrics = [ordered]@{
    StartupMs = ($startup.StartupMs | Sort-Object)[1]
    StartupBytes = ($startup.AllocatedBytes | Sort-Object)[1]
    HiddenNotifications = $trace.Notifications
    TraceBurstMs = $trace.BurstMs
    TraceBurstBytes = $trace.BurstBytes
    RevisitMs = ($repeat.TotalMs | Measure-Object -Sum).Sum
    RevisitBytes = ($repeat.AllocatedBytes | Measure-Object -Sum).Sum
    RevisitDocuments = ($repeat.Documents | Measure-Object -Sum).Sum
    MaxContainers = ($repeat.Timing.Containers | Measure-Object -Maximum).Maximum
    ResetMiB = $history[-1].ManagedMiB
    PriorDocuments = ($history.PriorDocuments | Measure-Object -Maximum).Maximum
    PriorCards = ($history.PriorCards | Measure-Object -Maximum).Maximum
}
$report = Join-Path $output 'metrics.json'
[ordered]@{
    Version = (Get-Item -LiteralPath $probe).VersionInfo.ProductVersion
    Commit = git -C $root rev-parse HEAD
    Metrics = $metrics
} | ConvertTo-Json | Set-Content -LiteralPath $report -Encoding utf8
& (Join-Path $PSScriptRoot 'compare-performance.ps1') -Current $report -Previous $Previous
