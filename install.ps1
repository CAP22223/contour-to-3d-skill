#Requires -Version 5.1
# Contour to 3D for DeepSeek Harness. Default: current DSH user, all projects.
[CmdletBinding()]
param(
    [string]$ProjectRoot = (Get-Location).Path,
    [ValidateSet('Both','Full','Lite')][string]$Edition = 'Both',
    [string]$PackageDirectory,
    [ValidateSet('User','Project')][string]$Scope = 'User'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$version = 'v2.1.0'
$baseUrl = "https://github.com/CAP22223/contour-to-3d-skill/releases/download/$version"
# Pin the ZIPs to this reviewed release. These are the same files as the manual downloads.
$packages = @(
    @{ Mode='Lite'; Name='contour-to-3d-lite'
       Archive='a8b64880270b1ed9f4650373bb9448b5b9d710c5ee59c0ff2a5873e8a30201d0'
       Program='4a053461bcf49d2adceb15cd6ce16ff2a0c90b62ed59a9d79001ab8f45ec00cb'
       Controller='399c76c22ae91d1dda9c0cb085da70da77f17d8ad531bfdf4d190ae653ce04f9'
       Viewer='cc4e153e0ec7799416661898c651885e9f12718156c7339e21eaf3473618a088'
       Labels='0ba2e02dde0ced5c5646246035bd05a00b37a72d84c7548048641ad973cf92ca'
       Tools='5a42b08644bf98b71c2f9c9f0de1aa9b74872fa59c8942444679913886d5de6d'
       Guide='0ab681238e776e84a114ba67690803fffdaac32449dc9da40142d433d55afe8a'
       Handbook='98c1234113444111addd811b2ad91eef146ef4f67cdb66bd65b4c611f9d863c6'
       Modes='03979099c943b0ff595b28953161e7684d7f7a6b3eb2a86effb85ebdb17c2baa' }
    @{ Mode='Full'; Name='contour-to-3d'
       Archive='0f9e0fb8f379f3b9e86d558d63c2d58a8ff3beb2a668a8a4e9ca6b0f81e408dc'
       Program='ed3f6ed16c8682078275d1688a7532c04e3360f1aa9bc65c23ccdc939c7fb7db'
       Controller='399c76c22ae91d1dda9c0cb085da70da77f17d8ad531bfdf4d190ae653ce04f9'
       Viewer='af8f348124842b87d0080e2fb0cb21678b4e7e7c9ba1e222dde30bc344846101'
       Labels='0ba2e02dde0ced5c5646246035bd05a00b37a72d84c7548048641ad973cf92ca'
       Tools='5a42b08644bf98b71c2f9c9f0de1aa9b74872fa59c8942444679913886d5de6d'
       Guide='b78bcbc5062f8c64fb92a57481feafced48e0bd1785bdfd2cdc423510caa1b5f'
       Handbook='97fd6e114850f75331854d42e08340d65e632abbe9ad862d52f802b449c10af4'
       Modes='03979099c943b0ff595b28953161e7684d7f7a6b3eb2a86effb85ebdb17c2baa'
       Grid='4a053461bcf49d2adceb15cd6ce16ff2a0c90b62ed59a9d79001ab8f45ec00cb' }
)
function Get-ContourDirectory([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force
    if (!$item.PSIsContainer -or $item.PSProvider.Name -ne 'FileSystem' -or
        ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected a regular directory: $Path"
    }
    return $item.FullName
}
function Get-ContourDshHome {
    # Match DSH's default user skill root. Never resolve a relative DSH_HOME
    # against an arbitrary clone or workspace when installing across projects.
    $dir = $env:DSH_HOME
    if ([string]::IsNullOrWhiteSpace($dir)) { $dir = '~\.dsh' }
    if ($dir -eq '~') { $dir = $HOME }
    elseif ($dir -match '^~[\\/]') { $dir = Join-Path $HOME $dir.Substring(2) }
    if ($dir -notmatch '^([a-zA-Z]:[\\/]|[\\/]{2}[^\\/]+[\\/][^\\/]+)') {
        throw 'DSH_HOME must be absolute or start with ~/ for a user install. Check the DSH user skill location.'
    }
    $absolute = [IO.Path]::GetFullPath($dir)
    if ($absolute.TrimEnd('\','/') -eq [IO.Path]::GetPathRoot($absolute).TrimEnd('\','/')) {
        throw 'Refusing to use a drive root as DSH_HOME.'
    }
    return $absolute.TrimEnd('\','/')
}
function Assert-ContourFile([string]$Path, [string]$Hash) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Missing file: $Path" }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Hash) {
        throw "SHA-256 mismatch: $Path"
    }
}
function Get-ContourPackage([string]$Name, [string]$Path) {
    if ($PackageDirectory) {
        [IO.File]::Copy((Join-Path $PackageDirectory $Name),$Path)
        return
    }
    $url = "$baseUrl/$Name"
    Write-Host "Downloading $url"
    # Prefer native HTTPS. Existing runtimes are optional transport fallbacks
    # for shells where the Windows HTTP stack is unavailable. No pip or npm.
    foreach ($method in 'PowerShell','Node','Python','PowerShell') {
        try {
            if ($method -eq 'PowerShell') {
                Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $Path -TimeoutSec 420
            } elseif ($method -eq 'Node') {
                $node = Get-Command node.exe -CommandType Application -ErrorAction SilentlyContinue
                if (!$node) { continue }
                $code = "const fs=require('fs'),{pipeline}=require('stream/promises'); fetch(process.argv[1],{signal:AbortSignal.timeout(420000)}).then(r=>{if(!r.ok||!r.url.startsWith('https://')) throw Error();return pipeline(r.body,fs.createWriteStream(process.argv[2]))}).catch(()=>process.exitCode=1)"
                & $node.Source -e $code $url $Path
                if ($LASTEXITCODE -ne 0) { throw 'Node download failed' }
            } else {
                $python = Get-Command python.exe -CommandType Application -ErrorAction SilentlyContinue
                if (!$python -or $python.Source -match '\\Microsoft\\WindowsApps\\') { continue }
                $code = "import shutil, sys, urllib.request; r=urllib.request.urlopen(sys.argv[1],timeout=120); assert r.geturl().startswith('https://'); shutil.copyfileobj(r,open(sys.argv[2],'wb'))"
                & $python.Source -I -S -B -c $code $url $Path
                if ($LASTEXITCODE -ne 0) { throw 'Python download failed' }
            }
            Write-Host "Downloaded $Name via $method."
            return
        } catch {
            Write-Warning "$method could not download $Name."
        }
    }
    throw "Cannot download $url. Retry using -PackageDirectory with the official Win64 ZIPs."
}
function Test-ContourBundle([string]$Path, $Package) {
    Assert-ContourFile (Join-Path $Path 'terrain.exe') $Package.Program
    Assert-ContourFile (Join-Path $Path 'SKILL.md') $Package.Guide
    Assert-ContourFile (Join-Path $Path 'workflow.md') $Package.Handbook
    Assert-ContourFile (Join-Path $Path 'multi-map.md') $Package.Modes
    if ($Package.Mode -eq 'Full') { Assert-ContourFile (Join-Path $Path 'terrain-grid.exe') $Package.Grid }
    Assert-ContourFile (Join-Path $Path 'map-check.exe') $Package.Controller
    Assert-ContourFile (Join-Path $Path 'assets/viewer.html') $Package.Viewer
    Assert-ContourFile (Join-Path $Path 'assets/labels.js') $Package.Labels
    Assert-ContourFile (Join-Path $Path 'scene-tools.html') $Package.Tools
    foreach ($file in 'assets/viewer.html','examples/water/project.json','map-admission.md','multi-map.md','LICENSE','NOTICE','RIGHTS.md') {
        if (!(Test-Path -LiteralPath (Join-Path $Path $file) -PathType Leaf)) { throw "Incomplete package: $Path" }
    }
    if ($Package.Mode -eq 'Full' -and !(Test-Path -LiteralPath (Join-Path $Path 'runtime/python311.dll') -PathType Leaf)) {
        throw "Missing bundled runtime: $Path"
    }
}
function Test-ContourBuild([string]$Path, [string]$Out) {
    $bin = Join-Path $Path 'terrain.exe'
    $source = Join-Path $Path 'examples/water/project.json'
    # Inherit stdout directly. Some DSH workspaces prohibit OS pipes to native programs.
    & $bin build $source -o $Out
    if ($LASTEXITCODE -ne 0) { throw "Example failed: $bin" }
    foreach ($name in 'index.html','terrain.glb','report.json') {
        if ((Get-Item -LiteralPath (Join-Path $Out $name)).Length -le 0) { throw "Empty output: $name" }
    }
    $report = Get-Content -LiteralPath (Join-Path $Out 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($report.labels.Count -ne 3) { throw 'Expected three example place labels.' }
}
if ($env:OS -ne 'Windows_NT' -or ![Environment]::Is64BitOperatingSystem) {
    throw 'This installer needs Windows x64.'
}
# Keep earlier explicit -ProjectRoot commands project-local.
if ($PSBoundParameters.ContainsKey('ProjectRoot')) {
    if ($PSBoundParameters.ContainsKey('Scope') -and $Scope -ne 'Project') {
        throw 'Use -ProjectRoot only with -Scope Project. For a user install omit -ProjectRoot.'
    }
    $Scope = 'Project'
}
if ($PackageDirectory) { $PackageDirectory = Get-ContourDirectory $PackageDirectory }
if ($Scope -eq 'Project') {
    $dsh = Join-Path (Get-ContourDirectory $ProjectRoot) '.dsh'
} else {
    $dsh = Get-ContourDshHome
}
$skills = Join-Path $dsh 'skills'
Write-Host "DSH $Scope skill directory: $skills"
try {
    foreach ($dir in $dsh,$skills) {
        if (!(Test-Path -LiteralPath $dir)) { [void][IO.Directory]::CreateDirectory($dir) }
        [void](Get-ContourDirectory $dir)
    }
} catch {
    throw "Cannot access DSH $Scope directory $skills. Check write permission. No fallback to another scope. $_"
}
if ($Scope -eq 'User') { Write-Host 'Project skills with matching names take precedence. Verify in a new project.' }
$pending = @()
foreach ($pkg in $packages) {
    if ($Edition -ne 'Both' -and $Edition -ne $pkg.Mode) { continue }
    $target = Join-Path $skills $pkg.Name
    if (Test-Path -LiteralPath $target) {
        [void](Get-ContourDirectory $target)
        try { Test-ContourBundle $target $pkg }
        catch { throw "Existing skill left unchanged: $target. Inspect it before retrying. $_" }
        Write-Host "Already present, retained: $target"
    } else { $pending += $pkg }
}
if (!$pending.Count) { return }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$work = Join-Path $skills ('.c3d-' + [Guid]::NewGuid().ToString('N').Substring(0,12))
if (Test-Path -LiteralPath $work) { throw 'Unexpected staging directory.' }
[void][IO.Directory]::CreateDirectory($work)
try {
    foreach ($pkg in $pending) {
        $name = $pkg.Name + '-Win64.zip'
        $zip = Join-Path $work $name
        Get-ContourPackage $name $zip
        Assert-ContourFile $zip $pkg.Archive
        Write-Host "SHA-256 OK: $name"
        [IO.Compression.ZipFile]::ExtractToDirectory($zip, $work)
        $stage = Join-Path $work $pkg.Name
        Test-ContourBundle $stage $pkg
        Test-ContourBuild $stage (Join-Path $work ('check-' + $pkg.Mode))
        Write-Host "Water example passed: $($pkg.Name)"
    }
    # Register only after all new packages pass. Directory.Move refuses to replace a target.
    foreach ($pkg in $pending) {
        $stage = Get-ContourDirectory (Join-Path $work $pkg.Name)
        $dest = [IO.Path]::GetFullPath((Join-Path $skills $pkg.Name))
        if ((Split-Path -Parent $stage) -ne $work -or (Split-Path -Parent $dest) -ne $skills) {
            throw 'Unexpected install path.'
        }
        [IO.Directory]::Move($stage,$dest)
        Write-Host "Installed $version $($pkg.Name) in $dest"
    }
} finally {
    if ((Test-Path -LiteralPath $work) -and (Get-ContourDirectory $work) -eq $work -and
        (Split-Path -Parent $work) -eq $skills -and (Split-Path -Leaf $work) -match '^\.c3d-[0-9a-f]{12}$') {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
Write-Host "DSH $Scope skills installed in $skills. Confirm discovery in a fresh DSH session."
