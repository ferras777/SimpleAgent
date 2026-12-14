#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Current,
    [string]$Previous
)

$ErrorActionPreference = 'Stop'
$report = Get-Content -LiteralPath $Current -Raw | ConvertFrom-Json -AsHashtable
$baseline = @{}
if ($Previous) {
    $baseline = Get-Content -LiteralPath $Previous -Raw | ConvertFrom-Json -AsHashtable
}

# Broad ceilings guard against losing batching, virtualization or cleanup. Timings are advisory.
$limits = [ordered]@{
    StartupBytes = 16MB
    HiddenNotifications = 0
    TraceBurstBytes = 16MB
    RevisitBytes = 96MB
    RevisitDocuments = 30
    MaxContainers = 48
    ResetMiB = 32
    PriorDocuments = 2
    PriorCards = 2
}
$failures = @()
$lines = @("### SealBot $($report.Version)", '')
if ($baseline.Metrics) {
    $lines += "Compared with $($baseline.Version) at $($baseline.Commit)."
} else {
    $lines += 'First available sample. Only absolute limits apply.'
}
$lines += '', '| Metric | Current | Previous | Change | Limit |', '|---|---:|---:|---:|---:|'
foreach ($name in (@($limits.Keys) + @('StartupMs', 'TraceBurstMs', 'RevisitMs'))) {
    $value = $report.Metrics[$name]
    if ($null -eq $value -or ![double]::IsFinite($value) -or $value -lt 0) { throw "Invalid metric $name" }
    $limit = $limits[$name]
    if ($null -ne $limit -and $value -gt $limit) {
        $failures += "$name exceeded $limit ($value)"
    }
    $old = $null
    $change = ''
    if ($baseline.Metrics) { $old = $baseline.Metrics[$name] }
    if ($old -gt 0) {
        $percent = 100 * ($value / $old - 1)
        $change = '{0:+0.0;-0.0;0}%' -f $percent
        if ($percent -gt 25) { Write-Warning "$name increased by $change" }
    }
    $lines += '| {0} | {1:0.##} | {2:0.##} | {3} | {4} |' -f $name, $value, $old, $change, $limit
}
$lines
if ($env:GITHUB_STEP_SUMMARY) { $lines | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Encoding utf8 }
if ($failures.Count) { throw ($failures -join ', ') }
