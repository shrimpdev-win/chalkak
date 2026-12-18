# Builds dist\<app>.exe and installer with the C# compiler that ships with Windows. No installs needed.
#   .\build.ps1            release build
#   .\build.ps1 -Debug     dist\debug.exe and dist\debug-setup.exe with render test hooks
param([switch]$Debug)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$name = [string][char]0xCC30 + [char]0xCE75   # app name (kept as code points so this script stays ASCII)
$csc  = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'csc.exe (.NET Framework 4.x) was not found in Windows\Microsoft.NET.'
}
$dist = Join-Path $root 'dist'
$ico  = Join-Path $root 'src\app.ico'
New-Item -ItemType Directory -Force $dist | Out-Null

function Assert-NotLocked([string]$path) {
    if (-not (Test-Path $path)) { return }
    try {
        $s = [System.IO.File]::Open($path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
        $s.Close()
        $s.Dispose()
    } catch {
        throw "Output file is in use ($path). Please quit the running Chalkak and build again."
    }
}

if (-not (Test-Path $ico)) {
    Add-Type -AssemblyName System.Drawing
    $images = New-Object System.Collections.ArrayList
    $sizes = 16, 20, 24, 32, 40, 48, 64, 256
    foreach ($n in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap $n, $n
        $g = $null; $path = $null; $ink = $null; $pen = $null; $ms = $null
        try {
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.SmoothingMode = 'AntiAlias'
            $g.PixelOffsetMode = 'Half'
            $d = [single]($n * 0.46)
            $path = New-Object System.Drawing.Drawing2D.GraphicsPath
            $path.AddArc(0, 0, $d, $d, 180, 90)
            $path.AddArc($n - $d, 0, $d, $d, 270, 90)
            $path.AddArc($n - $d, $n - $d, $d, $d, 0, 90)
            $path.AddArc(0, $n - $d, $d, $d, 90, 90)
            $path.CloseFigure()
            $ink = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0x1F, 0x1E, 0x1C))
            $g.FillPath($ink, $path)
            $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0xF7, 0xF6, 0xF3)), ([single][Math]::Max(1.4, $n * 0.085))
            $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
            $a = [single]($n * 0.27); $b = [single]($n - $a); $l = [single]($n * 0.17)
            $P = { param($x, $y) New-Object System.Drawing.PointF ([single]$x), ([single]$y) }
            $g.DrawLines($pen, [System.Drawing.PointF[]]@((& $P $a ($a + $l)), (& $P $a $a), (& $P ($a + $l) $a)))
            $g.DrawLines($pen, [System.Drawing.PointF[]]@((& $P ($b - $l) $a), (& $P $b $a), (& $P $b ($a + $l))))
            $g.DrawLines($pen, [System.Drawing.PointF[]]@((& $P $b ($b - $l)), (& $P $b $b), (& $P ($b - $l) $b)))
            $g.DrawLines($pen, [System.Drawing.PointF[]]@((& $P ($a + $l) $b), (& $P $a $b), (& $P $a ($b - $l))))
            $ms = New-Object System.IO.MemoryStream
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            [void]$images.Add($ms.ToArray())
        } finally {
            if ($ms)   { $ms.Dispose() }
            if ($pen)  { $pen.Dispose() }
            if ($ink)  { $ink.Dispose() }
            if ($path) { $path.Dispose() }
            if ($g)    { $g.Dispose() }
            $bmp.Dispose()
        }
    }
    $icoTmp = "$ico." + [Guid]::NewGuid().ToString('N') + ".tmp"
    $fs = $null; $w = $null
    try {
        $fs = [System.IO.File]::Create($icoTmp)
        $w = New-Object System.IO.BinaryWriter $fs
        $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
        $offset = 6 + 16 * $sizes.Count
        for ($i = 0; $i -lt $sizes.Count; $i++) {
            $n = $sizes[$i]; if ($n -ge 256) { $n = 0 }
            $w.Write([byte]$n); $w.Write([byte]$n); $w.Write([byte]0); $w.Write([byte]0)
            $w.Write([uint16]1); $w.Write([uint16]32)
            $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
            $offset += $images[$i].Length
        }
        foreach ($img in $images) { $w.Write([byte[]]$img) }
        $w.Close(); $w = $null; $fs = $null
        try { [IO.File]::Move($icoTmp, $ico) }
        catch [IO.IOException] {
            if (-not [IO.File]::Exists($ico)) { throw }
            [IO.File]::Delete($icoTmp)
        }
    } catch {
        if ($w)  { $w.Dispose() }
        if ($fs) { $fs.Dispose() }
        if (Test-Path $icoTmp) { Remove-Item -Force $icoTmp -ErrorAction SilentlyContinue }
        throw
    }
}

$out = Join-Path $dist "$name.exe"
$setup = Join-Path $dist ($name + ' ' + [char]0xC124 + [char]0xCE58 + '.exe')   # "<app> setup.exe" in Korean
$extra = @()
if ($Debug) {
    $out = Join-Path $dist 'debug.exe'
    $setup = Join-Path $dist 'debug-setup.exe'
    $extra = @('/define:DEBUG')
}

Assert-NotLocked $out
Assert-NotLocked $setup

function Publish-Output([string]$source, [string]$target, [string]$backup) {
    if ([IO.File]::Exists($target)) {
        [IO.File]::Replace($source, $target, $backup)
    } else {
        [IO.File]::Move($source, $target)
    }
}

$stage = Join-Path $dist ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
$appImage = Join-Path $stage ([IO.Path]::GetFileName($out))
$setupImage = Join-Path $stage ([IO.Path]::GetFileName($setup))
$oldApp = Join-Path $stage 'previous-app.bak'
$oldSetup = Join-Path $stage 'previous-setup.bak'
try {
    & $csc /nologo /warn:4 /target:winexe /optimize+ /codepage:65001 "/win32icon:$ico" "/win32manifest:$root\src\app.manifest" "/out:$appImage" `
        /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
        $extra (Join-Path $root 'src\Chalkak.cs') (Join-Path $root 'src\Lang.cs') (Join-Path $root 'src\Ocr.cs')
    if ($LASTEXITCODE -ne 0) { throw "build failed" }

    $appHash = Join-Path $stage 'app.sha256'
    [IO.File]::WriteAllText($appHash, (Get-FileHash -LiteralPath $appImage -Algorithm SHA256).Hash, [Text.Encoding]::ASCII)

    & $csc /nologo /warn:4 /target:winexe /optimize+ /codepage:65001 "/win32icon:$ico" "/win32manifest:$root\installer\setup.manifest" "/out:$setupImage" `
        "/resource:$appImage,app.exe" "/resource:$appHash,app.sha256" `
        /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
        $extra (Join-Path $root 'src\Setup.cs') (Join-Path $root 'src\Lang.cs')
    if ($LASTEXITCODE -ne 0) { throw "setup build failed" }

    # Keep competing builds from publishing interleaved pairs.
    $buildLock = [IO.FileStream]::new("$out.build-lock", [IO.FileMode]::OpenOrCreate,
        [IO.FileAccess]::ReadWrite, [IO.FileShare]::None, 1, [IO.FileOptions]::DeleteOnClose)
    try {
        Publish-Output $appImage $out $oldApp
        try { Publish-Output $setupImage $setup $oldSetup }
        catch {
            if ([IO.File]::Exists($oldApp)) { [IO.File]::Replace($oldApp, $out, $appImage) }
            else { [IO.File]::Delete($out) }
            throw
        }
        [IO.File]::Delete($oldApp)
        [IO.File]::Delete($oldSetup)
    } finally { $buildLock.Dispose() }
    Write-Host "built $out"
    Write-Host "built $setup"
} finally {
    [IO.File]::Delete((Join-Path $stage 'app.sha256'))
    [IO.File]::Delete($appImage)
    [IO.File]::Delete($setupImage)
    # Leave backups available if restoring a previous output also failed.
    if ([IO.Directory]::GetFileSystemEntries($stage).Length -eq 0) { [IO.Directory]::Delete($stage) }
}
