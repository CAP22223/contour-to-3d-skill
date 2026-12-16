# Run on Windows with the two v1.0.0 ZIPs from Releases in -PackageDirectory.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$PackageDirectory,
    [string]$DshPackageRoot
)
$ErrorActionPreference = 'Stop'
$installer = Join-Path (Split-Path -Parent $PSScriptRoot) 'install.ps1'
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$test = Join-Path $temp ('c3d-test-' + [Guid]::NewGuid().ToString('N'))
$savedDsh = $env:DSH_HOME
$savedAgents = $env:DSH_AGENTS_HOME
$PackageDirectory = (Resolve-Path -LiteralPath $PackageDirectory).Path
[void][IO.Directory]::CreateDirectory($test)
try {
    $env:DSH_HOME = Join-Path $test 'private DSH home'
    $env:DSH_AGENTS_HOME = Join-Path $test 'private agents home'
    $first = Join-Path $test 'project A'
    $second = Join-Path $test 'project B'
    $project = Join-Path $test 'new project'
    $bad = Join-Path $test 'damaged'
    [void][IO.Directory]::CreateDirectory($project)
    [void][IO.Directory]::CreateDirectory($bad)
    foreach ($folder in $first,$second,$project) {
        [void][IO.Directory]::CreateDirectory((Join-Path $folder '.git'))
    }
    $lite = Join-Path $project '.dsh/skills/contour-to-3d-lite'
    $full = Join-Path $project '.dsh/skills/contour-to-3d'
    # A damaged second ZIP must not expose a half-installed pair.
    [IO.File]::Copy((Join-Path (Resolve-Path -LiteralPath $PackageDirectory).Path 'contour-to-3d-lite-Win64.zip'),(Join-Path $bad 'contour-to-3d-lite-Win64.zip'))
    [IO.File]::WriteAllText((Join-Path $bad 'contour-to-3d-Win64.zip'),'bad data')
    $failed=$false
    try { & $installer -ProjectRoot $project -PackageDirectory $bad }
    catch { if ($_.Exception.Message -notlike '*SHA-256 mismatch*') { throw }; $failed=$true }
    if (!$failed -or (Test-Path -LiteralPath $lite) -or (Test-Path -LiteralPath $full)) { throw 'Partial write' }
    if (Test-Path -LiteralPath $env:DSH_HOME) { throw 'Explicit -ProjectRoot wrote to the user profile' }
    & $installer -Scope Project -ProjectRoot $project -PackageDirectory $PackageDirectory -Edition Lite
    if (!(Test-Path -LiteralPath "$lite/terrain.exe") -or (Test-Path -LiteralPath $full)) { throw 'Lite selection failed' }
    # The default install must be shared, even when invoked from inside a project.
    Push-Location -LiteralPath $first
    try { & $installer -PackageDirectory $PackageDirectory }
    finally { Pop-Location }
    $shared = Join-Path $env:DSH_HOME 'skills'
    if (!(Test-Path -LiteralPath "$shared/contour-to-3d/runtime/python311.dll")) { throw 'Missing global Full runtime' }
    Push-Location -LiteralPath $second
    try {
        # A repeat install must not download either package again.
        & $installer -Scope User -PackageDirectory $bad
        foreach ($name in 'contour-to-3d-lite','contour-to-3d') {
            $skill = Join-Path $shared $name
            $outputDir = Join-Path $second $name
            & "$skill/terrain.exe" build "$skill/examples/water/project.json" -o $outputDir
            if ($LASTEXITCODE -ne 0) { throw "Cross-project build failed: $name" }
            foreach ($file in 'index.html','terrain.glb','report.json') {
                if ((Get-Item -LiteralPath (Join-Path $outputDir $file)).Length -le 0) { throw "Empty $name/$file" }
            }
        }
    } finally { Pop-Location }
    if ($DshPackageRoot) {
        & node (Join-Path $PSScriptRoot 'test_dsh_discovery.mjs') $DshPackageRoot $first $second $project
        if ($LASTEXITCODE -ne 0) { throw 'DSH skill discovery failed' }
    }
    foreach ($p in $first,$second) {
        if (Test-Path -LiteralPath (Join-Path $p '.dsh')) { throw 'User installation leaked into a project' }
    }
    # A blocked user path cannot silently turn into a local install.
    $blocked = Join-Path $test 'not a directory'
    [IO.File]::WriteAllText($blocked,'blocked')
    $env:DSH_HOME = $blocked
    $failed = $false
    Push-Location -LiteralPath $first
    try { & $installer -PackageDirectory $PackageDirectory -Edition Lite }
    catch { if ($_.Exception.Message -notlike '*Cannot access DSH User*') { throw }; $failed = $true }
    finally { Pop-Location; $env:DSH_HOME = (Split-Path -Parent $shared) }
    if (!$failed -or (Test-Path -LiteralPath "$first/.dsh")) { throw 'Unexpected scope fallback' }
    Write-Host 'PASS: per-user install, shared builds, idempotency, no silent scope fallback.'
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
    $env:DSH_HOME = $savedDsh
    $env:DSH_AGENTS_HOME = $savedAgents
    $verified=(Resolve-Path -LiteralPath $test).Path
    if ($verified -eq $test -and (Split-Path -Parent $verified) -eq $temp -and
        (Split-Path -Leaf $verified) -match '^c3d-test-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $verified -Recurse -Force
    }
}
