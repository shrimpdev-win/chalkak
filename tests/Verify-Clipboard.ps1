# Link the application with an isolated clipboard test target.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$check = Join-Path $root ("dist\clipboard-check-" + [Guid]::NewGuid().ToString('N') + ".exe")
try {
    & $csc /nologo /warnaserror+ /target:exe /main:ClipboardCheck /codepage:65001 "/out:$check" `
        /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll `
        (Join-Path $root 'src\Chalkak.cs') (Join-Path $root 'src\Lang.cs') (Join-Path $root 'src\Ocr.cs') `
        (Join-Path $PSScriptRoot 'ClipboardCheck.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Clipboard test build failed' }
    & $check
    if ($LASTEXITCODE -ne 0) { throw 'Clipboard check failed' }
} finally { [IO.File]::Delete($check) }
