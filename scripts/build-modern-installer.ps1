# Build the self-contained x64 WebView2 wrapper around the tested native engine.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$manifest = Join-Path $root 'installer\Cargo.toml'
$target = Join-Path $root 'installer\target'
$version = [regex]::Match([IO.File]::ReadAllText($manifest), '(?m)^version = "(\d+\.\d+\.\d+)"').Groups[1].Value
if (!$version) { throw 'Missing package version' }
$filename = "Chalkak_${version}_x64-setup.exe"
$output = Join-Path $dist $filename

& (Join-Path $root 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Native build failed' }
& cargo build --release --locked --manifest-path $manifest --target-dir $target
if ($LASTEXITCODE -ne 0) { throw 'Modern installer build failed' }

$compiled = Join-Path $target 'release\chalkak-setup.exe'
$sha = (Get-FileHash -LiteralPath $compiled -Algorithm SHA256).Hash
$stage = Join-Path $dist ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
$candidate = Join-Path $stage $filename
$backup = Join-Path $stage 'previous.bak'
try {
    [IO.File]::Copy($compiled, $candidate)
    if ((Get-FileHash -LiteralPath $candidate -Algorithm SHA256).Hash -ne $sha) {
        throw 'The staged wrapper differs from the Cargo output'
    }
    # Verify the candidate before replacing a known-good local installer.
    & (Join-Path $root 'tests\Verify-Release.ps1') -RequireModern -ModernPath $candidate
    if ([IO.File]::Exists($output)) {
        [IO.File]::Replace($candidate, $output, $backup)
    } else {
        [IO.File]::Move($candidate, $output)
    }
    if ((Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash -ne $sha) {
        throw 'Published installer differs from the verified candidate'
    }
    [IO.File]::Delete($backup)
    Write-Output "PASS $output | SHA-256 $sha"
} finally {
    [IO.File]::Delete($candidate)
    if ([IO.Directory]::GetFileSystemEntries($stage).Length -eq 0) { [IO.Directory]::Delete($stage) }
}
