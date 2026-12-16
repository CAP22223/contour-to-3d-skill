# Run on Windows with the two v1.0.0 ZIPs from Releases in -PackageDirectory.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$PackageDirectory)
$ErrorActionPreference = 'Stop'
$installer = Join-Path (Split-Path -Parent $PSScriptRoot) 'install.ps1'
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$test = Join-Path $temp ('c3d-test-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($test)
try {
    $project = Join-Path $test 'new project'
    $bad = Join-Path $test 'damaged'
    [void][IO.Directory]::CreateDirectory($project)
    [void][IO.Directory]::CreateDirectory($bad)
    $lite = Join-Path $project '.dsh/skills/contour-to-3d-lite'
    $full = Join-Path $project '.dsh/skills/contour-to-3d'
    # A damaged second ZIP must not expose a half-installed pair.
    [IO.File]::Copy((Join-Path (Resolve-Path -LiteralPath $PackageDirectory).Path 'contour-to-3d-lite-Win64.zip'),(Join-Path $bad 'contour-to-3d-lite-Win64.zip'))
    [IO.File]::WriteAllText((Join-Path $bad 'contour-to-3d-Win64.zip'),'bad data')
    $failed=$false
    try { & $installer -ProjectRoot $project -PackageDirectory $bad }
    catch { if ($_.Exception.Message -notlike '*SHA-256 mismatch*') { throw }; $failed=$true }
    if (!$failed -or (Test-Path -LiteralPath $lite) -or (Test-Path -LiteralPath $full)) { throw 'Partial write' }
    & $installer -ProjectRoot $project -PackageDirectory $PackageDirectory -Edition Lite
    if (!(Test-Path -LiteralPath "$lite/terrain.exe") -or (Test-Path -LiteralPath $full)) { throw 'Lite selection failed' }
    [IO.File]::WriteAllText("$lite/keep.txt",'local')
    & $installer -ProjectRoot $project -PackageDirectory $PackageDirectory
    if (!(Test-Path -LiteralPath "$full/runtime/python311.dll")) { throw 'Missing packaged runtime' }
    & $installer -ProjectRoot $project -PackageDirectory $bad
    if ([IO.File]::ReadAllText("$lite/keep.txt") -ne 'local') { throw 'Local file changed' }
    [IO.File]::WriteAllText("$lite/SKILL.md",'different skill')
    $failed=$false
    try { & $installer -ProjectRoot $project -PackageDirectory $PackageDirectory }
    catch { if ($_.Exception.Message -notlike '*Existing skill left unchanged*') { throw }; $failed=$true }
    if (!$failed -or [IO.File]::ReadAllText("$lite/SKILL.md") -ne 'different skill') { throw 'Conflict not protected' }
    Write-Host 'PASS: integrity, no partial install, Lite only, both packages, repeat and conflict handling.'
} finally {
    $verified=(Resolve-Path -LiteralPath $test).Path
    if ($verified -eq $test -and (Split-Path -Parent $verified) -eq $temp -and
        (Split-Path -Leaf $verified) -match '^c3d-test-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $verified -Recurse -Force
    }
}
