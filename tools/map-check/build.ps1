#Requires -Version 5.1
# Build a standalone copy of the two Win64 editions' common map controller.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc -PathType Leaf)) {throw 'Windows x64 .NET Framework C# compiler required.'}
$root = [IO.Path]::GetFullPath($OutputDirectory)
[void][IO.Directory]::CreateDirectory($root)
$target = Join-Path $root 'map-check.exe'
if (Test-Path -LiteralPath $target) { throw 'Use a new output directory. Existing program retained.' }
$inputFiles = @('geo.cs','bridge.cs','ViewerProtocol.cs','Receipts.cs','AnchorFile.cs','App.cs','References.cs','Scenes.cs','Package.cs','RoofCandidates.cs','AutoMap.cs','MapLayers.cs','VectorTile.cs','DisplayCuts.cs','Components.cs','LandmarkSources.cs','LandmarkCatalog.cs','RegionFile.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $csc /nologo /optimize+ /target:exe /platform:x64 /utf8output /codepage:65001 "/out:$target" /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.IO.Compression.dll "/r:$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" "/r:$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" @inputFiles
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $target -PathType Leaf)) {throw 'Controller build failed.'}
Write-Output $target
