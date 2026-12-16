param(
    [Parameter(Mandatory=$true)][string]$Zig,
    [Parameter(Mandatory=$true)][string]$Include
)
$ErrorActionPreference="Stop"
$Zig=(Resolve-Path -LiteralPath $Zig).Path
$Include=(Resolve-Path -LiteralPath $Include).Path
if(-not (Test-Path -LiteralPath (Join-Path $Include 'nlohmann\json.hpp'))){throw "Set -Include to the root for nlohmann/json 3.12.0."}
$root=(Get-Item -LiteralPath $PSScriptRoot).Parent.FullName
$work=Join-Path $root "obj"
New-Item -Path $work -ItemType Directory -Force |Out-Null
$staging=Join-Path $work "terrain.exe"
$kernel=Join-Path $work "net.o"
Push-Location -LiteralPath $root
try{
 & $Zig c++ -std=c++17 -O3 -DNDEBUG -c src/net.cpp -o $kernel
 if($LASTEXITCODE -ne 0){throw "Unable to compile inference kernel."}
 & $Zig c++ src/main.cpp src/terrain.rc $kernel -Isrc "-I$Include" -std=c++17 -DNDEBUG -O2 -s -municode -lole32 -lwindowscodecs -lcomdlg32 -lshell32 -luser32 -lgdi32 -luuid -o $staging
 if($LASTEXITCODE -ne 0){throw "Unable to build."}
 Copy-Item -LiteralPath $staging -Destination (Join-Path $root 'terrain.exe')
 & $staging --version
}
finally{Pop-Location}

