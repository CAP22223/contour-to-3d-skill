# One native build. Input is data only. Never replace an earlier result.
param(
    [Parameter(Mandatory=$true,Position=0)][string]$Plan,
    [Parameter(Position=1)][string]$Image = '',
    [Parameter(Position=2)][string]$OutDir = 'sandbox'
)
$ErrorActionPreference='Stop'
# Backwards-compatible shortcut; the native runner owns discovery and output isolation.
if (!$Image) {
    $pics=@(Get-ChildItem -LiteralPath . -File | Where-Object {$_.Extension -match '^\.(png|jpe?g)$'} | Select-Object -First 2)
    if ($pics.Count -gt 1) {throw 'Specify one source image or use batch.ps1.'}
    if ($pics.Count -eq 1) {$Image=$pics[0].FullName} else {$Image='-'}
}
$prev=[Console]::OutputEncoding
try {
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    & (Join-Path $PSScriptRoot 'map-check.exe') -Sketch $Plan $Image $OutDir
    if ($LASTEXITCODE -ne 0) {exit $LASTEXITCODE}
} finally {[Console]::OutputEncoding=$prev}
