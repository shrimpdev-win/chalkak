# Use the production installer with isolated known folders, mutex and HKCU keys.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = (Resolve-Path -LiteralPath (Join-Path $root 'dist')).Path
$id = [guid]::NewGuid().ToString('N')
$box = Join-Path $dist $id
$keys = "Software\Chalkak-Test-$id"
$reg = "HKCU:\$keys\Uninstall\Chalkak"
$run = "HKCU:\$keys\Run"
$engine = Join-Path $box 'engine.exe'
$installed = Join-Path $box 'LocalApplicationData\Programs\Chalkak'
$app = Join-Path $installed '찰칵.exe'
$uninstaller = Join-Path $installed 'uninstall.exe'
$link = Join-Path $box 'DesktopDirectory\Chalkak (찰칵).lnk'
$menu = Join-Path $box 'Programs\Chalkak (찰칵).lnk'
$settings = Join-Path $box 'ApplicationData\Chalkak\settings.txt'
$picture = Join-Path $box 'Pictures\Chalkak\shot.png'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }

function Assert-SetupTest([bool]$ok, [string]$detail) {
    if (!$ok) { throw "Setup check failed. $detail" }
}
function Invoke-SetupTest([string]$flags, [int]$expected = 0, [string]$file = $engine) {
    $start = [Diagnostics.ProcessStartInfo]::new($file, $flags)
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.EnvironmentVariables['CHALKAK_TEST_ROOT'] = $box
    $process = [Diagnostics.Process]::Start($start)
    try {
        if (!$process.WaitForExit(30000)) { throw "Timed out running $flags" }
        Assert-SetupTest ($process.ExitCode -eq $expected) "$flags returned $($process.ExitCode), expected $expected"
        $output = $process.StandardOutput.ReadToEnd().Trim()
        if ($output.Length) { return $output }
    } finally { $process.Dispose() }
}
function Assert-SetupData {
    Assert-SetupTest ([IO.File]::ReadAllText($settings) -ceq "lang=ja`ndir=$(Split-Path $picture)") 'settings changed'
    Assert-SetupTest ((Get-FileHash -LiteralPath $picture).Hash -eq $pictureHash) 'capture changed'
}
function Start-TestWindow([string]$image) {
    $proc = Start-Process -FilePath $image -WindowStyle Hidden -PassThru
    for ($i = 0; $i -lt 100 -and ![IO.File]::Exists("$image.ready"); $i++) { Start-Sleep -Milliseconds 50 }
    Assert-SetupTest ([IO.File]::Exists("$image.ready")) 'test app did not start'
    return $proc
}

New-Item -ItemType Directory -Path $box | Out-Null
try {
    $image = Join-Path $dist '찰칵.exe'
    $hash = (Get-FileHash -LiteralPath $image -Algorithm SHA256).Hash
    $digest = Join-Path $box 'hash'
    [IO.File]::WriteAllText($digest, $hash)
    & $csc /nologo /warnaserror+ /target:winexe /define:SETUP_VERIFY /codepage:65001 "/out:$engine" `
        /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll "/resource:$image,app.exe" `
        "/resource:$digest,app.sha256" (Join-Path $root 'src\Setup.cs') (Join-Path $root 'src\Lang.cs') `
        (Join-Path $PSScriptRoot 'SetupTest.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Setup check build failed' }
    [void][IO.Directory]::CreateDirectory((Split-Path $settings))
    [void][IO.Directory]::CreateDirectory((Split-Path $picture))
    [IO.File]::WriteAllText($settings, "lang=ja`ndir=$(Split-Path $picture)")
    Copy-Item -LiteralPath (Join-Path $root 'docs\icon.png') -Destination $picture
    $pictureHash = (Get-FileHash -LiteralPath $picture).Hash

    foreach ($bad in '/D=C:\path', '/desktop=yes', '/autostart=2', '/desktop /desktop=0',
        '/uninstall /desktop', '/retryOptions', '/modern /inspect /launch', '/modern') {
        Invoke-SetupTest "/S $bad" 87
    }
    Invoke-SetupTest '' 1
    Assert-SetupTest (!(Test-Path -LiteralPath $installed)) 'cancellation or invalid switches installed files'
    Assert-SetupTest ((Invoke-SetupTest '/silent /modern /inspect') -ceq 'ja||0|0') 'fresh install defaults'

    $mutex = [Threading.Mutex]::new($true, "Global\Chalkak.Setup.$([Security.Principal.WindowsIdentity]::GetCurrent().User.Value).$id")
    try { Invoke-SetupTest '/S' 1618 } finally { $mutex.ReleaseMutex(); $mutex.Dispose() }
    Invoke-SetupTest '/S /desktop /autostart'
    Assert-SetupTest ((Get-FileHash -LiteralPath $app).Hash -eq $hash) 'installed app hash'
    Assert-SetupTest ([IO.File]::Exists($menu) -and [IO.File]::Exists($link)) 'shortcut creation'
    Assert-SetupTest ((Get-ItemProperty -LiteralPath $run).Chalkak -ceq ('"' + $app + '"')) 'Run registration'
    $entry = Get-ItemProperty -LiteralPath $reg
    Assert-SetupTest ($entry.DisplayName -ceq 'Chalkak (찰칵)' -and $entry.Publisher -ceq 'shrimpdev' -and `
        $entry.QuietUninstallString -ceq ('"' + $uninstaller + '" /uninstall /silent')) 'registration identity'
    Assert-SetupTest ((Invoke-SetupTest '/silent /modern /inspect') -ceq 'ja|1.3.0|1|1') 'installed options'
    Set-ItemProperty -LiteralPath $reg -Name DisplayVersion -Value '1.3.0.1'
    Invoke-SetupTest '--silent /desktop=0 /autostart=0' 1638
    Assert-SetupTest ([IO.File]::Exists($link)) 'downgrade changed the desktop'

    # Simulate a running old release with unsaved work and another, unrelated copy.
    Set-ItemProperty -LiteralPath $reg -Name DisplayVersion -Value '1.2.0'
    $other = Join-Path $box '찰칵.exe'
    & $csc /nologo /warnaserror+ /target:winexe /codepage:65001 "/out:$other" /r:System.Windows.Forms.dll `
        (Join-Path $PSScriptRoot 'SetupWindow.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Test window build failed' }
    Copy-Item -LiteralPath $other -Destination $app -Force
    $old = Start-TestWindow $app
    $unrelated = Start-TestWindow $other
    try {
        Invoke-SetupTest '--silent'
        Assert-SetupTest ($old.WaitForExit(5000) -and [IO.File]::Exists("$app.quit")) 'missing graceful quit'
        Assert-SetupTest (!$unrelated.HasExited -and ![IO.File]::Exists("$other.quit")) 'unrelated app was closed'
    } finally {
        foreach ($proc in $old, $unrelated) {
            if (!$proc.HasExited) { [void]$proc.CloseMainWindow(); [void]$proc.WaitForExit(31000) }
            $proc.Dispose()
        }
    }
    Assert-SetupTest ((Invoke-SetupTest '/silent /modern /inspect') -ceq 'ja|1.3.0|1|1') 'upgrade changed preferences'
    Assert-SetupData

    # Fail the second image replacement and require the first image and settings to roll back.
    [IO.File]::WriteAllText($app, 'previous version')
    $lock = [IO.File]::OpenRead($uninstaller)
    try { Invoke-SetupTest '/silent /desktop=0 /autostart=0' 2 } finally { $lock.Dispose() }
    Assert-SetupTest ([IO.File]::ReadAllText($app) -ceq 'previous version') 'failed replacement did not roll back'
    Assert-SetupTest ([IO.File]::Exists($link) -and (Get-ItemProperty -LiteralPath $run).Chalkak) 'lost options on rollback'
    Invoke-SetupTest '/silent /desktop=0 /autostart=0'
    Assert-SetupTest ((Invoke-SetupTest '/silent /modern /inspect') -ceq 'ja|1.3.0|0|0') 'explicit off ignored'

    # A conflicting Run value must neither be overwritten nor cause an image reinstall on retry.
    Set-ItemProperty -LiteralPath $run -Name Chalkak -Value 'foreign.exe'
    $modern = '/silent /modern /desktop=1 /autostart=1'
    Assert-SetupTest ((Invoke-SetupTest $modern 1601) -ceq 'options') 'stage 3 failure not reported'
    Assert-SetupTest ((Get-ItemProperty -LiteralPath $run).Chalkak -ceq 'foreign.exe') 'foreign value overwritten'
    Remove-ItemProperty -LiteralPath $run -Name Chalkak
    $lock = [IO.File]::OpenRead($app)
    try { Invoke-SetupTest "$modern /retryOptions" } finally { $lock.Dispose() }
    Assert-SetupTest ((Invoke-SetupTest '/silent /modern /inspect') -ceq 'ja|1.3.0|1|1') 'retry lost options'
    [IO.File]::WriteAllText($app, 'unexpected contents')
    Invoke-SetupTest "$modern /retryOptions" 13
    Invoke-SetupTest '/silent /modern /launch' 13
    Invoke-SetupTest '/silent'
    Assert-SetupData

    Invoke-SetupTest '/uninstall /silent' 0 $uninstaller
    Assert-SetupTest (!(Test-Path $reg) -and ![IO.File]::Exists($app) -and ![IO.File]::Exists($menu) -and `
        ![IO.File]::Exists($link) -and ![IO.File]::Exists($uninstaller)) 'uninstall left managed files'
    Assert-SetupData
    $parent = Split-Path $installed
    for ($i = 0; $i -lt 100 -and @(Get-ChildItem -LiteralPath $parent -Filter 'Chalkak-*.tmp').Count; $i++) {
        Start-Sleep -Milliseconds 50
    }
    Assert-SetupTest (@(Get-ChildItem -LiteralPath $parent -Filter 'Chalkak-*.tmp').Count -eq 0) 'self-removal left a retired image'
    Assert-SetupTest ([IO.File]::Exists("$app.ready") -and [IO.File]::Exists("$app.quit")) 'uninstall removed unrelated files'
    [IO.File]::Delete("$app.ready")
    [IO.File]::Delete("$app.quit")
    [IO.Directory]::Delete($installed)
    [void](New-Item -ItemType Junction -Path $installed -Target (Split-Path $picture))
    try { Invoke-SetupTest '/silent' 183 } finally { [IO.Directory]::Delete($installed) }
    foreach ($folder in (Split-Path $link), (Split-Path $menu)) {
        [IO.Directory]::Delete($folder)
        [void](New-Item -ItemType Junction -Path $folder -Target (Split-Path $picture))
        try {
            Invoke-SetupTest '/silent /desktop' 183
            Assert-SetupTest (![IO.File]::Exists($app) -and !(Test-Path $reg)) 'shortcut junction installed files'
            Assert-SetupTest (@(Get-ChildItem -LiteralPath (Split-Path $picture)).Count -eq 1) 'shortcut wrote outside known folder'
        } finally { [IO.Directory]::Delete($folder) }
    }
    Assert-SetupData
    Write-Output 'PASS isolated setup | CLI | native cancel | mutex | downgrade | graceful update | rollback | retry | integrity | uninstall | junction | data preserved'
} finally {
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($keys, $false)
    $resolved = (Resolve-Path -LiteralPath $box).Path
    if ((Split-Path -Parent $resolved) -ne $dist -or (Split-Path -Leaf $resolved) -ne $id -or `
        ([IO.File]::GetAttributes($resolved) -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Refusing to clean an unexpected test folder'
    }
    function Remove-SetupTestArtifacts([string]$folder) {
        $absolute = [IO.Path]::GetFullPath($folder)
        if (($absolute -ne $resolved -and !$absolute.StartsWith($resolved + '\', [StringComparison]::OrdinalIgnoreCase)) -or
            ([IO.File]::GetAttributes($absolute) -band [IO.FileAttributes]::ReparsePoint)) {
            throw 'Unexpected path inside the test directory'
        }
        foreach ($child in [IO.Directory]::GetDirectories($absolute)) { Remove-SetupTestArtifacts $child }
        foreach ($file in [IO.Directory]::GetFiles($absolute)) { [IO.File]::Delete($file) }
        [IO.Directory]::Delete($absolute)
    }
    Remove-SetupTestArtifacts $resolved
}
