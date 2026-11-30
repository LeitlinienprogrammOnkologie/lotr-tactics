<#
.SYNOPSIS
Downloads the third-party map data the app uses and checks every file against its pinned SHA-256 hash.

.DESCRIPTION
The raw map layers aren't committed, because this repo is public and ME-GIS has no licence (see
docs/design.md §13). Each manifest in data/gis/*.manifest.json pins a source at an exact commit and
lists its files with their hashes, so every machine gets identical inputs. Runs depend on that for
determinism.

Files that are already present with the right hash are skipped. A file that is missing or doesn't
match is downloaded again, and the script fails if the download doesn't match its pinned hash.

.PARAMETER Manifest
Manifest file(s) to fetch. By default, every data/gis/*.manifest.json.

.PARAMETER Destination
Overrides the manifest's destination folder, for example to test into a scratch folder.

.PARAMETER Force
Downloads every file again, even ones already present with the right hash.

.EXAMPLE
./tools/fetch-map-data.ps1
#>
[CmdletBinding()]
param(
    [string[]] $Manifest,
    [string] $Destination,
    [switch] $Force
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'   # Invoke-WebRequest is much faster without the progress bar.

$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $Manifest) {
    $Manifest = Get-ChildItem -Path (Join-Path $repoRoot 'data/gis') -Filter '*.manifest.json' | ForEach-Object FullName
}
if (-not $Manifest) { throw "No manifests found in data/gis/." }

$failures = 0
foreach ($manifestPath in $Manifest) {
    $m = Get-Content -Raw -Path $manifestPath | ConvertFrom-Json
    $target = if ($Destination) { $Destination } else { Join-Path $repoRoot $m.destination }
    New-Item -ItemType Directory -Force -Path $target | Out-Null

    Write-Host "$($m.name) @ $($m.commit.Substring(0, 7)) -> $target"
    foreach ($file in $m.files) {
        $path = Join-Path $target $file.path
        if (-not $Force -and (Test-Path $path) -and
            (Get-FileHash -Algorithm SHA256 -Path $path).Hash -eq $file.sha256) {
            Write-Host "  ok        $($file.path)"
            continue
        }

        $partial = "$path.part"
        try {
            Invoke-WebRequest -UseBasicParsing -Uri ($m.baseUrl + $file.path) -OutFile $partial
            $hash = (Get-FileHash -Algorithm SHA256 -Path $partial).Hash
            if ($hash -ne $file.sha256) {
                throw "hash mismatch: expected $($file.sha256), got $($hash.ToLowerInvariant())"
            }
            Move-Item -Force -Path $partial -Destination $path
            Write-Host "  fetched   $($file.path) ($([math]::Ceiling($file.bytes / 1KB)) KB)"
        }
        catch {
            Remove-Item -Force -ErrorAction SilentlyContinue -Path $partial
            Write-Warning "  FAILED    $($file.path): $($_.Exception.Message)"
            $failures++
        }
    }
}

if ($failures) {
    Write-Host "$failures file(s) failed to download or verify." -ForegroundColor Red
    exit 1
}
Write-Host "All map data present and verified."
