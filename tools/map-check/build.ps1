#Requires -Version 5.1
# Build a standalone copy of the two Win64 editions' common map controller.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDirectory,[switch]$FullDetail)
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc -PathType Leaf)) {throw 'Windows x64 .NET Framework C# compiler required.'}
$root = [IO.Path]::GetFullPath($OutputDirectory)
[void][IO.Directory]::CreateDirectory($root)
$target = Join-Path $root 'map-check.exe'
if (Test-Path -LiteralPath $target) { throw 'Use a new output directory. Existing program retained.' }
$inputFiles = @('Concept.cs','geo.cs','bridge.cs','ViewerProtocol.cs','Receipts.cs','AnchorFile.cs','App.cs','References.cs','Scenes.cs','Package.cs','RoofCandidates.cs','AutoMap.cs','MapLayers.cs','VectorTile.cs','DisplayCuts.cs','Components.cs','LandmarkSources.cs','LandmarkCatalog.cs','RegionFile.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
$inputFiles += Join-Path $PSScriptRoot 'Diagram.cs'
$inputFiles += Join-Path $PSScriptRoot 'QuickPlan.cs'
$inputFiles += Join-Path $PSScriptRoot 'QuickTrace.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchInk.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchContours.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchRelief.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchDistrict.cs'
$inputFiles += Join-Path $PSScriptRoot 'FineWays.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchLevels.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchBrief.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchPalette.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchShore.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchHints.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchSpace.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchStreetInk.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchBanks.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchClusters.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchGround.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchSheet.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchFills.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchWalls.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchMarks.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchPaving.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchBlocks.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchTracks.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchRooms.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchCampus.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchPlan.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchLayout.cs'
$inputFiles += Join-Path $PSScriptRoot 'SketchNotes.cs'
$inputFiles += Join-Path $PSScriptRoot 'Studio.cs'
$inputFiles += Join-Path $PSScriptRoot 'Garden.cs'
$inputFiles += Join-Path $PSScriptRoot 'Finish.cs'
$inputFiles += Join-Path $PSScriptRoot 'SandboxBlocks.cs'
$inputFiles += Join-Path $PSScriptRoot 'SandboxLand.cs'
$inputFiles += Join-Path $PSScriptRoot 'SheetRecognition.cs'
$inputFiles += Join-Path $PSScriptRoot 'SceneInput.cs'
$inputFiles += Join-Path $PSScriptRoot 'SceneFrame.cs'
$inputFiles += Join-Path $PSScriptRoot 'SceneIntent.cs'
$inputFiles += Join-Path $PSScriptRoot 'SceneRelations.cs'
$inputFiles += Join-Path $PSScriptRoot 'WalkChecks.cs'
$inputFiles += Join-Path $PSScriptRoot 'SupportFeet.cs'
$inputFiles += Join-Path $PSScriptRoot 'SiteRecovery.cs'
$inputFiles += "/resource:$(Join-Path $PSScriptRoot 'SiteRecovery.js'),SiteRecovery.js"
$inputFiles += "/resource:$(Join-Path $PSScriptRoot 'WalkHints.js'),WalkHints.js"
$editionFlags = @()
if ($FullDetail) {
    $inputFiles += Join-Path $PSScriptRoot 'SheetDetail.cs'
    $editionFlags += '/define:CT3_FULL'
}
# Only a -Concept run decompresses the offline viewer; no extra runtime files.
$bundle = Join-Path $PSScriptRoot 'concept'
function Read-ConceptSource([string]$name) {
    [IO.File]::ReadAllText((Join-Path $bundle $name),[Text.Encoding]::UTF8)
}
$template = Read-ConceptSource 'template.html'
$engine = Read-ConceptSource 'three.min.js'
$notice = Read-ConceptSource 'THREE-LICENSE.txt'
$client = (@('planner.js','app.js') | ForEach-Object {Read-ConceptSource $_}) -join [Environment]::NewLine
$template = $template.Replace('/*__CSS__*/',(Read-ConceptSource 'style.css')).Replace('/*__THREE__*/',("/*! "+$notice+" */"+[Environment]::NewLine+$engine)).Replace('/*__APP__*/',$client)
$resource = Join-Path $root 'Concept.gz'
$stream = [System.IO.File]::Open($resource,[IO.FileMode]::CreateNew)
try {
    $gz = New-Object IO.Compression.GZipStream($stream,[IO.Compression.CompressionLevel]::Optimal)
    try {
        $buf = [Text.Encoding]::UTF8.GetBytes($template)
        $gz.Write($buf,0,$buf.Length)
    } finally {$gz.Dispose()}
} finally {$stream.Dispose()}
& $csc /nologo "/resource:$resource,Concept.gz" /optimize+ /target:exe /platform:x64 /utf8output /codepage:65001 "/out:$target" /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.IO.Compression.dll "/r:$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" "/r:$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" @editionFlags @inputFiles
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $target -PathType Leaf)) {throw 'Controller build failed.'}
Write-Output $target
