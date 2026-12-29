# Windows PowerShell 5.1. Data files are never run as scripts.
# .\batch.ps1 -InputDir '.\作品' -OutputDir '.\成果' [-Manifest '.\方案.json'] [-TimeoutSeconds 120]
# Optional UTF-8 manifest: [{"image":"画.png","plan":"花园;课堂 自动;配景 少"}]
[CmdletBinding()]
param(
    [Parameter(Mandatory,Position=0)][ValidateNotNullOrEmpty()][string]$InputDir,
    [Parameter(Mandatory,Position=1)][ValidateNotNullOrEmpty()][string]$OutputDir,
    [string]$Manifest,
    [ValidateRange(1,3600)][int]$TimeoutSeconds = 120
)
$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false,$true)
$exe = [IO.Path]::Combine($PSScriptRoot,'map-check.exe')

function Resolve-LocalPath([string]$Path) {
    if ($Path -match '^[\\/]{2}') { throw '请使用本机磁盘上的目录和文件。' }
    $provider = $null
    $drive = $null
    $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path,[ref]$provider,[ref]$drive)
    if ($provider.Name -ne 'FileSystem' -or $full -notmatch '^[A-Za-z]:[\\/]' -or
        [IO.DriveInfo]::new([IO.Path]::GetPathRoot($full)).DriveType -eq 'Network') {
        throw '请使用本机磁盘上的目录和文件。'
    }
    return $full
}

function New-BatchFolder([string]$Target) {
    # Reserve a fresh folder atomically, even when two batches start together.
    $base = $Target.TrimEnd([char[]]'\/')
    if ($base.Length -lt 3) { throw '输出路径应为新目录名。' }
    $parent = [IO.Path]::GetDirectoryName($base)
    $fresh = [IO.Path]::Combine($parent,'.ct3-' + [Guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($fresh)
    try {
        for ($i = 1; $i -le 9999; $i++) {
            $candidate = if ($i -eq 1) { $base } else { "$base-$i" }
            if ([IO.Directory]::Exists($candidate) -or [IO.File]::Exists($candidate)) { continue }
            try {
                [IO.Directory]::Move($fresh,$candidate)
                return $candidate
            } catch [IO.IOException] {
                if (![IO.Directory]::Exists($candidate) -and ![IO.File]::Exists($candidate)) { throw }
            }
        }
        throw '同名输出目录过多，请另取目录名。'
    } finally {
        if ([IO.Directory]::Exists($fresh)) { [IO.Directory]::Delete($fresh) }
    }
}

function Read-LocalText([string]$Path,[int]$Limit) {
    $file = [IO.FileInfo]::new($Path)
    if (!$file.Exists -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw '找不到普通本地文本文件。'
    }
    if ($file.Length -gt $Limit) { throw "文本过大，最大 $Limit 字节。" }
    return [IO.File]::ReadAllText($Path,$utf8).Trim()
}

function Get-FileDigest([string]$Path,[switch]$SourceImage) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::OpenRead($Path)
        try {
            if ($SourceImage) {
                # GDI+ often reports "out of memory" for plain text with an image extension.
                $header = [byte[]]::new(8)
                $read = $stream.Read($header,0,8)
                $signature = [BitConverter]::ToString($header)
                if ($read -ne 8 -or ($signature -ne '89-50-4E-47-0D-0A-1A-0A' -and !$signature.StartsWith('FF-D8-FF'))) {
                    throw '图片文件头无效，请检查文件是否损坏或重新导出 PNG、JPEG。'
                }
                $stream.Position = 0
            }
            return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')
        }
        finally { $stream.Dispose() }
    } finally { $sha.Dispose() }
}

function Invoke-QuickBuild([string]$Folder,[string]$Image,[string]$Plan) {
    $request = [IO.Path]::Combine($Folder,'request.json')
    $data = ConvertTo-Json -Compress -InputObject @{image=$Image;plan=$Plan}
    [IO.File]::WriteAllText($request,$data,$utf8)
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.WorkingDirectory = $PSScriptRoot
    $start.FileName = $exe
    $start.Arguments = '-Quick "' + $request + '"'
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.WindowStyle = 'Hidden'
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $job = [Diagnostics.Process]::Start($start)
    try {
        # Drain both streams without waiting on a full pipe. result.json is authoritative.
        $job.BeginOutputReadLine()
        $job.BeginErrorReadLine()
        if (!$job.WaitForExit($TimeoutSeconds * 1000)) {
            throw [TimeoutException]::new("单图生成超过 $TimeoutSeconds 秒。")
        }
        $code = $job.ExitCode
    } finally {
        try {
            if (!$job.HasExited) {
                try { $job.Kill() } catch [InvalidOperationException] { if (!$job.HasExited) { throw } }
                if (!$job.WaitForExit(5000)) { throw '生成器未能及时退出。' }
            }
        } finally { $job.Dispose() }
    }
    $path = [IO.Path]::Combine($Folder,'result.json')
    if (![IO.File]::Exists($path)) { throw "未收到生成回执，退出码 $code。" }
    $receipt = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($path,$utf8))
    if ($code -ne 0 -or $receipt.status -ne 'READY') {
        if ($receipt.reason -match '内存不足|out of memory') { throw "请核对原图是否损坏或分辨率过高。生成器回执 $($receipt.reason)" }
        if ($receipt.reason) { throw [string]$receipt.reason }
        throw "生成失败，退出码 $code。"
    }
    $page = [IO.Path]::Combine($Folder,'index.html')
    if ($receipt.offline -ne $true -or ![IO.File]::Exists($page) -or
        [IO.FileInfo]::new($page).Length -ne $receipt.bytes -or
        (Get-FileDigest $page) -ne $receipt.sha256) { throw '离线网页校验失败。' }
    return $receipt
}

$source = Resolve-LocalPath $InputDir
$target = Resolve-LocalPath $OutputDir
if (![IO.File]::Exists($exe)) { throw '请将 batch.ps1 和技能包中的 map-check.exe 放在同一目录。' }
if (![IO.Directory]::Exists($source)) { throw '输入目录不存在。' }
$names = [Collections.Generic.List[string]]::new()
foreach ($path in [IO.Directory]::EnumerateFiles($source)) {
    if ([IO.Path]::GetExtension($path) -match '^\.(png|jpe?g)$') { $names.Add([IO.Path]::GetFileName($path)) }
}
if (!$names.Count) { throw '输入目录内没有 PNG、JPG 或 JPEG 图片。' }
$names.Sort([StringComparer]::Ordinal)
$plans = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
if ($Manifest) {
    $text = Read-LocalText (Resolve-LocalPath $Manifest) 4MB
    if (!$text.StartsWith('[')) { throw '清单须为 JSON 数组，每项含 image 和 plan。' }
    $rows = ConvertFrom-Json -InputObject $text
    foreach ($row in $rows) {
        $key = $row.image
        if ($key -isnot [string] -or $names.BinarySearch($key,[StringComparer]::Ordinal) -lt 0) { throw "清单中的图片名须与输入文件名完全一致。请核对 $key" }
        if ($plans.ContainsKey($key)) { throw "清单重复指定了 $key" }
        $plans.Add($key,$row.plan)
    }
}

$dest = New-BatchFolder $target
$records = [Collections.Generic.List[object]]::new()
$batch = [ordered]@{
    status='RUNNING'; startedUtc=[DateTime]::UtcNow.ToString('o'); finishedUtc=$null
    inputDir=$source; timeoutSeconds=$TimeoutSeconds; total=$names.Count; succeeded=0; failed=0
    files=$null
}
Write-Output "输出目录 $dest"
try {
    foreach ($name in $names) {
        $timer = [Diagnostics.Stopwatch]::StartNew()
        $id = ($records.Count + 1).ToString('D3')
        $image = [IO.Path]::Combine($source,$name)
        $stage = [IO.Path]::Combine($dest,".build-$id")
        $entry = [ordered]@{
            id=$id; image=$name; imageSha256=$null; planSource='default'; plan=$null
            status='FAILED'; reason=$null; elapsedMs=0; output=$null; sha256=$null; notes=@()
        }
        try {
            $file = [IO.FileInfo]::new($image)
            if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw '请提供本机原图，跳过链接文件。' }
            if ($file.Length -ge 40MB) { throw '单图应小于 40 MiB。' }
            $entry.imageSha256 = Get-FileDigest $image -SourceImage
            if ($plans.ContainsKey($name)) {
                $entry.planSource = 'manifest'
                $plan = $plans[$name]
            } else {
                $plan = "作品$id;课堂 自动;配景 少"
                foreach ($sidecar in @("$image.txt",[IO.Path]::ChangeExtension($image,'.txt'))) {
                    if ([IO.File]::Exists($sidecar)) {
                        $entry.planSource = [IO.Path]::GetFileName($sidecar)
                        $plan = Read-LocalText $sidecar 64KB
                        break
                    }
                }
            }
            if ($plan -isnot [string] -or !$plan.Trim() -or $plan.Length -gt 8000) { throw '方案应为 1 至 8000 字符的文本。' }
            $entry.plan = $plan.Trim()
            [void][IO.Directory]::CreateDirectory($stage)
            $r = Invoke-QuickBuild $stage $image $entry.plan
            $entry.notes = @($r.notes | Where-Object { $_ } | Select-Object -Unique)
            $entry.summary = [ordered]@{
                offline=$r.offline; bytes=$r.bytes; placed=$r.placed; labels=$r.labels; blocks=$r.blocks
                routes=$r.routes; actors=$r.actors; dashes=$r.dashes; regions=$r.sketch.regions; inferred=$r.sketch.inferred; unresolved=$r.sketch.unresolved
            }
            [IO.File]::Move([IO.Path]::Combine($stage,'index.html'),[IO.Path]::Combine($dest,"$id.html"))
            $entry.output = "$id.html"
            $entry.sha256 = $r.sha256
            $entry.status = 'READY'
            $batch.succeeded++
        } catch [TimeoutException] {
            $entry.status = 'TIMEOUT'
            $entry.reason = $_.Exception.Message
            $batch.failed++
        } catch {
            $entry.reason = $_.Exception.Message
            $batch.failed++
        } finally {
            if ([IO.Directory]::Exists($stage)) {
                try {
                    foreach ($part in 'request.json','result.json','scene.json','preview.png','index.html') {
                        [IO.File]::Delete([IO.Path]::Combine($stage,$part))
                    }
                    [IO.Directory]::Delete($stage)
                } catch { Write-Warning "请检查临时目录 $stage" }
            }
            $entry.elapsedMs = $timer.ElapsedMilliseconds
            $records.Add($entry)
        }
        Write-Output "[$id/$($names.Count)] $($entry.status) $($entry.elapsedMs) ms"
    }
    $batch.status = if (!$batch.failed) { 'READY' } elseif ($batch.succeeded) { 'PARTIAL' } else { 'FAILED' }
} finally {
    if ($batch.status -eq 'RUNNING') { $batch.status = 'INTERRUPTED' }
    $batch.finishedUtc = [DateTime]::UtcNow.ToString('o')
    $batch.files = $records.ToArray()
    $report = [IO.Path]::Combine($dest,'batch.json')
    [IO.File]::WriteAllText($report,(ConvertTo-Json -Depth 12 -InputObject $batch),$utf8)
}
Write-Output "成功 $($batch.succeeded)，失败 $($batch.failed)。本地清单 $report"
if ($batch.failed) { exit 2 }
exit 0