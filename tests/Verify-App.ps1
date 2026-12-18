# Exercise the real selection and OCR pipeline with isolated settings and a test clipboard.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$check = Join-Path $root ("dist\app-check-" + [Guid]::NewGuid().ToString('N') + ".exe")
try {
    & $csc /nologo /warnaserror+ /target:exe /define:OCR_VERIFY /main:AppCheck /codepage:65001 "/out:$check" `
        /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll `
        (Join-Path $root 'src\Chalkak.cs') (Join-Path $root 'src\Lang.cs') (Join-Path $root 'src\Ocr.cs') `
        (Join-Path $PSScriptRoot 'AppCheck.cs')
    if ($LASTEXITCODE -ne 0) { throw 'App test build failed' }
    & $check
    if ($LASTEXITCODE -ne 0) { throw 'App check failed' }
} finally { [IO.File]::Delete($check) }
