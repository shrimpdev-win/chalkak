# Run after build.ps1. The checks read release files into memory to avoid locking them.
$ErrorActionPreference = 'Stop'
$dist = Join-Path (Split-Path -Parent $PSScriptRoot) 'dist'
$appPath = Join-Path $dist '찰칵.exe'
$setupPath = Join-Path $dist '찰칵 설치.exe'
$app = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($appPath))
$setup = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setupPath))

if ($app.GetName().Version -ne $setup.GetName().Version) { throw 'App and installer versions differ.' }
$payload = $setup.GetManifestResourceStream('app.exe')
if ($null -eq $payload) { throw 'Installer contains no app.exe resource.' }
try {
    $inside = (Get-FileHash -InputStream $payload -Algorithm SHA256).Hash
    if ($inside -ne (Get-FileHash -LiteralPath $appPath -Algorithm SHA256).Hash) {
        throw 'Embedded app differs from the standalone release.'
    }
} finally { $payload.Dispose() }

$setupType = $setup.GetType('ChalkakSetup.Installer', $true)
$registeredName = $setupType.GetField('DisplayName').GetRawConstantValue()
if ($registeredName -notmatch 'Chalkak' -or $registeredName -notmatch '찰칵') {
    throw "Registered name must remain searchable in both languages: $registeredName"
}

foreach ($assembly in $app, $setup) {
    $folders = $assembly.GetType('Chalkak.CaptureFolder', $true)
    $validate = $folders.GetMethod('IsAbsolute')
    foreach ($path in @('C:\', 'C:\pictures\새 폴더', '\\server\share\shots', 'D:/screenshots')) {
        if (!$validate.Invoke($null, @($path))) { throw "Valid folder rejected: $path" }
    }
    foreach ($path in @('folder', 'C:relative', '\rooted', '\\server', '\\.\pipe\sample',
            'C:\capture\NUL.png', 'C:\shots\name.', 'C:\one|two', 'C:\shots\file:stream')) {
        if ($validate.Invoke($null, @($path))) { throw "Invalid folder accepted: $path" }
    }
}
Write-Output "PASS $($app.GetName().Version) release payload, bilingual name and capture folder checks."

