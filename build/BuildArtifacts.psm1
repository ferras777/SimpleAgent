#Requires -Version 7.0

function Get-ArtifactPath {
    param([Parameter(Mandatory)][string]$Relative)

    $root = Split-Path -Parent $PSScriptRoot
    $relative = $Relative.Replace('\', '/')
    if ($relative -notmatch '^((src|tests|build)/[\w-][\w.-]*/)?(bin|obj)$' -and
        $relative -notmatch '^obj/(measure-sealbot|publish-checks)(/[0-9a-f]{32})?$') {
        throw "Unexpected build directory $relative"
    }
    $path = $root
    foreach ($segment in $relative.Split('/')) {
        $path = Join-Path $path $segment
        if (Test-Path -LiteralPath $path) {
            $entry = Get-Item -Force -LiteralPath $path -ErrorAction Stop
            if (!$entry.PSIsContainer -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                throw "Expected a local directory at $path"
            }
        }
    }
    $full = [IO.Path]::GetFullPath($path)
    if (!$full.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path outside solution $full"
    }
    return $full
}

function Remove-TemporaryBuild {
    [CmdletBinding(SupportsShouldProcess)]
    param([Parameter(Mandatory)][string]$Relative)

    if ($Relative -notmatch '^obj/(measure-sealbot|publish-checks)/[0-9a-f]{32}$') {
        throw "Expected a temporary run directory, got $Relative"
    }
    $path = Get-ArtifactPath $Relative
    if ((Test-Path -LiteralPath $path) -and $PSCmdlet.ShouldProcess($path, 'Remove temporary run')) {
        Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction Stop
    }
}

function Limit-MeasurementHistory {
    param([ValidateRange(1, 100)][int]$Keep = 5)

    $parent = Get-ArtifactPath 'obj/measure-sealbot'
    if (!(Test-Path -LiteralPath $parent)) { return }
    $reports = foreach ($folder in Get-ChildItem -LiteralPath $parent -Directory) {
        if ($folder.Name -notmatch '^[0-9a-f]{32}$' -or $folder.LinkType) { continue }
        $items = @(Get-ChildItem -LiteralPath $folder.FullName -Force)
        if ($items.Count -eq 1 -and $items[0].Name -eq 'results.csv' -and
            !$items[0].PSIsContainer -and !$items[0].LinkType) {
            $items[0]
        }
    }
    foreach ($report in ($reports | Sort-Object LastWriteTimeUtc -Descending | Select-Object -Skip $Keep)) {
        $dir = Get-ArtifactPath "obj/measure-sealbot/$($report.Directory.Name)"
        if ($dir -ne $report.DirectoryName) { throw "Unexpected report directory $dir" }
        Remove-Item -LiteralPath $report.FullName -ErrorAction Stop
        # Never recursively delete a historical report directory if a writer added another file.
        if (!(Get-ChildItem -LiteralPath $dir -Force)) { [IO.Directory]::Delete($dir, $false) }
    }
}

Export-ModuleMember -Function Get-ArtifactPath, Remove-TemporaryBuild, Limit-MeasurementHistory
