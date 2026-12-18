# Exercise the unmodified release package, without clicking Install or writing user settings.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$version = [regex]::Match([IO.File]::ReadAllText((Join-Path $root 'installer\Cargo.toml')),
    '(?m)^version = "(\d+\.\d+\.\d+)"').Groups[1].Value
$wrapper = Join-Path $root "dist\Chalkak_${version}_x64-setup.exe"
$folder = Join-Path $root ("dist\modern-smoke-" + [guid]::NewGuid().ToString('N'))
if (!('ChalkakChecks.Window' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

namespace ChalkakChecks
{
    public static class Window
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        struct Monitor { public uint Size; public Rect Screen, Work; public uint Flags; }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref Point origin);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr handle, ref Monitor info);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
        delegate bool Callback(IntPtr hwnd, IntPtr param);
        [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb, IntPtr param);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hwnd);

        public static IntPtr FindCard(int processId)
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows(delegate(IntPtr hwnd, IntPtr unused) {
                uint owner;
                GetWindowThreadProcessId(hwnd, out owner);
                Rect rect;
                if (owner == processId && IsWindowVisible(hwnd) && GetWindowTextLength(hwnd) > 0 &&
                    GetWindowRect(hwnd, out rect) && rect.Right - rect.Left > 100 && rect.Bottom - rect.Top > 100)
                    found = hwnd;
                return found == IntPtr.Zero;
            }, IntPtr.Zero);
            return found;
        }

        public static string MeasureAndClose(IntPtr hwnd)
        {
            IntPtr previous = SetThreadDpiAwarenessContext(new IntPtr(-4));
            try
            {
                Rect rect;
                Monitor monitor = new Monitor { Size = (uint)Marshal.SizeOf(typeof(Monitor)) };
                Point origin = new Point();
                if (!GetClientRect(hwnd, out rect) || !ClientToScreen(hwnd, ref origin) ||
                    !GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref monitor))
                    throw new Exception("Missing installer work area");
                rect.Left += origin.X;
                rect.Right += origin.X;
                rect.Top += origin.Y;
                rect.Bottom += origin.Y;
                Rect area = monitor.Work;
                if (rect.Left < area.Left || rect.Right > area.Right || rect.Top < area.Top || rect.Bottom > area.Bottom ||
                    Math.Abs(rect.Left + rect.Right - area.Left - area.Right) > 4 ||
                    Math.Abs(rect.Top + rect.Bottom - area.Top - area.Bottom) > 4)
                    throw new Exception(String.Format("Installer [{0},{1},{2},{3}] vs work area [{4},{5},{6},{7}] at {8} DPI",
                        rect.Left, rect.Top, rect.Right, rect.Bottom,
                        area.Left, area.Top, area.Right, area.Bottom, GetDpiForWindow(hwnd)));
                return (rect.Right - rect.Left) + "x" + (rect.Bottom - rect.Top) + " at " + GetDpiForWindow(hwnd) + " DPI";
            }
            finally
            {
                SetThreadDpiAwarenessContext(previous);
                PostMessage(hwnd, 0x10, IntPtr.Zero, IntPtr.Zero);
            }
        }
    }
}
'@
}

function Start-ChalkakWizardCheck([string]$flags) {
    $start = [Diagnostics.ProcessStartInfo]::new($wrapper, $flags)
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
    $start.EnvironmentVariables['TEMP'] = $folder
    $start.EnvironmentVariables['TMP'] = $folder
    # The child must clear this invalid override before probing the real runtime.
    $start.EnvironmentVariables['WEBVIEW2_BROWSER_EXECUTABLE_FOLDER'] = (Join-Path $folder 'missing-runtime')
    return [Diagnostics.Process]::Start($start)
}

New-Item -ItemType Directory -Path $folder | Out-Null
try {
    foreach ($flags in '/D=invalid', '/S /desktop=2', '/S /modern /inspect', '/silent /uninstall /autostart') {
        $process = Start-ChalkakWizardCheck $flags
        try {
            if (!$process.WaitForExit(30000) -or $process.ExitCode -ne 87) { throw "Accepted an invalid argument $flags" }
        } finally { $process.Dispose() }
    }
    $process = Start-ChalkakWizardCheck ''
    try {
        $timeout = [Diagnostics.Stopwatch]::StartNew()
        $handle = [IntPtr]::Zero
        while (!$process.HasExited -and $timeout.Elapsed.TotalSeconds -lt 30) {
            $handle = [ChalkakChecks.Window]::FindCard($process.Id)
            if ($handle -ne [IntPtr]::Zero) { break }
            Start-Sleep -Milliseconds 40
        }
        if ($handle -eq [IntPtr]::Zero) { throw 'The release WebView2 window did not appear.' }
        $layout = [ChalkakChecks.Window]::MeasureAndClose($handle)
        if (!$process.WaitForExit(30000) -or $process.ExitCode -notin 1,1638) {
            throw "Unexpected cancel exit $($process.ExitCode)"
        }
    } finally {
        if (!$process.HasExited) { [void]$process.WaitForExit(10000) }
        $process.Dispose()
    }
    if (@(Get-ChildItem -LiteralPath $folder -Force -Filter 'Chalkak-*').Count) {
        throw 'Installer left a staging or WebView2 profile directory'
    }
    Write-Output "PASS packaged wizard | exit 87 | WEBVIEW2_ override cleared | centered $layout | cancel | staging cleanup"
} finally {
    if ([IO.Directory]::GetFileSystemEntries($folder).Length -eq 0) { [IO.Directory]::Delete($folder) }
}
