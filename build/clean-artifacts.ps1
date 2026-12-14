#Requires -Version 7.0
# Root-level obj may also contain local evaluation reports. Include it only on request.
[CmdletBinding(SupportsShouldProcess)]
param([switch]$Clean, [switch]$IncludeRoot)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'BuildArtifacts.psm1') -Force
$root = Split-Path -Parent $PSScriptRoot
[xml]$solution = Get-Content -LiteralPath (Join-Path $root 'SimpleAgent.slnx') -Raw
$projects = $solution.SelectNodes('/Solution//Project[@Path]')
if (!$projects.Count) { throw 'No projects found in SimpleAgent.slnx.' }

$directories = foreach ($project in $projects) {
    $relative = $project.GetAttribute('Path').Replace('\', '/')
    if ($relative -notmatch '^((src|tests|build)/[\w-][\w.-]*)/[\w.-]+\.csproj$') {
        throw "Unexpected project path $relative"
    }
    $directory = $Matches[1]
    if (!(Test-Path -LiteralPath (Join-Path $root $relative) -PathType Leaf)) {
        throw "Missing project $relative"
    }
    "$directory/bin"
    "$directory/obj"
}
if ($IncludeRoot) { $directories += 'bin', 'obj' }

$targets = foreach ($relative in ($directories | Sort-Object -Unique)) {
    $path = Get-ArtifactPath $relative
    if (!(Test-Path -LiteralPath $path)) { continue }
    $size = Get-ChildItem -LiteralPath $path -File -Recurse -Force | Measure-Object Length -Sum
    [pscustomobject]@{ Relative = $relative; Path = $path; Bytes = [long]$size.Sum }
}
foreach ($target in $targets) {
    '{0,10:N1} MiB  {1}' -f ($target.Bytes / 1MB), $target.Path
}
$total = ($targets | Measure-Object Bytes -Sum).Sum
'{0} directories, {1:N2} GiB total' -f @($targets).Count, ($total / 1GB)
if (!$Clean) {
    'Preview only. Pass -Clean to remove the listed directories.'
    return
}

$failed = @()
foreach ($target in $targets) {
    if ($PSCmdlet.ShouldProcess($target.Path, 'Remove build output recursively')) {
        $path = Get-ArtifactPath $target.Relative
        if ($path -ne $target.Path) { throw "Target changed: $path" }
        try {
            Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction Stop
        } catch {
            Write-Warning $_.Exception.Message
            $failed += $path
        }
    }
}
if ($failed.Count) { throw "Close running applications and retry: $($failed -join ', ')" }
