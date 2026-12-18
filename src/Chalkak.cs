// 찰칵 — 가장 단순한 화면 캡처
// 빌드: build.ps1 (Windows 기본 내장 C# 컴파일러 사용, 추가 설치 없음)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("Chalkak (찰칵)")]
[assembly: AssemblyProduct("Chalkak (찰칵)")]
[assembly: AssemblyDescription("Chalkak - a tiny screenshot tool for Windows")]
[assembly: AssemblyCompany("shrimpdev")]
[assembly: AssemblyCopyright("Copyright © 2026 shrimpdev. GPL-3.0-only.")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

namespace Chalkak
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MINMAXINFO
        {
            public POINT Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
        }

        public delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
        public delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId,
            uint eventThread, uint time);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint first, uint last,
            IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(
            IntPtr hwnd, StringBuilder text, int max);

        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterClipboardFormatW(string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowExW(
            uint exStyle, string className, string title, uint style, int x, int y, int w, int h,
            IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
        [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr window);
        [DllImport("user32.dll")] public static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] public static extern bool CloseClipboard();
        [DllImport("user32.dll")] public static extern bool EmptyClipboard();
        [DllImport("user32.dll")] public static extern IntPtr SetClipboardData(uint format, IntPtr data);
        [DllImport("kernel32.dll")] public static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
        [DllImport("kernel32.dll")] public static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")] public static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")] public static extern IntPtr GlobalFree(IntPtr memory);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();
        [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr hwnd, IntPtr rgn, bool redraw);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, uint rop);
        [DllImport("msimg32.dll")] public static extern bool AlphaBlend(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int sw, int sh, int blend);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmGetRect(IntPtr hwnd, int attr, out RECT value, int size);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmGetInt(IntPtr hwnd, int attr, out int value, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr hwnd, out uint key, out byte alpha, out uint flags);
    }

    sealed class Palette
    {
        public Color Bg, Surface, Line, Ink, Muted, Hover;

        public static Palette Get(bool dark)
        {
            Palette p = new Palette();
            if (dark)
            {
                p.Bg = Color.FromArgb(0x1F, 0x1F, 0x1D);
                p.Surface = Color.FromArgb(0x2A, 0x2A, 0x27);
                p.Line = Color.FromArgb(0x3B, 0x3A, 0x36);
                p.Ink = Color.FromArgb(0xEC, 0xEA, 0xE4);
                p.Muted = Color.FromArgb(0xA1, 0x9E, 0x96);
                p.Hover = Color.FromArgb(0x33, 0x32, 0x2F);
            }
            else
            {
                p.Bg = Color.FromArgb(0xF7, 0xF6, 0xF3);
                p.Surface = Color.FromArgb(0xED, 0xEB, 0xE6);
                p.Line = Color.FromArgb(0xDB, 0xD8, 0xD1);
                p.Ink = Color.FromArgb(0x1F, 0x1E, 0x1C);
                p.Muted = Color.FromArgb(0x66, 0x63, 0x5C);
                p.Hover = Color.FromArgb(0xE8, 0xE6, 0xE0);
            }
            return p;
        }

        public static bool SystemIsDark()
        {
            try
            {
                object v = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1);
                return v is int && (int)v == 0;
            }
            catch { return false; }
        }

        public static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }

    static class Draw
    {
        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, RectangleF r, float rad, Color c)
        {
            using (GraphicsPath p = Round(r, rad))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        static Pen IconPen(Color c, float u)
        {
            Pen pen = new Pen(c, 1.5f * u);
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
            return pen;
        }

        static PointF P(RectangleF b, float u, float x, float y)
        {
            return new PointF(b.X + x * u, b.Y + y * u);
        }

        // 모든 아이콘은 16×16 격자 기준
        public static void Viewfinder(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
            {
                g.DrawLines(pen, new PointF[] { P(b, u, 2, 6), P(b, u, 2, 2.5f), P(b, u, 5.5f, 2.5f) });
                g.DrawLines(pen, new PointF[] { P(b, u, 10.5f, 2.5f), P(b, u, 14, 2.5f), P(b, u, 14, 6) });
                g.DrawLines(pen, new PointF[] { P(b, u, 14, 10), P(b, u, 14, 13.5f), P(b, u, 10.5f, 13.5f) });
                g.DrawLines(pen, new PointF[] { P(b, u, 5.5f, 13.5f), P(b, u, 2, 13.5f), P(b, u, 2, 10) });
            }
        }

        public static void Check(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
                g.DrawLines(pen, new PointF[] { P(b, u, 2.5f, 8.5f), P(b, u, 6.5f, 12), P(b, u, 13.5f, 4.5f) });
        }

        public static void Exclaim(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
                g.DrawLine(pen, P(b, u, 8, 2), P(b, u, 8, 10));
            using (Brush brush = new SolidBrush(c))
                g.FillEllipse(brush, b.X + 6.8f * u, b.Y + 12.4f * u, 2.4f * u, 2.4f * u);
        }

        public static void Cross(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
            {
                g.DrawLine(pen, P(b, u, 4, 4), P(b, u, 12, 12));
                g.DrawLine(pen, P(b, u, 12, 4), P(b, u, 4, 12));
            }
        }

        public static void Shrink(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
            using (GraphicsPath outer = Round(new RectangleF(b.X + 1.5f * u, b.Y + 3 * u, 13 * u, 10 * u), 2 * u))
                g.DrawPath(pen, outer);
            FillRound(g, new RectangleF(b.X + 8 * u, b.Y + 8 * u, 4.5f * u, 3 * u), 0.8f * u, c);
        }

        public static void Expand(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
            {
                g.DrawLines(pen, new PointF[] { P(b, u, 9, 3), P(b, u, 13, 3), P(b, u, 13, 7) });
                g.DrawLine(pen, P(b, u, 13, 3), P(b, u, 9.2f, 6.8f));
                g.DrawLines(pen, new PointF[] { P(b, u, 7, 13), P(b, u, 3, 13), P(b, u, 3, 9) });
                g.DrawLine(pen, P(b, u, 3, 13), P(b, u, 6.8f, 9.2f));
            }
        }

        public static void Sliders(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
            {
                g.DrawLine(pen, P(b, u, 2, 5), P(b, u, 8.5f, 5));
                g.DrawLine(pen, P(b, u, 12.5f, 5), P(b, u, 14, 5));
                g.DrawEllipse(pen, b.X + 8.7f * u, b.Y + 3.2f * u, 3.6f * u, 3.6f * u);
                g.DrawLine(pen, P(b, u, 2, 11), P(b, u, 3.5f, 11));
                g.DrawLine(pen, P(b, u, 7.5f, 11), P(b, u, 14, 11));
                g.DrawEllipse(pen, b.X + 3.7f * u, b.Y + 9.2f * u, 3.6f * u, 3.6f * u);
            }
        }

        public static void Chevron(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
                g.DrawLines(pen, new PointF[] { P(b, u, 6, 3.5f), P(b, u, 10.5f, 8), P(b, u, 6, 12.5f) });
        }

        public static void Monitor(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
            {
                using (GraphicsPath body = Round(new RectangleF(b.X + 1.5f * u, b.Y + 2.5f * u, 13 * u, 9 * u), 1.5f * u))
                    g.DrawPath(pen, body);
                g.DrawLine(pen, P(b, u, 5.5f, 14), P(b, u, 10.5f, 14));
            }
        }

        public static void TextOcr(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen p = IconPen(c, u))
            {
                g.DrawLine(p, b.X + 2*u, b.Y + 3*u, b.X + 14*u, b.Y + 3*u);
                g.DrawLine(p, b.X + 8*u, b.Y + 3*u, b.X + 8*u, b.Y + 14*u);
                g.DrawLine(p, b.X + 5*u, b.Y + 14*u, b.X + 11*u, b.Y + 14*u);
            }
        }

        public static void CopyIcon(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen p = IconPen(c, u))
            {
                g.DrawLines(p, new PointF[] { new PointF(b.X + 4*u, b.Y + 11*u),
                    new PointF(b.X + 2*u, b.Y + 11*u), new PointF(b.X + 2*u, b.Y + 2*u),
                    new PointF(b.X + 10*u, b.Y + 2*u), new PointF(b.X + 10*u, b.Y + 4*u) });
                g.DrawRectangle(p, b.X + 5*u, b.Y + 5*u, 9*u, 9*u);
            }
        }

        public static void ActionIcon(Graphics g, Hit hit, RectangleF box, Color color)
        {
            switch (hit)
            {
                case Hit.Ocr: TextOcr(g, box, color); break;
                case Hit.Screen: Monitor(g, box, color); break;
                case Hit.Folder: Folder(g, box, color); break;
                case Hit.Recopy: CopyIcon(g, box, color); break;
                default: Viewfinder(g, box, color); break;
            }
        }

        public static void Folder(Graphics g, RectangleF b, Color c)
        {
            float u = b.Width / 16f;
            using (Pen pen = IconPen(c, u))
                g.DrawPolygon(pen, new PointF[] {
                    P(b, u, 2, 4), P(b, u, 6.3f, 4), P(b, u, 8, 5.8f), P(b, u, 14, 5.8f),
                    P(b, u, 14, 12.5f), P(b, u, 2, 12.5f) });
        }
    }

    // A raw PNG and a bottom-up, DWORD-aligned 24-bit BITMAPINFOHEADER + pixel array.
    // Both buffers are complete before we take the clipboard lock.
    sealed class ClipboardImage
    {
        const int MaxSide = 8192, MaxPixels = 16777216;
        public const int MaxPngBytes = (int)(7.8 * 1024 * 1024);
        public readonly byte[] Png, Dib;
        public readonly bool Fitted;

        ClipboardImage(byte[] png, byte[] dib, bool fitted)
        {
            Png = png;
            Dib = dib;
            Fitted = fitted;
        }

        public static Size FitSize(Size source)
        {
            double scale = Math.Min(1, (double)MaxSide / Math.Max(source.Width, source.Height));
            scale = Math.Min(scale, Math.Sqrt(MaxPixels / ((double)source.Width * source.Height)));
            return Scale(source, scale);
        }

        static Size Scale(Size size, double scale)
        {
            return new Size(Math.Max(1, (int)(size.Width * scale)), Math.Max(1, (int)(size.Height * scale)));
        }

        static Bitmap Resize(Bitmap source, Size size)
        {
            Bitmap result = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
            try
            {
                using (Graphics g = Graphics.FromImage(result))
                using (ImageAttributes edges = new ImageAttributes())
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    edges.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(source, new Rectangle(Point.Empty, size), 0, 0, source.Width, source.Height,
                        GraphicsUnit.Pixel, edges);
                }
                return result;
            }
            catch { result.Dispose(); throw; }
        }

        static byte[] EncodeDib(Bitmap bitmap)
        {
            int w = bitmap.Width, h = bitmap.Height;
            int stride = checked((w * 3 + 3) & ~3);
            byte[] data = new byte[checked(40 + h * stride)];
            using (BinaryWriter header = new BinaryWriter(new MemoryStream(data)))
            {
                header.Write(40);
                header.Write(w);
                header.Write(h);
                header.Write((short)1);
                header.Write((short)24);
                header.Write(0); // BI_RGB
                header.Write(h * stride);
            }
            BitmapData bits = bitmap.LockBits(new Rectangle(0, 0, w, h),
                ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                for (int y = 0; y < h; y++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), data, 40 + (h - 1 - y) * stride, w * 3);
            }
            finally { bitmap.UnlockBits(bits); }
            return data;
        }

        public static ClipboardImage Encode(Bitmap source, bool fit, out byte[] originalPng)
        {
            originalPng = null;
            Size size = fit ? FitSize(source.Size) : source.Size;
            for (;;)
            {
                using (Bitmap scaled = size == source.Size ? null : Resize(source, size))
                {
                    Bitmap image = scaled ?? source;
                    byte[] png;
                    using (MemoryStream stream = new MemoryStream())
                    {
                        image.Save(stream, ImageFormat.Png);
                        png = stream.ToArray();
                    }
                    if (scaled == null) originalPng = png;
                    if (!fit || png.Length <= MaxPngBytes)
                        return new ClipboardImage(png, EncodeDib(image), scaled != null);
                    size = Scale(size, 0.75);
                }
            }
        }
    }

    enum StatusKind { None, Ok, Partial, Error, Busy }

    enum Hit { None, Capture, Ocr, Recopy, Screen, Toggle, Close, Folder, Preview, Settings, Header }

    static class Foreground
    {
        static string ClassName(IntPtr hwnd)
        {
            StringBuilder name = new StringBuilder(256);
            Native.GetClassName(hwnd, name, name.Capacity);
            return name.ToString();
        }

        internal static bool MatchesRemote(string windowClass, string process, string title)
        {
            return windowClass == "TscShellContainerClass" ||
                String.Equals(process, "parsecd", StringComparison.OrdinalIgnoreCase) ||
                String.Equals(process, "rustdesk", StringComparison.OrdinalIgnoreCase) ||
                (String.Equals(process, "tailnet-desk", StringComparison.OrdinalIgnoreCase) &&
                 title != null && title.IndexOf(" — TailnetDesk", StringComparison.Ordinal) >= 0);
        }

        public static bool IsRemote()
        {
            IntPtr window = Native.GetForegroundWindow();
            if (window == IntPtr.Zero) return false;
            string name = ClassName(window);
            if (MatchesRemote(name, null, null)) return true;
            uint pid;
            Native.GetWindowThreadProcessId(window, out pid);
            if (pid == 0) return false;
            try
            {
                string process;
                using (Process p = Process.GetProcessById((int)pid)) process = p.ProcessName;
                if (!String.Equals(process, "tailnet-desk", StringComparison.OrdinalIgnoreCase))
                    return MatchesRemote(name, process, null);
                StringBuilder title = new StringBuilder(1024);
                Native.GetWindowText(window, title, title.Capacity);
                return MatchesRemote(name, process, title.ToString());
            }
            catch (ArgumentException) { return false; } // Window exited between callbacks.
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }

        public static bool IsFullscreen()
        {
            IntPtr window = Native.GetForegroundWindow();
            Native.RECT rc;
            if (window == IntPtr.Zero || Native.IsIconic(window) || !Native.GetWindowRect(window, out rc)) return false;
            string name = ClassName(window);
            if (name == "Progman" || name == "WorkerW" || name == "Shell_TrayWnd") return false;
            Rectangle screen = Screen.FromHandle(window).Bounds;
            return rc.Left <= screen.Left && rc.Top <= screen.Top && rc.Right >= screen.Right && rc.Bottom >= screen.Bottom;
        }
    }

    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        static bool IsThisApp(object command)
        {
            string value = command as string;
            string exe = Application.ExecutablePath;
            return string.Equals(value, exe, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "\"" + exe + "\"", StringComparison.OrdinalIgnoreCase);
        }

        public static bool Get()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && IsThisApp(k.GetValue("Chalkak"));
            }
            catch { return false; }
        }

        public static bool Set(bool on)
        {
            try
            {
                using (RegistryKey k = on ? Registry.CurrentUser.CreateSubKey(RunKey) :
                    Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return !on;
                    object current = k.GetValue("Chalkak");
                    if (current != null && !IsThisApp(current)) return false;
                    if (on) k.SetValue("Chalkak", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("Chalkak", false);
                }
            }
            catch { return false; }
            return true;
        }
    }

    sealed class MainForm : Form
    {
        const int HotkeyId = 1;
        public static readonly int WM_SHOWME = Native.RegisterWindowMessage("Chalkak.ShowMe");
        public static readonly int WM_QUITME = Native.RegisterWindowMessage("Chalkak.Quit");

        float s = 1f;
        Font fTitle, fBody, fSmall;
        Palette pal = Palette.Get(false);

        Rectangle rcCapture, rcScreen, rcToggle, rcClose, rcFolder, rcPreview, rcSettings;
        readonly bool[] registered = new bool[4];
        int suspendedSlot = -1;
        bool hotkeysPaused, remoteForeground, eventsSubscribed;
        internal bool YieldRemote { get; private set; }
        internal bool DrawerClick;
        IntPtr foregroundHook;
        Native.WinEventProc foregroundCallback;
        Overlay activeOverlay;
        bool HotkeysInactive { get { return hotkeysPaused || (YieldRemote && remoteForeground); } }
        internal bool HotkeyAssigned(int i) { return hkKeys[i] != Keys.None; }

        // 설정 창에서 바꾸는 값들
        // Slots: capture, monitor, last image OCR, direct screen OCR.
        readonly uint[] hkMods = { 0x0002 | 0x0004, 0x0002 | 0x0004, 0, 0 };
        readonly Keys[] hkKeys = { Keys.A, Keys.D, Keys.None, Keys.None };
        string saveDir;       // null이면 사진\찰칵
        int format;           // 0 PNG, 1 JPG
        bool btnMainOcr = true, btnMainScreen = true, btnMainFolder = true, btnMainRecopy;
        bool btnMiniOcr = true, btnMiniScreen = true, btnMiniFolder;
        Rectangle rcOcr, rcRecopy;
        internal bool OcrTxtSave;
        internal bool OcrTxtAppend;
        internal int OcrTxtLoc;
        internal string OcrTxtDir;

        internal bool ButtonEnabled(bool mini, Hit hit)
        {
            switch (hit)
            {
                case Hit.Ocr: return mini ? btnMiniOcr : btnMainOcr;
                case Hit.Screen: return mini ? btnMiniScreen : btnMainScreen;
                case Hit.Folder: return mini ? btnMiniFolder : btnMainFolder;
                case Hit.Recopy: return !mini && btnMainRecopy;
                default: return true;
            }
        }

        internal void ToggleButton(bool mini, Hit hit)
        {
            bool value = !ButtonEnabled(mini, hit);
            switch (hit)
            {
                case Hit.Ocr: if (mini) btnMiniOcr = value; else btnMainOcr = value; break;
                case Hit.Screen: if (mini) btnMiniScreen = value; else btnMainScreen = value; break;
                case Hit.Folder: if (mini) btnMiniFolder = value; else btnMainFolder = value; break;
                case Hit.Recopy: if (mini) return; btnMainRecopy = value; break;
                default: return;
            }
            if (mini && IsCompact)
            {
                UntuckNow();
                UpdateCompact();
                Bounds = Resized(MiniSizeFor(vertical));
            }
            DoLayout(ClientSize.Width, ClientSize.Height);
            if (cache != null) RenderCache();
            SaveSettings();
            Invalidate();
        }

        bool copyOn = true;   // 찍으면 바로 클립보드에 복사
        SettingsForm settings;

        internal bool MiniVertical { get { return miniVertical; } }
        internal int HideMode { get { return hideMode; } }
        internal int Format
        {
            get { return format; }
            set { format = value == 1 ? 1 : 0; SaveSettings(); RefreshSettings(); }
        }
        internal bool CopyOn
        {
            get { return copyOn; }
            set { copyOn = value; SaveSettings(); RefreshSettings(); }
        }
        internal bool ClipRemoteFit;
        internal void SetSaveFolder(string dir)
        {
            saveDir = CaptureFolder.IsAbsolute(dir) ? dir : null;
            LastKnownSaveFolderShort = null;
            SaveSettings();
            if (settings != null && !settings.IsDisposed) settings.RefreshFolderLabel();
        }

        // 언어를 바꾼다. code: "" 시스템 언어, "en" "ko" "zh" "ja"
        internal void SetLanguage(string code)
        {
            L.Use(code);
            SetScale(s);
            Text = L.T("app");
            tray.Text = L.T("app");
            hot = Hit.None;
            SetTip(null);
            if (IsCompact && !vertical)
            {
                UntuckNow();
                Bounds = Resized(HorizontalMiniSize());
            }
            else if (cache != null) RenderCache();
            Invalidate();
            if (settings != null && !settings.IsDisposed) settings.ApplyLanguage();
            SaveSettings();
        }

        void RefreshSettings()
        {
            if (settings != null && !settings.IsDisposed) settings.Invalidate();
        }

        internal bool HotkeyOk(int i) { return registered[i] || !WantsHotkey(i); }

        bool WantsHotkey(int index)
        {
            return HotkeyAssigned(index) && !HotkeysInactive && suspendedSlot != index;
        }

        void SyncHotkeys()
        {
            if (!CaptureWindowAvailable) return;
            for (int i = 0; i < hkKeys.Length; i++)
            {
                if (!WantsHotkey(i)) UnregisterHotkey(i);
                else if (!registered[i])
                    registered[i] = Native.RegisterHotKey(Handle, HotkeyId + i, hkMods[i] | 0x4000, (uint)hkKeys[i]);
            }
            RefreshSettings();
            Invalidate();
        }

        internal void ToggleHotkeys()
        {
            hotkeysPaused = !hotkeysPaused;
            SyncHotkeys();
            string key = hotkeysPaused ? "hk_paused" : HotkeysInactive ? "hk_yielding" : "hk_resumed";
            Flash(L.T(key), StatusKind.Ok, L.T(hotkeysPaused || HotkeysInactive ? "hk_paused_short" : "hk_resumed_short"), true);
            if (!HotkeysInactive) { warnedHotkeys = false; WarnFailedHotkeys(Visible && !tucked); }
        }

        void OnForeground(IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId, uint thread, uint time)
        {
            // Out-of-context events arrive on the UI thread. Recheck the actual current foreground.
            if (hook != foregroundHook || !YieldRemote || !CaptureWindowAvailable) return;
            bool remote = Foreground.IsRemote();
            if (remote == remoteForeground) return;
            remoteForeground = remote;
            SyncHotkeys();
            if (!HotkeysInactive && suspendedSlot < 0 && layoutReady)
            {
                warnedHotkeys = false;
                WarnFailedHotkeys(Visible && !tucked);
            }
        }

        void RemoveForegroundHook()
        {
            if (foregroundHook != IntPtr.Zero) Native.UnhookWinEvent(foregroundHook);
            foregroundHook = IntPtr.Zero;
            foregroundCallback = null;
            remoteForeground = false;
        }

        internal bool SetYieldRemote(bool enabled)
        {
            if (!enabled) RemoveForegroundHook();
            else if (foregroundHook == IntPtr.Zero && CaptureWindowAvailable)
            {
                const uint EVENT_SYSTEM_FOREGROUND = 3;
                foregroundCallback = OnForeground;
                foregroundHook = Native.SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND,
                    IntPtr.Zero, foregroundCallback, 0, 0, 0);
                if (foregroundHook == IntPtr.Zero)
                {
                    foregroundCallback = null;
                    YieldRemote = false;
                    SyncHotkeys();
                    return false;
                }
                remoteForeground = Foreground.IsRemote();
            }
            YieldRemote = enabled;
            SyncHotkeys();
            return true;
        }

        internal string LastKnownSaveFolderShort { get; set; }

        internal string SaveFolderShort
        {
            get
            {
                string path = L.T("failed_short");
                try
                {
                    path = SaveFolder;
                    string dir = path.TrimEnd('\\', '/');
                    if (dir.Length <= Path.GetPathRoot(path).TrimEnd('\\', '/').Length) return path;
                    string parent = Path.GetFileName(Path.GetDirectoryName(dir) ?? "");
                    return string.IsNullOrEmpty(parent) ? dir : parent + " › " + Path.GetFileName(dir);
                }
                catch { return path; }
            }
        }

        internal string HotkeyText(int i)
        {
            if (!HotkeyAssigned(i)) return L.T("hk_unassigned");
            string t = "";
            if ((hkMods[i] & 2) != 0) t += "Ctrl + ";
            if ((hkMods[i] & 1) != 0) t += "Alt + ";
            if ((hkMods[i] & 4) != 0) t += "Shift + ";
            string k;
            switch (hkKeys[i])
            {
                case Keys.PrintScreen: k = "PrtSc"; break;
                case Keys.PageUp: k = "PgUp"; break;
                case Keys.PageDown: k = "PgDn"; break;
                case Keys.Oemtilde: k = "`"; break;
                case Keys.OemMinus: k = "-"; break;
                case Keys.Oemplus: k = "="; break;
                case Keys.Oemcomma: k = ","; break;
                case Keys.OemPeriod: k = "."; break;
                case Keys.Return: k = "Enter"; break;
                case Keys.Back: k = "Backspace"; break;
                case Keys.OemOpenBrackets: k = "["; break;
                case Keys.OemCloseBrackets: k = "]"; break;
                case Keys.OemSemicolon: k = ";"; break;
                case Keys.OemQuotes: k = "'"; break;
                case Keys.OemQuestion: k = "/"; break;
                case Keys.OemPipe: k = "\\"; break;
                default:
                    k = hkKeys[i].ToString();
                    if (k.Length == 2 && k[0] == 'D' && char.IsDigit(k[1])) k = k.Substring(1);
                    break;
            }
            return t + k;
        }

        internal void SuspendHotkey(int index)
        {
            suspendedSlot = index;
            SyncHotkeys();
        }

        void UnregisterHotkey(int index)
        {
            if (registered[index] && IsHandleCreated)
                Native.UnregisterHotKey(Handle, HotkeyId + index);
            registered[index] = false;
        }

        internal void ResumeHotkey(int index)
        {
            if (index == suspendedSlot) suspendedSlot = -1;
            SyncHotkeys();
        }

        internal bool SetHotkey(int index, uint mods, Keys key)
        {
            uint oldMods = hkMods[index];
            Keys oldKey = hkKeys[index];
            for (int i = 0; i < hkKeys.Length; i++)
                if (i != index && key != Keys.None && hkKeys[i] == key && hkMods[i] == mods)
                {
                    ResumeHotkey(index);
                    return false;
                }
            UnregisterHotkey(index);
            hkMods[index] = mods;
            hkKeys[index] = key;
            ResumeHotkey(index);
            if (HotkeyOk(index))
            {
                SaveSettings();
                RefreshSettings();
                return true;
            }
            hkMods[index] = oldMods;
            hkKeys[index] = oldKey;
            ResumeHotkey(index);
            return false;
        }

        internal void OpenSettings()
        {
            if (settings != null && !settings.IsDisposed)
            {
                settings.RefreshFolderLabel();
                settings.Activate();
                return;
            }
            settings = new SettingsForm(this);
            settings.Show();
        }
        bool compact;
        Hit hot, pressed;
        Point downPt;
        bool mouseDown;

        Bitmap thumb;
        string lastPath;
        int captureSeq;
        string status, statusShort;
        StatusKind statusKind;
        Hit keyboardFocus;
        Point? keyboardMenuPoint;
        readonly Timer ocrTimer = new Timer { Interval = 200 };
        volatile int ocrSeq;
        readonly object ocrSubmission = new object();
        bool runningOcr, drainingOcr, readingFile;
        OcrWork pendingOcr;
        Action pendingFileRead;
        internal string AutomaticLanguageTag { get; private set; }

        sealed class OcrWork
        {
            public Bitmap Image;
            public string Tag;
            public int Seq;
            public uint Clipboard;
            public bool ExplicitLanguage;
        }
        OcrService ocr;
        OcrCapabilities capabilities;
        bool probing;
        internal OcrCapabilities Capabilities { get { return capabilities; } }
        OcrService Ocr { get { return ocr ?? (ocr = new OcrService()); } }
        readonly Timer statusTimer = new Timer();
        readonly ToolTip tip = new ToolTip();

        readonly NotifyIcon tray = new NotifyIcon();
        bool vertical;             // 지금 그려진 미니 모드가 세로인지
        bool miniVertical = true;  // 미니 모드로 줄일 때의 모양 (설정)

        // 숨기는 방식 (설정): 0 숨기지 않기, 1 서랍(화면 가장자리), 2 트레이
        int hideMode;
        bool tucked, dockRight, menuOpen;
        Rectangle outBounds;
        int idleTicks, hoverTicks;
        readonly Stopwatch clock = Stopwatch.StartNew();
        long lastAutoHideMs = -1000;
        Point lastAutoHidePoint;
        bool closeOnTrayClick;
        readonly Timer drawerTimer = new Timer();
        readonly Timer slideTimer = new Timer();
        long slideStarted;
        float slideFrom, slideTarget;
        float slide;
        bool shrink, sliding; // shrink: 옆 모니터 때문에 밀어내지 못하고 폭을 줄이는 방식
        int minW, clipped;        // 윈도우가 허락하는 가장 좁은 폭, 지금 잘라 내고 있는 폭
        Bitmap cache;             // 미끄러지는 동안 쓰는, 미리 그려 둔 창 그림
        bool sizing;              // 사용자가 창을 끌거나 크기를 바꾸는 중
        Bitmap fit, fitSrc;       // 미리보기 크기에 맞춰 줄여 둔 그림과 그 원본
        sealed class SaveJob
        {
            public Bitmap Image;
            public int Seq, Feedback;
            public long Bytes;
            public bool Copy, Jpeg, RemoteFit, Fitted;
            public ClipboardWrite Written;
            public uint Clipboard;
            public byte[] OriginalPng;
            public string Directory, Name;
        }

        readonly Queue<SaveJob> saveQueue = new Queue<SaveJob>();
        long saveBytes;
        bool saveWorkerRunning, latestSaving;
        bool HasLatestFile { get { return lastPath != null; } }
        bool HasLatestCapture { get { return latestSaving || HasLatestFile; } }
        readonly List<KeyValuePair<int, string>> recent = new List<KeyValuePair<int, string>>();
        Action<string> afterSave;

        // A posted bitmap is still ours if shutdown discards its window message.
        readonly HashSet<Bitmap> pendingImages = new HashSet<Bitmap>();
        bool shuttingDown;

        void DisposePendingImages()
        {
            lock (pendingImages)
            {
                shuttingDown = true;
                foreach (Bitmap b in pendingImages) b.Dispose();
                pendingImages.Clear();
            }
        }

        void PostResult(Bitmap image, Action<Bitmap> consume)
        {
            lock (pendingImages)
            {
                if (shuttingDown) { if (image != null) image.Dispose(); return; }
                if (image != null) pendingImages.Add(image);
            }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    lock (pendingImages)
                    {
                        if (shuttingDown) return;
                        if (image != null) pendingImages.Remove(image);
                    }
                    consume(image);
                });
            }
            catch (InvalidOperationException)
            {
                lock (pendingImages)
                    if (image != null && pendingImages.Remove(image)) image.Dispose();
            }
        }

        bool capturing, restoring, layoutReady, canSave, showNoActivate, warnedHotkeys, closeTipShown;
        Size normalSize;
        Rectangle savedBounds;
        int savedDpi;
        bool hasSaved;

        readonly string settingsFile;
        static string SettingsPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Chalkak", "settings.txt");
            }
        }

        internal string SaveFolder
        {
            get { return CaptureFolder.Resolve(saveDir); }
        }

        public MainForm() : this(new ClipboardTarget()) { }

        internal MainForm(ClipboardTarget target, string settingsPath = null)
        {
            clipboardTarget = target;
            settingsFile = settingsPath ?? SettingsPath;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;   // 작업 표시줄이 아니라 트레이에 산다
            TopMost = true;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            LoadSettings();
            Text = L.T("app");

            ocrTimer.Tick += delegate
            {
                ocrTimer.Stop();
                Flash(L.T("ocr_reading"), StatusKind.Busy, L.T("ocr_reading_short"), false);
                statusTimer.Stop();
            };
            statusTimer.Tick += delegate { ClearStatus(); };
            tip.InitialDelay = 600;
            tip.ReshowDelay = 200;

            ContextMenu menu = new ContextMenu();
            menu.MenuItems.Add("-");
            menu.Popup += delegate { menuOpen = true; FillMenu(menu); };
            menu.Collapse += delegate { menuOpen = false; idleTicks = 0; };
            ContextMenu = menu;
            drawerTimer.Interval = 150;
            drawerTimer.Tick += delegate { DrawerTick(); };
            slideTimer.Interval = 15;
            slideTimer.Tick += delegate { AdvanceSlide(); };

            // 트레이 아이콘: 왼쪽 버튼은 창 앞으로, 오른쪽 버튼은 같은 메뉴
            ContextMenu trayMenu = new ContextMenu();
            trayMenu.MenuItems.Add("-");
            trayMenu.Popup += delegate { menuOpen = true; FillMenu(trayMenu); };
            trayMenu.Collapse += delegate { menuOpen = false; idleTicks = hoverTicks = 0; };
            tray.Icon = Icon ?? SystemIcons.Application;
            tray.Text = L.T("app");
            tray.ContextMenu = trayMenu;
            tray.MouseDown += delegate(object o, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                Size drag = SystemInformation.DragSize;
                Point p = Cursor.Position;
                closeOnTrayClick = Visible || (clock.ElapsedMilliseconds - lastAutoHideMs <= 400 &&
                    Math.Abs(p.X - lastAutoHidePoint.X) <= drag.Width / 2 &&
                    Math.Abs(p.Y - lastAutoHidePoint.Y) <= drag.Height / 2);
            };
            tray.MouseClick += delegate(object o, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (hideMode != 2) { ShowMe(); return; }
                // 트레이 방식: 아이콘을 누를 때마다 열고 닫는다
                if (closeOnTrayClick) Hide();
                else ShowMe();
                closeOnTrayClick = false;
            };

            SetScale(1f);
        }

        protected override bool ShowWithoutActivation { get { return showNoActivate; } }

        protected override CreateParams CreateParams
        {
            get
            {
                // 제목 표시줄 속성이 있으면 윈도우가 창 너비를 136px 아래로 줄여 주지 않는다
                CreateParams cp = base.CreateParams;
                cp.Style &= ~0x00C00000;
                return cp;
            }
        }

        // WinForms는 테두리 있는 창의 너비를 136px 아래로 못 줄이게 막는다. 직접 옮겨서 피한다.
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (IsHandleCreated) Native.SetWindowPos(Handle, IntPtr.Zero, x, y, width, height, 0x0004 | 0x0010);
            else base.SetBoundsCore(x, y, width, height, specified);
        }

        // ── 크기 · 글꼴 ─────────────────────────────────────────────

        int S(float v) { return (int)Math.Round(v * s); }

        bool IsCompactSize(Size sz) { return sz.Height < S(120) || sz.Width < S(150); }

        internal Rectangle OpenBounds { get { return tucked || slide > 0 || sliding ? outBounds : Bounds; } }
        bool IsCompact { get { return IsCompactSize(OpenBounds.Size); } }

        void UpdateCompact()
        {
            Size sz = Size;
            compact = IsCompactSize(sz);
            vertical = compact && sz.Height >= sz.Width * 3 / 2;
        }

        void SetScale(float scale)
        {
            if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale)) scale = 1f;
            s = scale;
            minW = 0;
            if (fTitle != null) { fTitle.Dispose(); fBody.Dispose(); fSmall.Dispose(); }
            string fn = L.FontName;
            fTitle = new Font(fn, 13f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            fBody = new Font(fn, 13f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            fSmall = new Font(fn, 11.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        float WindowScale()
        {
            try
            {
                uint dpi = Native.GetDpiForWindow(Handle);
                if (dpi > 0) return dpi / 96f;
            }
            catch { }
            try
            {
                using (Graphics g = CreateGraphics())
                    if (g.DpiX > 0) return g.DpiX / 96f;
            }
            catch { }
            return 1f;
        }

        Size HorizontalMiniSize()
        {
            int tw = TextRenderer.MeasureText(L.T("capture"), fTitle, Size.Empty, TextFlags).Width;
            int count = (btnMiniOcr ? 1 : 0) + (btnMiniScreen ? 1 : 0) + (btnMiniFolder ? 1 : 0);
            int w = Math.Max(S(138), tw + S(103)) + count * S(34);
            return new Size(w, S(44));
        }

        Size MiniSizeFor(bool useVertical)
        {
            if (!useVertical) return HorizontalMiniSize();
            int count = (btnMiniOcr ? 1 : 0) + (btnMiniScreen ? 1 : 0) + (btnMiniFolder ? 1 : 0);
            return new Size(S(46), S(104) + count * S(30));
        }

        Size MiniSize { get { return MiniSizeFor(miniVertical); } }

        // 작업 표시줄에 없는 창은 '모든 창에게' 보내는 신호를 받지 못한다.
        // 그래서 보이지 않는 수신 전용 창을 따로 두고 '다시 열기'와 '끝내기' 신호를 받는다.
        sealed class Beacon : NativeWindow
        {
            readonly MainForm owner;
            public Beacon(MainForm owner)
            {
                this.owner = owner;
                CreateHandle(new CreateParams { Caption = AppIpc.ReceiverName });
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == AppIpc.CopyData)
                {
                    AppCommand command = AppIpc.Receive(m.WParam, m.LParam);
                    m.Result = command != null && owner.QueueCommand(command) ? new IntPtr(1) : IntPtr.Zero;
                    return;
                }
                if (m.Msg == WM_SHOWME) { owner.ShowMe(); return; }
                if (m.Msg == WM_QUITME) { owner.Close(); return; }
                base.WndProc(ref m);
            }
        }
        Beacon beacon;

        internal bool QueueCommand(AppCommand command)
        {
            if (!CaptureWindowAvailable) return false;
            PostResult(null, delegate
            {
                switch (command.Name)
                {
                    case "": ShowMe(); break;
                    case "--capture": StartCapture(false); break;
                    case "--capture-monitor": StartCapture(true); break;
                    case "--ocr-screen": StartCapture(false, true); break;
                    case "--ocr-file": ReadImage(command.Path, OcrLanguage, true, false, true); break;
                    case "--toggle-hotkeys": ToggleHotkeys(); break;
                }
            });
            return true;
        }

        internal void CreateMessageReceiver()
        {
            if (beacon == null) beacon = new Beacon(this);
        }

        // 트레이 방식이면 창을 띄우지 않고 트레이 아이콘만 둔 채로 시작한다
        bool started;
        protected override void SetVisibleCore(bool value)
        {
            CreateMessageReceiver();
            if (!started)
            {
                started = true;
                if (value && hideMode == 2)
                {
                    if (!IsHandleCreated) CreateHandle();   // 단축키와 '다시 열기' 신호를 받으려면 핸들이 있어야 한다
                    EnsureRestored();
                    WarnFailedHotkeys(false);
                    value = false;
                }
            }
            base.SetVisibleCore(value);
        }

        void ShowMe()
        {
            if (capturing) return;
            Show();
            RestoreDisplay();
            Activate();
            Native.SetForegroundWindow(Handle);
        }

        // 크기를 바꿀 때 고정할 쪽: 서랍이면 붙어 있는 가장자리, 아니면 오른쪽
        Rectangle Resized(Size t)
        {
            Rectangle b = Bounds;
            bool right = hideMode != 1 || dockRight;
            return Clamp(new Rectangle(right ? b.Right - t.Width : b.X, b.Top, t.Width, t.Height));
        }

        internal void SetMiniVertical(bool v)
        {
            if (miniVertical == v) return;
            miniVertical = v;
            if (IsCompact)
            {
                UntuckNow();
                Bounds = Resized(MiniSize);
            }
            SaveSettings();
            RefreshSettings();
        }

        // ── 숨기는 방식: 서랍 · 트레이 ─────────────────────────────

        internal void SetHideMode(int mode)
        {
            bool changed = hideMode != mode;
            hideMode = mode;
            ApplyHideMode();
            if (mode == 2)
            {
                NotifyTray(L.T("tray_hint"));
                if (ActiveForm != this) Hide();
            }
            else if (!Visible && settings != null && settings.ContainsFocus)
            {
                showNoActivate = true;
                try { Show(); }
                finally { showNoActivate = false; }
            }
            else if (!Visible) ShowMe();
            if (changed) SaveSettings();
            RefreshSettings();
        }

        void ApplyHideMode()
        {
            if (hideMode == 1)
            {
                SnapToEdge();
                idleTicks = 0;
                RaiseTop();
                drawerTimer.Start();
            }
            else
            {
                drawerTimer.Stop();
                UntuckNow();
                // 서랍에서 올려 둔 것을 '항상 위' 설정대로 되돌린다 (HWND_NOTOPMOST)
                if (!TopMost) Native.SetWindowPos(Handle, (IntPtr)(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
        }

        // 가까운 쪽 화면 가장자리에 붙인다
        void SnapToEdge()
        {
            if (tucked || slide > 0) return;
            Rectangle b = Bounds;
            Rectangle wa = Screen.FromRectangle(b).WorkingArea;
            dockRight = b.X + b.Width / 2 >= wa.X + wa.Width / 2;
            b.X = dockRight ? wa.Right - b.Width : wa.X;
            Bounds = Clamp(b);
        }

        void MoveDrawerAcross()
        {
            if (!layoutReady || hideMode != 1 || capturing) return;
            RestoreDisplay();
            Rectangle b = Bounds;
            Rectangle work = Screen.FromRectangle(b).WorkingArea;
            dockRight = !dockRight;
            b.X = dockRight ? work.Right - b.Width : work.Left;
            Bounds = outBounds = Clamp(b, work);
            idleTicks = hoverTicks = 0;
            RaiseTop();
            SaveSettings();
        }

        // Slide from fully open (0) to a five-pixel handle (1).
        void Tuck()
        {
            if (tucked) return;
            hoverTicks = 0;
            if (slide <= 0) outBounds = Bounds;
            tucked = true;
            mouseDown = false;
            hot = pressed = Hit.None;
            tip.Hide(this);
            RunSlide(1f);
        }

        void Untuck()
        {
            idleTicks = hoverTicks = 0;
            if (!tucked) return;
            tucked = false;
            RaiseTop();
            RunSlide(0f);
        }

        // 서랍은 다른 창에 묻히면 쓸 수 없으므로, '항상 위' 설정과 상관없이 맨 위로 올린다
        // (HWND_TOPMOST, SWP_NOSIZE | NOMOVE | NOACTIVATE)
        void RaiseTop()
        {
            Native.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }

        // 크기나 위치를 바로 바꿔야 할 때: 애니메이션 없이 제자리로
        void UntuckNow()
        {
            idleTicks = hoverTicks = 0;
            tucked = false;
            if (!sliding && slide <= 0) return;
            slideTimer.Stop();
            sliding = false;
            slide = 0f;
            ApplySlide();
            EndSlide();
        }

        // 미끄러지는 동안에는 창 내용을 다시 그리지 않고, 미리 그려 둔 그림 한 장을 옮겨 붙이기만 한다.
        void RenderCache()
        {
            if (cache != null) cache.Dispose();
            cache = new Bitmap(Math.Max(1, outBounds.Width), Math.Max(1, outBounds.Height), PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(cache)) PaintBody(g, cache.Width, cache.Height);
        }

        void EndSlide()
        {
            if (cache != null) { cache.Dispose(); cache = null; }
            Invalidate();
        }

        void RunSlide(float target)
        {
            if (slide == target)
            {
                slideTimer.Stop();
                sliding = false;
                if (target == 0) EndSlide();
                return;
            }
            if (slide <= 0)
            {
                // 붙은 쪽 너머에 다른 모니터가 있으면 밖으로 밀어낼 수 없다(그쪽 화면에 보인다).
                // 그때는 가장자리를 붙잡은 채 폭을 줄인다.
                Rectangle travel = outBounds;
                travel.X = dockRight ? outBounds.Right : outBounds.Left - outBounds.Width;
                shrink = false;
                foreach (Screen sc in Screen.AllScreens)
                    if (sc.Bounds.IntersectsWith(travel)) shrink = true;
            }
            RenderCache();
            slideFrom = slide;
            slideTarget = target;
            slideStarted = clock.ElapsedMilliseconds;
            sliding = true;
            slideTimer.Start();
        }

        void AdvanceSlide()
        {
            if (!sliding) return;
            bool hiding = slideTarget > slideFrom;
            float t = Math.Min(1f, (clock.ElapsedMilliseconds - slideStarted) / (hiding ? 240f : 190f));
            float e = hiding && t < 0.5f ? 4 * t * t * t :
                hiding ? 1 - (float)Math.Pow(2 - 2 * t, 3) / 2 : 1 - (float)Math.Pow(1 - t, 3);
            slide = t >= 1f ? slideTarget : slideFrom + (slideTarget - slideFrom) * e;
            ApplySlide();
            if (t < 1f) return;
            slideTimer.Stop();
            sliding = false;
            if (slide <= 0) EndSlide();
        }

        void ApplySlide()
        {
            int w = S(5);
            Rectangle o = outBounds;
            if (shrink)
            {
                int cw = o.Width - (int)Math.Round((o.Width - w) * slide);
                // 윈도우는 크기 조절 테두리가 있는 창을 일정 폭(100%에서 14px) 아래로 줄여 주지 않는다.
                // 그보다 좁아져야 하는 마지막 구간에서는 남는 폭을 가장자리 너머로 내보내고 잘라 낸다.
                for (int pass = 0; pass < 2; pass++)
                {
                    int ww = Math.Max(cw, minW);
                    Native.SetWindowPos(Handle, IntPtr.Zero, dockRight ? o.Right - cw : o.X + cw - ww, o.Y, ww, o.Height, 0x0004 | 0x0010);
                    Native.RECT r;
                    if (!Native.GetWindowRect(Handle, out r) || r.Right - r.Left <= ww) break;
                    minW = r.Right - r.Left;
                }
                int over = Math.Max(cw, minW) - cw;
                if (over != clipped)
                {
                    IntPtr rgn = IntPtr.Zero;
                    if (over > 0)
                        rgn = dockRight ? Native.CreateRectRgn(0, 0, cw, o.Height) : Native.CreateRectRgn(over, 0, over + cw, o.Height);
                    if (over == 0 || rgn != IntPtr.Zero)
                    {
                        if (Native.SetWindowRgn(Handle, rgn, true) != 0) clipped = over;
                        else if (rgn != IntPtr.Zero) Native.DeleteObject(rgn);
                    }
                }
                Invalidate();
            }
            else
            {
                int tuckX = dockRight ? o.Right - w : o.X - o.Width + w;
                int x = o.X + (int)Math.Round((tuckX - o.X) * slide);
                // 옮기기만 한다 (SWP_NOSIZE | NOZORDER | NOACTIVATE). 다시 그릴 곳은 손잡이 띠뿐.
                Native.SetWindowPos(Handle, IntPtr.Zero, x, o.Y, 0, 0, 0x0001 | 0x0004 | 0x0010);
                Invalidate(new Rectangle(dockRight ? 0 : o.Width - w, 0, w, o.Height));
            }
            Update();
        }

        internal bool ShouldOpenDrawer(bool near, bool fullscreen)
        {
            if (!near || DrawerClick || fullscreen || menuOpen)
            {
                hoverTicks = 0;
                return false;
            }
            return ++hoverTicks >= 2;
        }

        void DrawerTick()
        {
            if (hideMode != 1 || !Visible || capturing || !layoutReady) { hoverTicks = 0; return; }
            Point c = Cursor.Position;
            bool inside = Rectangle.Inflate(Bounds, S(6), S(6)).Contains(c);
            if (tucked)
            {
                if (menuOpen) { hoverTicks = 0; return; }
                // 띠를 정확히 겨누지 않아도, 붙어 있는 화면 가장자리 근처로 마우스를 밀면 나온다
                int edge = dockRight ? outBounds.Right : outBounds.X;
                // 창이 있는 쪽으로 24px, 가장자리 너머(옆 모니터)로 10px
                int d = dockRight ? edge - c.X : c.X - edge;
                bool near = d <= S(24) && d >= -S(10)
                    && c.Y >= outBounds.Y - S(20) && c.Y <= outBounds.Bottom + S(20);
                if (ShouldOpenDrawer(near, near && !DrawerClick && Foreground.IsFullscreen())) Untuck();
                else if (++idleTicks % 7 == 0) RaiseTop();
                return;
            }
            if (inside || menuOpen || sizing || MouseButtons != MouseButtons.None || status != null ||
                (settings != null && !settings.IsDisposed && settings.Visible)) { idleTicks = 0; return; }
            if (++idleTicks >= 5) Tuck();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            // 트레이 방식: 다른 곳을 누르면 다시 트레이로
            if (hideMode == 2 && !capturing && Visible)
            {
                long clickTime = MouseButtons == MouseButtons.Left ? clock.ElapsedMilliseconds : -1000;
                Point clickPoint = Cursor.Position;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || !Visible || hideMode != 2 || capturing || ContainsFocus) return;
                    lastAutoHideMs = clickTime;
                    lastAutoHidePoint = clickPoint;
                    Hide();
                });
            }
        }
        Size DefaultSize2 { get { return new Size(S(300), S(232)); } }

        static Rectangle Clamp(Rectangle b)
        {
            return Clamp(b, Screen.FromRectangle(b).WorkingArea);
        }

        internal static Rectangle Clamp(Rectangle b, Rectangle wa)
        {
            if (b.Width > wa.Width) b.Width = wa.Width;
            if (b.Height > wa.Height) b.Height = wa.Height;
            if (b.X > wa.Right - b.Width) b.X = wa.Right - b.Width;
            if (b.Y > wa.Bottom - b.Height) b.Y = wa.Bottom - b.Height;
            if (b.X < wa.X) b.X = wa.X;
            if (b.Y < wa.Y) b.Y = wa.Y;
            return b;
        }

        static bool OnCurrentScreen(Rectangle bounds)
        {
            foreach (Screen screen in Screen.AllScreens)
                if (screen.WorkingArea.IntersectsWith(bounds)) return true;
            return false;
        }

        static Rectangle Reachable(Rectangle bounds)
        {
            if (OnCurrentScreen(bounds)) return Clamp(bounds);
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            return Clamp(new Rectangle(work.Right - bounds.Width, work.Bottom - bounds.Height, bounds.Width, bounds.Height), work);
        }

        void RestoreDisplay()
        {
            if (!layoutReady || restoring || !CaptureWindowAvailable) return;
            restoring = true;
            try
            {
                float oldScale = s;
                // Preserve logical dimensions before relocating from a larger, disconnected display.
                Size originalSize = OpenBounds.Size;
                if (tucked || sliding || slide > 0)
                {
                    outBounds = Reachable(outBounds);
                    UntuckNow();
                }
                Bounds = Reachable(Bounds);
                SetScale(WindowScale());
                Rectangle work = Screen.FromRectangle(Bounds).WorkingArea;
                double ratio = s / oldScale;
                normalSize = ScaledSize(normalSize, ratio, work.Size);
                Bounds = Clamp(new Rectangle(Bounds.Location, ScaledSize(originalSize, ratio, work.Size)), work);
                if (hideMode == 1 && !sizing) SnapToEdge();
                outBounds = Bounds;
                UpdateCompact();
                DoLayout(ClientSize.Width, ClientSize.Height);
                Invalidate();
            }
            finally { restoring = false; }
        }

        void CancelSelection()
        {
            if (pendingCapture != null) CancelPendingCapture(null, EventArgs.Empty);
            if (activeOverlay != null && !activeOverlay.IsDisposed) activeOverlay.DialogResult = DialogResult.Cancel;
        }

        void DisplaySettingsChanged(object sender, EventArgs args)
        {
            if (!CaptureWindowAvailable) return;
            PostResult(null, delegate
            {
                CancelSelection();
                RestoreDisplay();
            });
        }

        void SessionChanged(object sender, SessionSwitchEventArgs args)
        {
            if (!CaptureWindowAvailable) return;
            bool disconnect = args.Reason == SessionSwitchReason.SessionLock ||
                args.Reason == SessionSwitchReason.RemoteDisconnect || args.Reason == SessionSwitchReason.ConsoleDisconnect ||
                args.Reason == SessionSwitchReason.SessionLogoff;
            PostResult(null, delegate
            {
                if (disconnect) CancelSelection();
                else
                {
                    RestoreDisplay();
                    if (YieldRemote) OnForeground(foregroundHook, 3, IntPtr.Zero, 0, 0, 0, 0);
                }
            });
        }

        void EnsureRestored()
        {
            if (layoutReady) return;
            layoutReady = true;
            SetScale(WindowScale());
            restoring = true;
            bool usable = hasSaved && OnCurrentScreen(savedBounds);
            if (usable)
            {
                Bounds = Clamp(savedBounds);
            }
            else
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Size sz = DefaultSize2;
                Bounds = new Rectangle(wa.Right - sz.Width - S(28), wa.Bottom - sz.Height - S(28), sz.Width, sz.Height);
            }
            SetScale(WindowScale());
            Rectangle work = Screen.FromRectangle(Bounds).WorkingArea;
            if (hasSaved)
            {
                double ratio = savedDpi > 0 ? s * 96.0 / savedDpi : 1.0;
                Size restoredSize = ScaledSize(savedBounds.Size, ratio, work.Size);
                restoredSize.Width = Math.Min(work.Width, Math.Max(S(44), restoredSize.Width));
                restoredSize.Height = Math.Min(work.Height, Math.Max(S(40), restoredSize.Height));
                Point location = usable ? savedBounds.Location :
                    new Point(work.Right - restoredSize.Width - S(28), work.Bottom - restoredSize.Height - S(28));
                Bounds = Clamp(new Rectangle(location, restoredSize), work);
                normalSize = ScaledSize(normalSize, ratio, work.Size);
            }
            restoring = false;
            if (normalSize.Width < S(150) || normalSize.Height < S(120)) normalSize = DefaultSize2;
            normalSize = ScaledSize(normalSize, 1.0, work.Size);
            Bounds = Clamp(Bounds, work);
            UpdateCompact();
            tray.Visible = true;
            ApplyHideMode();
            canSave = true;
        }

        static Size ScaledSize(Size size, double ratio, Size limit)
        {
            return new Size((int)Math.Round(Math.Max(1, Math.Min(limit.Width, size.Width * ratio))),
                (int)Math.Round(Math.Max(1, Math.Min(limit.Height, size.Height * ratio))));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            EnsureRestored();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            WarnFailedHotkeys(true);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            tray.Visible = false;
            if (beacon != null) { beacon.DestroyHandle(); beacon = null; }
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (eventsSubscribed)
                {
                    SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged;
                    SystemEvents.SessionSwitch -= SessionChanged;
                    eventsSubscribed = false;
                }
                RemoveForegroundHook();
                CancelSelection();
                if (settings != null && !settings.IsDisposed) settings.Dispose();
                if (fTitle != null) { fTitle.Dispose(); fTitle = null; }
                if (fBody != null) { fBody.Dispose(); fBody = null; }
                if (fSmall != null) { fSmall.Dispose(); fSmall = null; }
                ClearFit();
                if (thumb != null) { thumb.Dispose(); thumb = null; }
                if (cache != null) { cache.Dispose(); cache = null; }
                CancelOcr();
                ocrTimer.Dispose();
                if (ocr != null) ocr.Dispose();
                DisposePendingImages();
                statusTimer.Dispose();
                drawerTimer.Dispose();
                slideTimer.Dispose();
                tip.Dispose();
                if (ContextMenu != null) { ContextMenu.Dispose(); ContextMenu = null; }
                if (tray.ContextMenu != null) { tray.ContextMenu.Dispose(); tray.ContextMenu = null; }
                tray.Visible = false;
                tray.Dispose();
                if (beacon != null) { beacon.DestroyHandle(); beacon = null; }
            }
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // 캡처 제외 속성(WDA_EXCLUDEFROMCAPTURE)은 쓰지 않는다: 원격 접속이나 화면 공유로 볼 때
            // 창 자체가 보이지 않게 된다. 대신 찍는 순간에만 창을 숨긴다.
            // 기본값은 Ctrl+Shift+A(영역), Ctrl+Shift+D(마우스가 있는 모니터 전체)
            if (!eventsSubscribed)
            {
                SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
                SystemEvents.SessionSwitch += SessionChanged;
                eventsSubscribed = true;
            }
            if (!SetYieldRemote(YieldRemote)) Flash(L.T("hk_yield_failed"), false, L.T("failed_short"), true);
            ApplyTheme();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            RemoveForegroundHook();
            for (int i = 0; i < hkKeys.Length; i++) UnregisterHotkey(i);
            base.OnHandleDestroyed(e);
        }

        void ApplyTheme()
        {
            bool dark = Palette.SystemIsDark();
            pal = Palette.Get(dark);
            BackColor = pal.Bg;
            try
            {
                int v = dark ? 1 : 0;
                Native.DwmSetWindowAttribute(Handle, 20, ref v, 4);
                int round = 2; // 둥근 모서리
                Native.DwmSetWindowAttribute(Handle, 33, ref round, 4);
            }
            catch { }
            if (cache != null) RenderCache();
            Invalidate();
        }

        // ── 창 동작 ────────────────────────────────────────────────

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x0083: // WM_NCCALCSIZE — 제목 표시줄 없이 창 전체를 직접 그린다
                    // 왼쪽 서랍이 폭을 줄이며 들어갈 때는 내용이 오른쪽에 붙어 있으므로,
                    // 다시 그리기 전까지 남는 이전 화면도 오른쪽에 맞춘다 (WVR_ALIGNRIGHT). 안 그러면 한 프레임씩 떨린다.
                    m.Result = (m.WParam != IntPtr.Zero && shrink && !dockRight && (sliding || slide > 0))
                        ? (IntPtr)0x0080 : IntPtr.Zero;
                    return;

                case 0x0231: // WM_ENTERSIZEMOVE
                    sizing = true;
                    break;

                case 0x0232: // WM_EXITSIZEMOVE
                    sizing = false;
                    Invalidate();
                    break;

                case 0x0084: // WM_NCHITTEST — 가장자리로 크기 조절
                {
                    long lp = m.LParam.ToInt64();
                    Point c = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
                    int b = S(5), w = ClientSize.Width, h = ClientSize.Height;
                    bool l = c.X < b, r = c.X >= w - b, t = c.Y < b, bo = c.Y >= h - b;
                    int code = 1;
                    if (tucked || sliding) { }
                    else if (t && l) code = 13; else if (t && r) code = 14;
                    else if (bo && l) code = 16; else if (bo && r) code = 17;
                    else if (l) code = 10; else if (r) code = 11;
                    else if (t) code = 12; else if (bo) code = 15;
                    m.Result = (IntPtr)code;
                    return;
                }

                case 0x0024: // WM_GETMINMAXINFO
                {
                    base.WndProc(ref m);
                    Native.MINMAXINFO mm = (Native.MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(Native.MINMAXINFO));
                    mm.MinTrackSize.X = (sliding || slide > 0) ? 1 : S(44);
                    mm.MinTrackSize.Y = S(40);
                    Marshal.StructureToPtr(mm, m.LParam, false);
                    return;
                }

                case 0x007E: // WM_DISPLAYCHANGE — 모니터 구성이 바뀌면 서랍과 위치를 다시 맞춘다
                    base.WndProc(ref m);
                    CancelSelection();
                    RestoreDisplay();
                    return;

                case 0x02E0: // WM_DPICHANGED
                {
                    if (!layoutReady || restoring) return;
                    bool wasTucked = tucked || slide > 0 || sliding;
                    Rectangle original = OpenBounds;
                    float old = s;
                    restoring = true;
                    try
                    {
                        if (wasTucked)
                        {
                            outBounds = Reachable(original);
                            UntuckNow();
                        }
                        int dpi = (int)(m.WParam.ToInt64() & 0xFFFF);
                        if (dpi > 0) SetScale(dpi / 96f);
                        float k = s / old;
                        if (wasTucked)
                        {
                            Rectangle work = Screen.FromRectangle(outBounds).WorkingArea;
                            Bounds = Clamp(new Rectangle(outBounds.Location, ScaledSize(original.Size, k, work.Size)), work);
                        }
                        else
                        {
                            Native.RECT rc = (Native.RECT)Marshal.PtrToStructure(m.LParam, typeof(Native.RECT));
                            Bounds = Clamp(Rectangle.FromLTRB(rc.Left, rc.Top, rc.Right, rc.Bottom));
                        }
                        normalSize = ScaledSize(normalSize, k, Screen.FromRectangle(Bounds).WorkingArea.Size);
                        if (hideMode == 1 && !sizing) SnapToEdge();
                        outBounds = Bounds;
                        UpdateCompact();
                        DoLayout(ClientSize.Width, ClientSize.Height);
                        Invalidate();
                    }
                    finally { restoring = false; }
                    return;
                }

                case 0x0312: // WM_HOTKEY
                    if (suspendedSlot >= 0)
                    {
                        int slot = m.WParam.ToInt32() - HotkeyId;
                        if (slot >= 0 && slot < registered.Length && registered[slot] &&
                            settings != null && !settings.IsDisposed)
                            settings.Note(L.T("key_in_use"));
                        return;
                    }
                    if (m.WParam.ToInt32() == HotkeyId && registered[0]) StartCapture(false);
                    else if (m.WParam.ToInt32() == HotkeyId + 1 && registered[1]) StartCapture(true);
                    else if (m.WParam.ToInt32() == HotkeyId + 2 && registered[2]) StartOcrFromLast(null);
                    else if (m.WParam.ToInt32() == HotkeyId + 3 && registered[3]) StartCapture(false, true);
                    return;

                case 0x001A: // WM_SETTINGCHANGE — 밝은/어두운 테마 따라가기
                    base.WndProc(ref m);
                    ApplyTheme();
                    if (m.WParam.ToInt64() == 0x002F) RestoreDisplay();
                    return;
            }

            if (m.Msg == WM_QUITME) { Close(); return; } // 설치 프로그램이 새 버전으로 바꾸기 전에 보낸다
            if (m.Msg == WM_SHOWME)
            {
                ShowMe();
                return;
            }
            base.WndProc(ref m);
        }

        void ToggleMini()
        {
            UntuckNow();
            Size target;
            if (IsCompactSize(Size)) target = normalSize;
            else { normalSize = Size; target = MiniSize; }
            // 오른쪽 위 모서리(서랍이면 붙은 쪽)를 고정한 채로 전환
            Bounds = Resized(target);
            UpdateCompact();
            SaveSettings(false);
            hot = Hit.None;
            SetTip(null);
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            if (tucked || slide > 0) return;
            UpdateCompact();
            if (!compact) normalSize = Size;
            if (hideMode == 1) SnapToEdge();
            SaveSettings(false);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveSettings(false);
            base.OnFormClosing(e);
        }

        static readonly HashSet<string> NumericSettings = new HashSet<string> {
            "x", "y", "w", "h", "nw", "nh", "dpi", "top", "vert", "hide", "fmt", "copy", "clip_remote_fit",
            "hk_yield_remote", "drawer_click", "m_ocr", "m_scr", "m_fld", "m_cpy", "mi_ocr", "mi_scr", "mi_fld",
            "ocr_txt", "ocr_txt_loc", "ocr_txt_append", "closetip", "k0m", "k0k", "k1m", "k1k", "k2m", "k2k", "k3m", "k3k"
        };
        readonly List<string> extraSettings = new List<string>();
        bool settingsLoadFailed;
        internal string OcrLanguage { get; private set; }
        internal void SetOcrLanguage(string tag)
        {
            OcrLanguage = tag;
            SaveSettings();
        }

        void LoadSettings()
        {
            try
            {
                Dictionary<string, int> d = new Dictionary<string, int>();
                foreach (string line in File.ReadAllLines(settingsFile))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string key = line.Substring(0, i).Trim();
                    string val = line.Substring(i + 1).Trim();
                    int v;
                    if (key == "dir")
                    {
                        if (CaptureFolder.IsAbsolute(val)) saveDir = val;
                    }
                    else if (key == "lang")
                    {
                        L.Use(val);
                    }
                    else if (key == "ocr_txt_dir") OcrTxtDir = CaptureFolder.IsAbsolute(val) ? val : null;
                    else if (key == "ocrlang") OcrLanguage = val;
                    else if (!NumericSettings.Contains(key))
                        extraSettings.Add(line);
                    else if (int.TryParse(val, out v))
                    {
                        d[key] = v;
                    }
                }
                if (d.ContainsKey("x") && d.ContainsKey("y") && d.ContainsKey("w") && d.ContainsKey("h") &&
                    d["w"] >= 30 && d["h"] >= 30)
                {
                    savedBounds = new Rectangle(d["x"], d["y"], d["w"], d["h"]);
                    hasSaved = true;
                }
                if (d.ContainsKey("nw") && d.ContainsKey("nh")) normalSize = new Size(d["nw"], d["nh"]);
                if (d.ContainsKey("dpi") && d["dpi"] > 0) savedDpi = d["dpi"];
                if (d.ContainsKey("top")) TopMost = d["top"] != 0;
                if (d.ContainsKey("vert")) miniVertical = d["vert"] != 0;
                if (d.ContainsKey("hide") && d["hide"] >= 0 && d["hide"] <= 2) hideMode = d["hide"];
                if (d.ContainsKey("m_ocr")) btnMainOcr = d["m_ocr"] != 0;
                if (d.ContainsKey("m_scr")) btnMainScreen = d["m_scr"] != 0;
                if (d.ContainsKey("m_fld")) btnMainFolder = d["m_fld"] != 0;
                if (d.ContainsKey("m_cpy")) btnMainRecopy = d["m_cpy"] != 0;
                if (d.ContainsKey("mi_ocr")) btnMiniOcr = d["mi_ocr"] != 0;
                if (d.ContainsKey("mi_scr")) btnMiniScreen = d["mi_scr"] != 0;
                if (d.ContainsKey("mi_fld")) btnMiniFolder = d["mi_fld"] != 0;
                if (d.ContainsKey("ocr_txt")) OcrTxtSave = d["ocr_txt"] != 0;
                if (d.ContainsKey("ocr_txt_append")) OcrTxtAppend = d["ocr_txt_append"] != 0;
                if (d.ContainsKey("ocr_txt_loc") && d["ocr_txt_loc"] >= 0 && d["ocr_txt_loc"] <= 2) OcrTxtLoc = d["ocr_txt_loc"];
                if (d.ContainsKey("fmt")) format = d["fmt"] == 1 ? 1 : 0;
                if (d.ContainsKey("copy")) copyOn = d["copy"] != 0;
                if (d.ContainsKey("clip_remote_fit")) ClipRemoteFit = d["clip_remote_fit"] == 1;
                if (d.ContainsKey("hk_yield_remote")) YieldRemote = d["hk_yield_remote"] == 1;
                if (d.ContainsKey("drawer_click")) DrawerClick = d["drawer_click"] == 1;
                if (d.ContainsKey("closetip")) closeTipShown = d["closetip"] != 0;
                for (int i = 0; i < hkKeys.Length; i++)
                {
                    string m = "k" + i + "m", k = "k" + i + "k";
                    if (d.ContainsKey(k) && d[k] == 0)
                    {
                        hkMods[i] = 0;
                        hkKeys[i] = Keys.None;
                        continue;
                    }
                    if (d.ContainsKey(m) && d[m] >= 0 && d[m] <= 7 && d.ContainsKey(k) && d[k] >= 8 && d[k] <= 0xFE)
                    {
                        uint mods = (uint)d[m];
                        Keys key = (Keys)d[k];
                        bool allowNoMod = (key >= Keys.F1 && key <= Keys.F24) || key == Keys.PrintScreen;
                        if (mods == 0 && !allowNoMod) continue;
                        if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
                            (key >= Keys.LShiftKey && key <= Keys.RMenu) ||
                            key == Keys.LWin || key == Keys.RWin || key == Keys.Escape) continue;
                        hkMods[i] = mods;
                        hkKeys[i] = key;
                    }
                }
                if (HotkeyAssigned(0) && hkMods[0] == hkMods[1] && hkKeys[0] == hkKeys[1])
                {
                    hkMods[0] = hkMods[1] = 0x0002 | 0x0004;
                    hkKeys[0] = Keys.A;
                    hkKeys[1] = Keys.D;
                }
                for (int slot = 2; slot < hkKeys.Length; slot++)
                    for (int prior = 0; prior < slot; prior++)
                        if (HotkeyAssigned(slot) && hkKeys[slot] == hkKeys[prior] && hkMods[slot] == hkMods[prior])
                        {
                            hkKeys[slot] = Keys.None;
                            hkMods[slot] = 0;
                        }
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch { settingsLoadFailed = true; }
        }

        // 설정 창도 값이 바뀔 때마다 부른다. 언제 불러도(창을 한 번도 띄우기 전에도) 안전해야 한다
        bool settingsSaveFailed;
        internal void SaveSettings(bool userChange = true)
        {
            if (!canSave || (settingsLoadFailed && !userChange)) return;
            try
            {
                List<string> lines = new List<string>();
                if (layoutReady)
                {
                    Rectangle b = OpenBounds;
                    if (!IsCompactSize(b.Size)) normalSize = b.Size;
                    lines.Add("x=" + b.X);
                    lines.Add("y=" + b.Y);
                    lines.Add("w=" + b.Width);
                    lines.Add("h=" + b.Height);
                }
                else if (hasSaved)
                {
                    lines.Add("x=" + savedBounds.X);
                    lines.Add("y=" + savedBounds.Y);
                    lines.Add("w=" + savedBounds.Width);
                    lines.Add("h=" + savedBounds.Height);
                }
                lines.Add("nw=" + normalSize.Width);
                lines.Add("nh=" + normalSize.Height);
                lines.Add("dpi=" + (int)Math.Round(s * 96));
                lines.Add("top=" + (TopMost ? 1 : 0));
                lines.Add("vert=" + (miniVertical ? 1 : 0));
                lines.Add("hide=" + hideMode);
                lines.Add("fmt=" + format);
                lines.Add("copy=" + (copyOn ? 1 : 0));
                lines.Add("clip_remote_fit=" + (ClipRemoteFit ? 1 : 0));
                lines.Add("hk_yield_remote=" + (YieldRemote ? 1 : 0));
                lines.Add("drawer_click=" + (DrawerClick ? 1 : 0));
                for (int i = 0; i < hkKeys.Length; i++)
                {
                    lines.Add("k" + i + "m=" + hkMods[i]);
                    lines.Add("k" + i + "k=" + (int)hkKeys[i]);
                }
                lines.Add("ocrlang=" + (OcrLanguage ?? ""));
                lines.Add("m_ocr=" + (btnMainOcr ? 1 : 0));
                lines.Add("m_scr=" + (btnMainScreen ? 1 : 0));
                lines.Add("m_fld=" + (btnMainFolder ? 1 : 0));
                lines.Add("m_cpy=" + (btnMainRecopy ? 1 : 0));
                lines.Add("mi_ocr=" + (btnMiniOcr ? 1 : 0));
                lines.Add("mi_scr=" + (btnMiniScreen ? 1 : 0));
                lines.Add("mi_fld=" + (btnMiniFolder ? 1 : 0));
                lines.Add("ocr_txt=" + (OcrTxtSave ? 1 : 0));
                lines.Add("ocr_txt_append=" + (OcrTxtAppend ? 1 : 0));
                lines.Add("ocr_txt_loc=" + OcrTxtLoc);
                lines.Add("ocr_txt_dir=" + (OcrTxtDir ?? ""));
                lines.AddRange(extraSettings);
                lines.Add("dir=" + (saveDir ?? ""));
                lines.Add("lang=" + L.Setting);
                lines.Add("closetip=" + (closeTipShown ? 1 : 0));
                string path = settingsFile;
                string folder = Path.GetDirectoryName(path);
                Directory.CreateDirectory(folder);
                string temp = Path.Combine(folder, Path.GetRandomFileName());
                try
                {
                    File.WriteAllLines(temp, lines.ToArray());
                    if (File.Exists(path)) File.Replace(temp, path, null);
                    else File.Move(temp, path);
                }
                finally { File.Delete(temp); }
                settingsLoadFailed = settingsSaveFailed = false;
            }
            catch
            {
                string message = L.T("settings_save_failed");
                if (settings != null && !settings.IsDisposed && settings.Visible) settings.Note(message);
                else if (!settingsSaveFailed) NotifyTray(message);
                settingsSaveFailed = true;
            }
        }

        // ── 메뉴 ──────────────────────────────────────────────────

        void FillMenu(ContextMenu menu)
        {
            while (menu.MenuItems.Count > 0) menu.MenuItems[0].Dispose();
            int targetSeq = captureSeq;
            bool preview = menu == ContextMenu && HasLatestCapture &&
                rcPreview.Contains(keyboardMenuPoint ?? PointToClient(Cursor.Position));
            string ocrShortcut = registered[2] ? "\t" + HotkeyText(2).Replace(" ", "") : "";
            if (preview)
            {
                if (capabilities == null) ProbeOcrAsync();
                menu.MenuItems.Add(L.T("menu_ocr_image") + ocrShortcut, delegate { if (targetSeq == captureSeq) StartOcrFromLast(null); });
                if (capabilities != null && capabilities.Languages.Length > 1)
                {
                    MenuItem langs = new MenuItem(L.T("menu_ocr_lang"));
                    foreach (OcrLanguageInfo info in capabilities.Languages)
                    {
                        string tag = info.Tag;
                        langs.MenuItems.Add(info.DisplayName, delegate { if (targetSeq == captureSeq) StartOcrFromLast(tag); });
                    }
                    menu.MenuItems.Add(langs);
                }
                menu.MenuItems.Add(L.T("menu_recopy"), delegate { RecopyLast(targetSeq); });
                menu.MenuItems.Add("-");
            }
            menu.MenuItems.Add(new MenuItem(registered[0] ? L.T("capture") + "\t" + HotkeyText(0).Replace(" ", "") : L.T("capture"),
                delegate { StartCaptureSoon(180, false); }));
            menu.MenuItems.Add(new MenuItem(registered[1] ? L.T("menu_full") + "\t" + HotkeyText(1).Replace(" ", "") : L.T("menu_full"),
                delegate { StartCaptureSoon(180, true); }));
            menu.MenuItems.Add(L.T("menu_ocr_screen") + (registered[3] ? "\t" + HotkeyText(3).Replace(" ", "") : ""),
                delegate { StartCaptureSoon(180, false, true); });
            if (!preview)
                menu.MenuItems.Add(L.T("menu_ocr_last") + ocrShortcut, delegate { StartOcrFromLast(null); }).Enabled = HasLatestCapture;
            menu.MenuItems.Add("-");
            menu.MenuItems.Add(new MenuItem(L.T(hotkeysPaused ? "menu_resume_hk" : "menu_pause_hk"),
                delegate { ToggleHotkeys(); }) { Checked = hotkeysPaused });
            if (hideMode == 1) menu.MenuItems.Add(L.T("menu_drawer_flip"), delegate { MoveDrawerAcross(); });
            menu.MenuItems.Add(new MenuItem(IsCompact ? L.T("expand") : L.T("shrink"), delegate { ToggleMini(); }));
            MenuItem shape = new MenuItem(L.T("mini_shape"));
            MenuItem sv = new MenuItem(L.T("shape_v"), delegate { SetMiniVertical(true); });
            MenuItem sh = new MenuItem(L.T("shape_h"), delegate { SetMiniVertical(false); });
            sv.RadioCheck = sh.RadioCheck = true;
            sv.Checked = miniVertical;
            sh.Checked = !miniVertical;
            shape.MenuItems.Add(sv);
            shape.MenuItems.Add(sh);
            menu.MenuItems.Add(shape);
            MenuItem hide = new MenuItem(L.T("hide_mode"));
            string[] names = { L.T("hide_none"), L.T("hide_drawer"), L.T("hide_tray") };
            for (int i = 0; i < names.Length; i++)
            {
                int mode = i;
                MenuItem it = new MenuItem(names[i], delegate { SetHideMode(mode); });
                it.RadioCheck = true;
                it.Checked = hideMode == i;
                hide.MenuItems.Add(it);
            }
            menu.MenuItems.Add(hide);
            MenuItem top = new MenuItem(L.T("always_top"), delegate
            {
                TopMost = !TopMost;
                SaveSettings();
                RefreshSettings();
            });
            top.Enabled = hideMode != 1;
            top.Checked = hideMode == 1 || TopMost;
            menu.MenuItems.Add(top);
            if (recent.Count > 0)
            {
                MenuItem list = new MenuItem(L.T("menu_recent"));
                foreach (KeyValuePair<int, string> entry in recent)
                {
                    string path = entry.Value;
                    MenuItem item = list.MenuItems.Add(Path.GetFileName(path).Replace("&", "&&"));
                    item.MenuItems.Add(L.T("menu_recent_open"), delegate { OpenFile(path); });
                    item.MenuItems.Add(L.T("menu_recent_copy"), delegate { ReadImage(path, null, false); });
                    item.MenuItems.Add(L.T("menu_recent_ocr"), delegate { ReadImage(path, OcrLanguage, true); });
                }
                menu.MenuItems.Add(list);
            }
            menu.MenuItems.Add(new MenuItem(L.T("open_folder"), delegate { OpenFolder(); }));
            menu.MenuItems.Add(new MenuItem(L.T("menu_settings"), delegate { OpenSettings(); }));
            menu.MenuItems.Add("-");
            menu.MenuItems.Add(new MenuItem(L.T("quit"), delegate { Close(); }));
        }

        // ── 배치 · 그리기 ──────────────────────────────────────────

        void DoLayout(int W, int H)
        {
            rcFolder = rcScreen = rcRecopy = rcOcr = Rectangle.Empty;
            compact = H < S(120) || W < S(150);
            vertical = compact && H >= W * 3 / 2;
            if (vertical)
            {
                int pad = S(6), bw = W - pad * 2, gh = S(26), gap = S(4), minCap = Math.Min(bw, S(30));
                rcClose = rcFolder = rcPreview = rcScreen = rcSettings = Rectangle.Empty;
                int y = H - pad - gh;
                rcToggle = new Rectangle(pad, y, bw, gh);
                y -= S(2);
                // Reserve space for enabled actions before placing the preview.
                int ph = (int)(bw * 0.66f);
                int room = y - pad - minCap;
                bool hasOcr = btnMiniOcr && room >= gh + gap;
                if (hasOcr) room -= gh + gap;
                bool hasScreen = btnMiniScreen && room >= gh + gap;
                if (hasScreen) room -= gh + gap;
                bool hasFolder = btnMiniFolder && room >= gh + gap;
                if (hasFolder) room -= gh + gap;
                bool hasPreview = room >= ph + gap;
                if (hasFolder) { y -= gh; rcFolder = new Rectangle(pad, y, bw, gh); y -= gap; }
                if (hasPreview) { y -= ph; rcPreview = new Rectangle(pad, y, bw, ph); y -= gap; }
                if (hasScreen) { y -= gh; rcScreen = new Rectangle(pad, y, bw, gh); y -= gap; }
                if (hasOcr) { y -= gh; rcOcr = new Rectangle(pad, y, bw, gh); y -= gap; }
                rcCapture = new Rectangle(pad, pad, bw, y - pad);
            }
            else if (compact)
            {
                int pad = S(6);
                int bh = Math.Max(S(16), H - pad * 2);
                int tw = Math.Min(S(32), bh);
                int ty = pad + (bh - tw) / 2;
                rcClose = rcFolder = rcPreview = rcScreen = rcSettings = rcToggle = Rectangle.Empty;
                int minCap = S(28);
                int right = W - pad;
                int toggleW = Math.Min(tw, Math.Max(0, W - pad * 2 - S(4) - minCap));
                if (toggleW >= S(20))
                {
                    int tty = pad + (bh - toggleW) / 2;
                    rcToggle = new Rectangle(right - toggleW, tty, toggleW, toggleW);
                    right = rcToggle.X;
                    int room = Math.Max(0, (right - pad - minCap - S(4)) / (tw + S(2)));
                    bool showOcr = btnMiniOcr && room > 0;
                    if (showOcr) room--;
                    bool showScreen = btnMiniScreen && room > 0;
                    if (showScreen) room--;
                    if (btnMiniFolder && room > 0) rcFolder = TakeRight(ref right, ty, tw, S(2));
                    if (showScreen) rcScreen = TakeRight(ref right, ty, tw, S(2));
                    if (showOcr) rcOcr = TakeRight(ref right, ty, tw, S(2));
                    right -= S(4);
                }
                rcCapture = new Rectangle(pad, pad, Math.Max(S(16), right - pad), bh);
            }
            else
            {
                int pad = S(12), head = S(40), ib = S(28), bh = S(36);
                rcClose = new Rectangle(W - S(8) - ib, S(6), ib, ib);
                rcToggle = new Rectangle(rcClose.X - ib - S(2), S(6), ib, ib);
                rcSettings = new Rectangle(rcToggle.X - ib - S(2), S(6), ib, ib);
                int count = (btnMainFolder ? 1 : 0) + (btnMainScreen ? 1 : 0) +
                    (btnMainRecopy ? 1 : 0) + (btnMainOcr ? 1 : 0);
                int size = count == 0 ? bh : Math.Min(bh, (W - 2 * pad - S(40)) / count - S(2));
                int right = W - pad + S(2), y = H - pad - bh + (bh - size) / 2;
                if (btnMainFolder) rcFolder = TakeRight(ref right, y, size, S(2));
                if (btnMainScreen) rcScreen = TakeRight(ref right, y, size, S(2));
                if (btnMainRecopy) rcRecopy = TakeRight(ref right, y, size, S(2));
                if (btnMainOcr) rcOcr = TakeRight(ref right, y, size, S(2));
                rcCapture = new Rectangle(pad, H - pad - bh, (count == 0 ? W-pad : right-S(4)) - pad, bh);
                rcPreview = new Rectangle(pad, head, W - pad * 2, rcCapture.Y - S(10) - head);
            }
        }

        static Rectangle TakeRight(ref int right, int y, int size, int gap)
        {
            right -= size + gap;
            return new Rectangle(right, y, size, size);
        }

        Hit HitTest(Point p)
        {
            if (rcCapture.Contains(p)) return Hit.Capture;
            if (rcOcr.Contains(p)) return Hit.Ocr;
            if (rcRecopy.Contains(p)) return Hit.Recopy;
            if (rcScreen.Contains(p)) return Hit.Screen;
            if (rcSettings.Contains(p)) return Hit.Settings;
            if (rcToggle.Contains(p)) return Hit.Toggle;
            if (rcClose.Contains(p)) return Hit.Close;
            if (rcFolder.Contains(p)) return Hit.Folder;
            if (rcPreview.Contains(p)) return Hit.Preview;
            if (!compact && HeaderBounds.Contains(p)) return Hit.Header;
            return Hit.None;
        }

        Rectangle HeaderBounds { get { return new Rectangle(S(14), 0, rcSettings.X - S(20), S(40)); } }

        void PaintStatusIcon(Graphics g, RectangleF box, Color color)
        {
            if (statusKind == StatusKind.Partial) Draw.Exclaim(g, box, color);
            else if (statusKind == StatusKind.Busy)
            {
                using (Brush brush = new SolidBrush(color))
                    for (int dot = 0; dot < 3; dot++)
                        g.FillEllipse(brush, box.X + dot * box.Width / 3f, box.Y + box.Height * .4f,
                            box.Width * .2f, box.Height * .2f);
            }
            else if (statusKind == StatusKind.Ok) Draw.Check(g, box, color);
            else Draw.Cross(g, box, color);
        }

        RectangleF IconBox(Rectangle r)
        {
            float ic = 16f * s;
            return new RectangleF(r.X + (r.Width - ic) / 2f, r.Y + (r.Height - ic) / 2f, ic, ic);
        }

        void GhostButton(Graphics g, Rectangle r, Hit id)
        {
            if (pressed == id) Draw.FillRound(g, r, S(6), Palette.Blend(pal.Hover, pal.Ink, 0.10f));
            else if (hot == id) Draw.FillRound(g, r, S(6), pal.Hover);
        }

        const TextFormatFlags TextFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        protected override void OnPaint(PaintEventArgs e)
        {
            if (cache != null && (slide > 0 || sliding))
            {
                // 서랍이 움직이는 중이거나 들어가 있을 때: 그려 둔 그림을 붙이고 손잡이 띠만 덧칠한다
                Graphics g = e.Graphics;
                int cw = ClientSize.Width, w = S(5);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(cache, new Rectangle(dockRight ? 0 : cw - cache.Width, 0, cache.Width, cache.Height),
                    0, 0, cache.Width, cache.Height, GraphicsUnit.Pixel);
                g.PixelOffsetMode = PixelOffsetMode.Default;
                g.CompositingMode = CompositingMode.SourceOver;
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * Math.Max(0f, Math.Min(1f, slide))), pal.Ink)))
                    g.FillRectangle(b, dockRight ? 0 : cw - w, 0, w, cache.Height);
                return;
            }
            PaintTo(e.Graphics, ClientSize.Width, ClientSize.Height);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!tucked && slide <= 0 && !sliding) UpdateCompact();
            // 끌어서 크기를 바꾸는 동안에는 바로 그려서, 새로 드러난 자리가 비어 보이지 않게 한다
            if (sizing && IsHandleCreated && Visible) Update();
        }

        internal void PaintTo(Graphics g, int W, int H)
        {
            PaintBody(g, W, H);
            Rectangle focus = ButtonBounds(keyboardFocus);
            if (focus.Width > 4 && focus.Height > 4)
            {
                using (Pen pen = new Pen(keyboardFocus == Hit.Capture ? pal.Bg : pal.Muted))
                {
                    pen.DashStyle = DashStyle.Dot;
                    g.DrawRectangle(pen, Rectangle.Inflate(focus, -2, -2));
                }
            }
            if (slide <= 0) return;
            // 서랍이 들어갈수록 화면에 남는 쪽 가장자리가 손잡이 색으로 짙어진다
            int w = S(5);
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1f, slide)), pal.Ink)))
                g.FillRectangle(b, dockRight ? 0 : W - w, 0, w, H);
        }

        void PaintBody(Graphics g, int W, int H)
        {
            DoLayout(W, H);
            g.Clear(pal.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 캡처 버튼
            Color fill = pal.Ink;
            if (pressed == Hit.Capture) fill = Palette.Blend(pal.Ink, pal.Bg, 0.28f);
            else if (hot == Hit.Capture) fill = Palette.Blend(pal.Ink, pal.Bg, 0.14f);
            Draw.FillRound(g, rcCapture, S(7), fill);

            bool flash = compact && status != null;
            string label = flash
                ? (statusShort ?? L.T(statusKind == StatusKind.Ok ? (copyOn ? "copied_short" : "saved_short") : "failed_short"))
                : L.T("capture");
            int ic = S(16), gap = S(7);
            Size ts = TextRenderer.MeasureText(g, label, fTitle, Size.Empty, TextFlags);
            bool showLabel = rcCapture.Width >= ic + gap + ts.Width + S(18);
            int total = showLabel ? ic + gap + ts.Width : ic;
            int x0 = rcCapture.X + (rcCapture.Width - total) / 2;
            RectangleF box = new RectangleF(x0, rcCapture.Y + (rcCapture.Height - ic) / 2f, ic, ic);
            if (flash) PaintStatusIcon(g, box, pal.Bg);
            else Draw.Viewfinder(g, box, pal.Bg);
            if (showLabel)
                TextRenderer.DrawText(g, label, fTitle,
                    new Rectangle(x0 + ic + gap, rcCapture.Y, ts.Width + S(4), rcCapture.Height - S(1)), pal.Bg, TextFlags);

            PaintActionButton(g, rcOcr, Hit.Ocr);
            PaintActionButton(g, rcRecopy, Hit.Recopy);
            PaintActionButton(g, rcFolder, Hit.Folder);
            // 전체 화면
            if (!rcScreen.IsEmpty)
            {
                GhostButton(g, rcScreen, Hit.Screen);
                Draw.Monitor(g, IconBox(rcScreen), pal.Ink);
            }

            // 크기 전환
            if (!rcToggle.IsEmpty)
            {
                GhostButton(g, rcToggle, Hit.Toggle);
                if (compact) Draw.Expand(g, IconBox(rcToggle), pal.Ink); else Draw.Shrink(g, IconBox(rcToggle), pal.Ink);
            }
            if (compact)
            {
                if (!rcPreview.IsEmpty)
                {
                    Draw.FillRound(g, rcPreview, S(4), pal.Surface);
                    DrawThumb(g, rcPreview, S(2));
                }
                return;
            }

            GhostButton(g, rcClose, Hit.Close);
            Draw.Cross(g, IconBox(rcClose), pal.Ink);
            GhostButton(g, rcSettings, Hit.Settings);
            Draw.Sliders(g, IconBox(rcSettings), pal.Ink);

            // 머리글
            Rectangle head = HeaderBounds;
            if (status != null && head.Width >= S(16))
            {
                PaintStatusIcon(g, new RectangleF(head.X, (head.Height - S(14)) / 2f, S(14), S(14)), pal.Ink);
                head.X += S(19);
                head.Width -= S(19);
            }
            if (head.Width > S(30))
            {
                Font font = status == null ? fTitle : fBody;
                if (status != null && TextRenderer.MeasureText(g, status, font, Size.Empty, TextFlags).Width > head.Width)
                    font = fSmall;
                TextRenderer.DrawText(g, status ?? L.T("app"), font, head, pal.Ink, TextFlags | TextFormatFlags.EndEllipsis);
            }

            // 미리보기
            if (rcPreview.Height < S(24)) return;
            Draw.FillRound(g, rcPreview, S(7), pal.Surface);
            if (HasLatestCapture)
            {
                if (thumb != null) DrawThumb(g, rcPreview, S(8));
            }
            else
            {
                string l1 = registered[0] ? HotkeyText(0) : L.T("press_capture");
                string l2 = L.T("hint_drag");
                int lh1 = fBody.Height, lh2 = fSmall.Height, sp = S(3);
                TextFormatFlags cf = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                Rectangle tr = new Rectangle(rcPreview.X + S(8), rcPreview.Y, Math.Max(0, rcPreview.Width - S(16)), rcPreview.Height);
                if (rcPreview.Height >= lh1 + lh2 + sp + S(16))
                {
                    int y = rcPreview.Y + (rcPreview.Height - (lh1 + lh2 + sp)) / 2;
                    TextRenderer.DrawText(g, l1, fBody, new Rectangle(tr.X, y, tr.Width, lh1), pal.Ink, cf);
                    TextRenderer.DrawText(g, l2, fSmall, new Rectangle(tr.X, y + lh1 + sp, tr.Width, lh2), pal.Muted, cf);
                }
                else
                {
                    TextRenderer.DrawText(g, l1, fBody, tr, pal.Muted, cf);
                }
            }
        }

        void PaintActionButton(Graphics g, Rectangle bounds, Hit hit)
        {
            if (bounds.IsEmpty) return;
            GhostButton(g, bounds, hit);
            Color ink = (hit == Hit.Ocr || hit == Hit.Recopy) && !HasLatestCapture ? pal.Muted : pal.Ink;
            Draw.ActionIcon(g, hit, IconBox(bounds), ink);
        }

        void ClearFit()
        {
            if (fit != null) { fit.Dispose(); fit = null; }
            fitSrc = null;
        }

        void DrawThumb(Graphics g, Rectangle area, int inset)
        {
            if (thumb == null) return;
            float aw = area.Width - inset * 2, ah = area.Height - inset * 2;
            if (aw <= 4 || ah <= 4) return;
            float k = Math.Min(1f, Math.Min(aw / thumb.Width, ah / thumb.Height));
            int dw = Math.Max(1, (int)(thumb.Width * k)), dh = Math.Max(1, (int)(thumb.Height * k));
            Rectangle dst = new Rectangle(area.X + (area.Width - dw) / 2, area.Y + (area.Height - dh) / 2, dw, dh);
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if (sizing)
            {
                // 크기를 바꾸는 중에는 빠르게만 그리고, 놓으면 곱게 다시 그린다
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.DrawImage(thumb, dst);
            }
            else
            {
                // 곱게 줄인 그림은 한 번 만들어 두고 다시 쓴다 (마우스를 올릴 때마다 다시 줄이지 않도록)
                if (fit == null || fitSrc != thumb || fit.Width != dw || fit.Height != dh)
                {
                    ClearFit();
                    fit = new Bitmap(dw, dh, PixelFormat.Format32bppPArgb);
                    using (Graphics fg = Graphics.FromImage(fit))
                    using (ImageAttributes a = new ImageAttributes())
                    {
                        a.SetWrapMode(WrapMode.TileFlipXY);
                        fg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        fg.PixelOffsetMode = PixelOffsetMode.Half;
                        fg.DrawImage(thumb, new Rectangle(0, 0, dw, dh), 0, 0, thumb.Width, thumb.Height, GraphicsUnit.Pixel, a);
                    }
                    fitSrc = thumb;
                }
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImage(fit, dst, 0, 0, dw, dh, GraphicsUnit.Pixel);
            }
            g.PixelOffsetMode = PixelOffsetMode.Default;
            g.SmoothingMode = SmoothingMode.None;
            using (Pen pen = new Pen(pal.Line))
                g.DrawRectangle(pen, dst.X - 1, dst.Y - 1, dst.Width + 1, dst.Height + 1);
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        // ── 마우스 · 키보드 ────────────────────────────────────────

        void SetTip(string text)
        {
            tip.SetToolTip(this, text);
            tip.Active = false;
            tip.Active = true;
        }

        void SetHot(Hit h)
        {
            if (h == hot) return;
            hot = h;
            Invalidate();
            switch (h)
            {
                case Hit.Capture: SetTip(registered[0] ? L.F("tip_with_key", L.T("capture"), HotkeyText(0)) : L.T("capture")); break;
                case Hit.Ocr: SetTip(registered[2] ? L.F("tip_with_key", L.T("tip_ocr_button"), HotkeyText(2)) : L.T("tip_ocr_button")); break;
                case Hit.Recopy: SetTip(L.T("menu_recopy")); break;
                case Hit.Screen: SetTip(registered[1] ? L.F("tip_with_key", L.T("this_monitor"), HotkeyText(1)) : L.T("this_monitor")); break;
                case Hit.Settings: SetTip(L.T("settings")); break;
                case Hit.Toggle: SetTip(compact ? L.T("expand") : L.T("shrink")); break;
                case Hit.Close: SetTip(L.T("hide_to_tray")); break;
                case Hit.Folder: SetTip(L.T("open_folder")); break;
                case Hit.Header: SetTip(status); break;
                case Hit.Preview: SetTip(HasLatestFile ? L.T("preview_tip_v2") : null); break;
                default: SetTip(null); break;
            }
        }

        int pressedCaptureSeq;
        bool waitingForDragFile;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            ClearKeyboardFocus();
            if (tucked) { Untuck(); return; }
            if (e.Button != MouseButtons.Left) return;
            if (sliding) UntuckNow();
            waitingForDragFile = false;
            mouseDown = true;
            pressed = HitTest(e.Location);
            pressedCaptureSeq = captureSeq;
            downPt = e.Location;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ClearKeyboardFocus();
            if (tucked) return;
            if (mouseDown && e.Button == MouseButtons.Left)
            {
                int th = S(4);
                if (Math.Abs(e.X - downPt.X) <= th && Math.Abs(e.Y - downPt.Y) <= th) return;
                mouseDown = false;
                Hit was = pressed;
                pressed = Hit.None;
                hot = Hit.None;
                tip.Hide(this);
                Invalidate();
                if (was == Hit.Preview && pressedCaptureSeq != captureSeq) return;
                if (was == Hit.Preview && HasLatestFile) DragPreviewFile(lastPath);
                else if (was == Hit.Preview && latestSaving) waitingForDragFile = true;
                else
                {
                    // 어디를 잡아도 창이 움직인다
                    Native.ReleaseCapture();
                    Native.SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
                }
                return;
            }
            SetHot(HitTest(e.Location));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            waitingForDragFile = false;
            bool wasDown = mouseDown;
            mouseDown = false;
            Hit was = pressed;
            pressed = Hit.None;
            Invalidate();
            if (!wasDown || was == Hit.None || HitTest(e.Location) != was) return;
            if (was != Hit.Preview || pressedCaptureSeq == captureSeq) ActivateButton(was);
        }

        void ActivateButton(Hit was)
        {
            switch (was)
            {
                case Hit.Capture: StartCapture(false); break;
                case Hit.Ocr: StartOcrFromLast(null); break;
                case Hit.Recopy:
                    if (!HasLatestCapture) Flash(L.T("ocr_need_capture"), false, L.T("failed_short"), true);
                    else RecopyLast(captureSeq);
                    break;
                case Hit.Screen: StartCapture(true); break;
                case Hit.Settings: OpenSettings(); break;
                case Hit.Toggle: ToggleMini(); break;
                case Hit.Close:
                    Hide();   // 끝내지 않고 트레이로. 끝내기는 오른쪽 버튼 메뉴에 있다
                    if (hideMode != 2 && !closeTipShown)
                    {
                        closeTipShown = true;
                        SaveSettings(false);
                        NotifyTray(L.T("close_tray_hint"));
                    }
                    break;
                case Hit.Folder: OpenFolder(); break;
                case Hit.Preview: OpenLast(); break;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHot(Hit.None);
        }

        static readonly Hit[] Buttons = { Hit.Capture, Hit.Ocr, Hit.Recopy, Hit.Screen, Hit.Folder, Hit.Settings, Hit.Toggle, Hit.Close, Hit.Preview };

        Rectangle ButtonBounds(Hit button)
        {
            switch (button)
            {
                case Hit.Capture: return rcCapture;
                case Hit.Ocr: return rcOcr;
                case Hit.Recopy: return rcRecopy;
                case Hit.Screen: return rcScreen;
                case Hit.Folder: return rcFolder;
                case Hit.Settings: return rcSettings;
                case Hit.Toggle: return rcToggle;
                case Hit.Close: return rcClose;
                case Hit.Preview: return HasLatestCapture && (compact || rcPreview.Height >= S(24)) ? rcPreview : Rectangle.Empty;
                default: return Rectangle.Empty;
            }
        }

        void ClearKeyboardFocus()
        {
            if (keyboardFocus == Hit.None) return;
            keyboardFocus = Hit.None;
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.C))
            {
                ActivateButton(Hit.Recopy);
                return true;
            }
            DoLayout(ClientSize.Width, ClientSize.Height);
            if (keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab))
            {
                int delta = keyData == Keys.Tab ? 1 : -1;
                int index = Array.IndexOf(Buttons, keyboardFocus);
                if (index < 0 && delta < 0) index = 0;
                for (int count = 0; count < Buttons.Length; count++)
                {
                    index = (index + delta + Buttons.Length) % Buttons.Length;
                    Rectangle b = ButtonBounds(Buttons[index]);
                    if (b.Width > 0 && b.Height > 0) { keyboardFocus = Buttons[index]; break; }
                }
                Invalidate();
                return true;
            }
            Rectangle focus = ButtonBounds(keyboardFocus);
            if (keyData == Keys.Apps || keyData == (Keys.Shift | Keys.F10))
            {
                Rectangle anchor = focus.IsEmpty ? (HasLatestCapture && !rcPreview.IsEmpty ? rcPreview : rcCapture) : focus;
                Point p = new Point(anchor.X + anchor.Width / 2, anchor.Y + anchor.Height / 2);
                keyboardMenuPoint = p;
                try { ContextMenu.Show(this, p); }
                finally { keyboardMenuPoint = null; }
                return true;
            }
            if (keyData == Keys.Enter || keyData == Keys.Space)
            {
                ActivateButton(focus.Width > 0 && focus.Height > 0 ? keyboardFocus : Hit.Capture);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ── 캡처 ──────────────────────────────────────────────────

        Timer pendingCapture;

        bool CaptureWindowAvailable { get { return !IsDisposed && !Disposing && IsHandleCreated; } }

        void CancelPendingCapture(object sender, EventArgs e)
        {
            HandleDestroyed -= CancelPendingCapture;
            pendingCapture.Dispose();
            pendingCapture = null;
        }

        void StartCaptureSoon(int ms, bool full, bool textMode = false)
        {
            if (capturing || pendingCapture != null || !CaptureWindowAvailable) return;
            pendingCapture = new Timer { Interval = ms };
            pendingCapture.Tick += delegate
            {
                CancelPendingCapture(null, EventArgs.Empty);
                StartCapture(full, textMode);
            };
            HandleDestroyed += CancelPendingCapture;
            pendingCapture.Start();
        }

        // full: 고르는 화면 없이, 마우스가 있는 모니터 한 대를 통째로 찍는다
        void StartCapture(bool full, bool textMode = false)
        {
            if (capturing || pendingCapture != null || !CaptureWindowAvailable) return;
            capturing = true;
            Bitmap result = null;
            try
            {
                Point cursor = Cursor.Position;
                IntPtr before = Native.GetForegroundWindow();
                bool hid = Visible;
                SettingsForm panel = settings != null && settings.Visible ? settings : null;
                try
                {
                    tip.Hide(this);
                    if (hid)
                    {
                        SetTransitions(Handle, false);
                        Hide();
                    }
                    if (panel != null)
                    {
                        SetTransitions(panel.Handle, false);
                        if (!Native.SetWindowPos(panel.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0080))
                            throw new InvalidOperationException();
                    }
                    if (hid || panel != null)
                    {
                        bool flushed = false;
                        try { flushed = Native.DwmFlush() == 0 && Native.DwmFlush() == 0 && Native.DwmFlush() == 0; } catch { }
                        Thread.Sleep(flushed ? 20 : 220);
                    }
                    if (full) result = Screens.Grab(Screen.FromPoint(cursor).Bounds);
                    else
                    {
                        Rectangle vs = SystemInformation.VirtualScreen;
                        using (Bitmap shot = Screens.Grab(vs))
                        using (Overlay o = new Overlay(shot, vs, Screens.WindowRects(vs), cursor, textMode))
                        {
                            EventHandler cancel = delegate { o.DialogResult = DialogResult.Cancel; };
                            HandleDestroyed += cancel;
                            activeOverlay = o;
                            try
                            {
                                DialogResult choice = o.ShowDialog(this);
                                if (choice == DialogResult.Abort) throw new InvalidOperationException();
                                if (choice == DialogResult.OK)
                                {
                                    textMode = o.TextMode;
                                    result = shot.Clone(o.Selection, PixelFormat.Format24bppRgb);
                                }
                            }
                            finally { activeOverlay = null; HandleDestroyed -= cancel; }
                        }
                    }
                }
                finally
                {
                    if (CaptureWindowAvailable)
                    {
                        bool otherApp = before != IntPtr.Zero && before != Handle;
                        if (hid)
                        {
                            showNoActivate = otherApp;
                            try { Show(); Update(); }
                            finally { showNoActivate = false; if (CaptureWindowAvailable) SetTransitions(Handle, true); }
                        }
                        if (panel != null && !panel.IsDisposed && panel.IsHandleCreated)
                        {
                            Native.SetWindowPos(panel.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0040);
                            SetTransitions(panel.Handle, true);
                            panel.Update();
                        }
                        if (otherApp) Native.SetForegroundWindow(before);
                    }
                }
                if (result != null && CaptureWindowAvailable)
                {
                    Bitmap owned = result;
                    result = null;
                    AcceptCapture(owned, textMode);
                }
            }
            catch
            {
                if (CaptureWindowAvailable) Flash(L.T("capture_failed"), false, L.T("failed_short"), true);
            }
            finally
            {
                if (result != null) result.Dispose();
                capturing = false;
            }
        }

        internal void AcceptCapture(Bitmap owned, bool textMode)
        {
            if (!textMode) { Deliver(owned); return; }
            CancelOcr();
            Recognize(owned, OcrLanguage, ocrSeq, clipboardTarget.Sequence);
        }

        void SetTransitions(IntPtr hwnd, bool on)
        {
            try
            {
                int v = on ? 0 : 1; // DWMWA_TRANSITIONS_FORCEDISABLED
                Native.DwmSetWindowAttribute(hwnd, 3, ref v, 4);
            }
            catch { }
        }

        internal enum ClipboardWrite { Failed, Written, Changed }

        // Keep native handles and encoding in the tested path without touching a user's clipboard in tests.
        internal class ClipboardTarget
        {
            public virtual uint Sequence { get { return Native.GetClipboardSequenceNumber(); } }
            public virtual bool Open(IntPtr owner) { return Native.OpenClipboard(owner); }
            public virtual bool Empty() { return Native.EmptyClipboard(); }
            public virtual bool Set(uint format, IntPtr block) { return Native.SetClipboardData(format, block) != IntPtr.Zero; }
            public virtual void Close() { Native.CloseClipboard(); }
        }

        readonly ClipboardTarget clipboardTarget;


        sealed class ClipboardMemory : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid
        {
            public ClipboardMemory(byte[] bytes) : base(true)
            {
                SetHandle(Native.GlobalAlloc(2, (UIntPtr)(uint)bytes.Length)); // GMEM_MOVEABLE
                if (IsInvalid) throw new OutOfMemoryException();
                IntPtr address = Native.GlobalLock(handle);
                if (address == IntPtr.Zero) throw new OutOfMemoryException();
                try { Marshal.Copy(bytes, 0, address, bytes.Length); }
                finally { Native.GlobalUnlock(handle); }
            }

            public bool Publish(ClipboardTarget target, uint format)
            {
                if (!target.Set(format, handle)) return false;
                SetHandleAsInvalid(); // Windows owns this block now.
                return true;
            }

            protected override bool ReleaseHandle() { return Native.GlobalFree(handle) == IntPtr.Zero; }
        }

        Task<ClipboardWrite> TrySetClipboardTextIfUnchanged(string text, uint expectedSeq)
        {
            int request = ocrSeq;
            return Task.Run(delegate
            {
                return PublishClipboard(13, Encoding.Unicode.GetBytes(text + "\0"), null, expectedSeq, request);
            });
        }

        internal ClipboardWrite CopyImage(ClipboardImage image, uint expectedSeq, int request)
        {
            return PublishClipboard(Native.RegisterClipboardFormatW("PNG"), image.Png, image.Dib, expectedSeq, request);
        }

        // Only called on workers. Create and destroy HWND_MESSAGE on the publishing thread.
        ClipboardWrite PublishClipboard(uint format, byte[] bytes, byte[] dib, uint expectedSeq, int request)
        {
            if (format == 0 || expectedSeq == 0) return ClipboardWrite.Failed;
            if (request != ocrSeq) return ClipboardWrite.Changed;
            using (ClipboardMemory first = new ClipboardMemory(bytes))
            using (ClipboardMemory second = dib == null ? null : new ClipboardMemory(dib))
            {
                IntPtr owner = Native.CreateWindowExW(0, "STATIC", "", 0, 0, 0, 0, 0,
                    new IntPtr(-3), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                if (owner == IntPtr.Zero) return ClipboardWrite.Failed;
                try
                {
                    for (int attempt = 0; attempt < 10; attempt++)
                    {
                        if (attempt > 0) Thread.Sleep(attempt * 10); // 10 + ... + 90 = 450 ms
                        if (request != ocrSeq) return ClipboardWrite.Changed;
                        if (!clipboardTarget.Open(owner)) continue;
                        try
                        {
                            if (request != ocrSeq || clipboardTarget.Sequence != expectedSeq)
                                return ClipboardWrite.Changed;
                            if (!clipboardTarget.Empty() || !first.Publish(clipboardTarget, format)) return ClipboardWrite.Failed;
                            if (second != null && !second.Publish(clipboardTarget, 8)) // CF_DIB
                            {
                                clipboardTarget.Empty(); // Never expose a partial image transaction.
                                return ClipboardWrite.Failed;
                            }
                            return ClipboardWrite.Written;
                        }
                        finally { clipboardTarget.Close(); }
                    }
                    return ClipboardWrite.Failed;
                }
                finally { Native.DestroyWindow(owner); }
            }
        }

        void Deliver(Bitmap bmp)
        {
            long bytes = ((long)bmp.Width * Image.GetPixelFormatSize(bmp.PixelFormat) + 31) / 32 * 4 * bmp.Height;
            lock (saveQueue)
            {
                if (saveQueue.Count >= 4 || bytes > 128L * 1024 * 1024 - saveBytes)
                {
                    bmp.Dispose();
                    Flash(L.T("save_busy"), StatusKind.Busy, L.T("save_busy_short"), true);
                    return;
                }
                saveBytes += bytes;
            }
            // Opening and cancelling a second selection must not discard a pending copy.
            CancelOcr();
            SaveJob job = new SaveJob { Image = bmp, Bytes = bytes, Seq = ++captureSeq,
                Feedback = ocrSeq, Copy = copyOn, Jpeg = format == 1, Directory = saveDir,
                RemoteFit = ClipRemoteFit, Clipboard = copyOn ? clipboardTarget.Sequence : 0,
                Name = DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") };
            latestSaving = true;
            ClearLatestFile();
            afterSave = null;
            ClearStatus();
            lock (saveQueue)
            {
                saveQueue.Enqueue(job);
                if (!saveWorkerRunning)
                {
                    try
                    {
                        new Thread(SaveLoop) { IsBackground = false }.Start();
                        saveWorkerRunning = true;
                    }
                    catch
                    {
                        saveQueue.Dequeue();
                        saveBytes -= bytes;
                        bmp.Dispose();
                        Saved(job, null, null);
                        return;
                    }
                }
            }
            if (hideMode == 1 && CaptureWindowAvailable) Untuck();
        }

        void SaveLoop()
        {
            for (;;)
            {
                SaveJob job;
                lock (saveQueue)
                {
                    if (saveQueue.Count == 0) { saveWorkerRunning = false; return; }
                    job = saveQueue.Dequeue();
                }
                string path = null;
                Bitmap small = null;
                if (job.Copy)
                {
                    try
                    {
                        if (job.Feedback != ocrSeq) job.Written = ClipboardWrite.Changed;
                        else
                        {
                            ClipboardImage image = ClipboardImage.Encode(job.Image, job.RemoteFit, out job.OriginalPng);
                            job.Fitted = image.Fitted;
                            job.Written = CopyImage(image, job.Clipboard, job.Feedback);
                        }
                    }
                    catch { job.Written = ClipboardWrite.Failed; }
                }
                try
                {
                    string stem = Path.Combine(CaptureFolder.Resolve(job.Directory), job.Name);
                    path = SaveCapture(job.Image, stem, job.Jpeg ? ".jpg" : ".png", 1, job.OriginalPng);
                }
                catch { }
                try { if (path != null) small = Screens.Thumb(job.Image, 900); } catch { }
                finally
                {
                    job.Image.Dispose();
                    job.Image = null;
                    job.OriginalPng = null;
                    lock (saveQueue) saveBytes -= job.Bytes;
                }
                PostResult(small, delegate(Bitmap b) { Saved(job, path, b); });
            }
        }

        static class JpegCodec
        {
            internal static readonly ImageCodecInfo Encoder = FindJpegEncoder();
        }
        static ImageCodecInfo FindJpegEncoder()
        {
            foreach (ImageCodecInfo codec in ImageCodecInfo.GetImageEncoders())
                if (codec.FormatID == ImageFormat.Jpeg.Guid) return codec;
            return null;
        }

        static string CapturePath(string stem, string ext, int n)
        {
            return stem + (n == 1 ? "" : " (" + n + ")") + ext;
        }

        static string SaveCapture(Bitmap image, string stem, string ext, int n, byte[] originalPng)
        {
            string dir = Path.GetDirectoryName(stem);
            Directory.CreateDirectory(dir);
            string temp = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
            FileStream stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (stream)
                {
                    ImageCodecInfo jpeg = ext == ".jpg" ? JpegCodec.Encoder : null;
                    if (ext == ".png" && originalPng != null) stream.Write(originalPng, 0, originalPng.Length);
                    else if (jpeg != null)
                    {
                        using (EncoderParameters ep = new EncoderParameters(1))
                        {
                            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
                            image.Save(stream, jpeg, ep);
                        }
                    }
                    else image.Save(stream, ext == ".jpg" ? ImageFormat.Jpeg : ImageFormat.Png);
                }
                // 같은 폴더 안에서 완성된 파일만 공개한다. 다른 프로그램이 먼저 쓴 이름도 보존한다.
                for (;; n++)
                {
                    string path = CapturePath(stem, ext, n);
                    try
                    {
                        File.Move(temp, path);
                        temp = null;
                        return path;
                    }
                    catch (IOException ex)
                    {
                        int code = ex.HResult & 0xffff;
                        if (code != 80 && code != 183) throw; // ERROR_FILE_EXISTS / ERROR_ALREADY_EXISTS
                    }
                }
            }
            finally { if (temp != null) File.Delete(temp); }
        }

        void Saved(SaveJob job, string path, Bitmap small)
        {
            int seq = job.Seq;
            bool copied = job.Written == ClipboardWrite.Written;
            bool copy = job.Copy && job.Written != ClipboardWrite.Changed;
            if (path != null)
            {
                int index = recent.FindIndex(delegate(KeyValuePair<int, string> entry) { return entry.Key < seq; });
                recent.Insert(index < 0 ? recent.Count : index, new KeyValuePair<int, string>(seq, path));
                if (recent.Count > 5) recent.RemoveAt(5);
            }
            bool saved = path != null;
            string message = !copy ? (saved ? "saved" : "save_failed")
                : copied ? (saved ? "copied_saved" : "copied_not_saved")
                : saved ? "saved_not_copied" : "save_failed";
            bool fitted = copied && job.Fitted;
            if (fitted) message = saved ? "clip_fitted_saved" : "clip_fitted_not_saved";
            bool failed = !saved || (copy && !copied);
            if (seq != captureSeq)
            {
                if (small != null) small.Dispose();
                if (failed) NotifyTray(L.T(message));
                return;
            }
            latestSaving = false;
            ClearFit();
            if (thumb != null) thumb.Dispose();
            thumb = small;
            lastPath = path;
            Invalidate();
            if (saved && hot == Hit.Preview) SetTip(L.T("preview_tip_v2"));
            bool partial = failed && (copied || saved);
            if (job.Feedback == ocrSeq)
                Flash(L.T(message), partial ? StatusKind.Partial : failed ? StatusKind.Error : StatusKind.Ok,
                    L.T(partial ? (saved ? "copy_failed_short" : "save_failed_short") :
                        fitted ? "clip_fitted_short" : copied ? "copied_short" : saved ? "saved_short" : "failed_short"), failed || fitted);
            else if (failed && (!Visible || tucked)) NotifyTray(L.T(message));
            Action<string> next = afterSave;
            afterSave = null;
            if (next != null) next(path);
            if (waitingForDragFile)
            {
                waitingForDragFile = false;
                if (saved && pressedCaptureSeq == seq && Capture && (MouseButtons & MouseButtons.Left) != 0)
                    DragPreviewFile(path);
            }
        }

        void ClearStatus()
        {
            statusTimer.Stop();
            status = statusShort = null;
            statusKind = StatusKind.None;
            if (hot == Hit.Header) SetTip(null);
            Invalidate();
        }

        void Flash(string text, bool ok, string shortText, bool notifyHidden)
        {
            Flash(text, ok ? StatusKind.Ok : StatusKind.Error, shortText, notifyHidden);
        }

        void Flash(string text, StatusKind kind, string shortText, bool notifyHidden)
        {
            status = text;
            statusKind = kind;
            statusShort = shortText;
            if (hot == Hit.Header) SetTip(status);
            statusTimer.Stop();
            statusTimer.Interval = kind == StatusKind.Error || kind == StatusKind.Partial ? 4000 : 2200;
            statusTimer.Start();
            Invalidate();
            if (notifyHidden && (!Visible || tucked)) NotifyTray(text);
        }

        void NotifyTray(string text)
        {
            try
            {
                if (tray.Visible) tray.ShowBalloonTip(3000, L.T("app"), text, ToolTipIcon.None);
            }
            catch { }
        }

        void WarnFailedHotkeys(bool visible)
        {
            if (warnedHotkeys || HotkeysInactive) return;
            warnedHotkeys = true;
            List<string> failed = new List<string>();
            for (int i = 0; i < hkKeys.Length; i++)
                if (HotkeyAssigned(i) && !HotkeyOk(i)) failed.Add(HotkeyText(i));
            if (failed.Count == 0) return;
            string msg = L.F("hotkey_conflict", string.Join(", ", failed.ToArray()));
            if (visible) Flash(msg, false, L.T("failed_short"), false);
            else NotifyTray(msg);
        }

        static bool IsInsideFolder(string filePath, string folder)
        {
            try
            {
                string fdir = Path.GetFullPath(Path.GetDirectoryName(filePath) ?? "").TrimEnd('\\');
                string dir = Path.GetFullPath(folder).TrimEnd('\\');
                return string.Equals(fdir, dir, StringComparison.OrdinalIgnoreCase) ||
                    fdir.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        void CancelOcr()
        {
            ++ocrSeq;
            ocrTimer.Stop();
            afterSave = null;
            pendingFileRead = null;
            if (pendingOcr != null) { pendingOcr.Image.Dispose(); pendingOcr = null; }
            lock (ocrSubmission)
                if (ocr != null) ocr.CancelCurrent();
            ClearOcrProgress();
        }

        void ClearOcrProgress()
        {
            if (statusKind == StatusKind.Busy) ClearStatus();
        }

        internal void ProbeOcrAsync()
        {
            if (probing) return;
            probing = true;
            Ocr.ProbeAsync(delegate(OcrCapabilities result)
            {
                PostResult(null, delegate
                {
                    probing = false;
                    capabilities = result;
                    AutomaticLanguageTag = result.AutomaticTag;
                    if (settings != null && !settings.IsDisposed) settings.RefreshOcr();
                });
            });
        }

        void Recognize(Bitmap owned, string tag, int seq, uint clipboard, bool explicitLanguage = false)
        {
            if (seq != ocrSeq) { owned.Dispose(); return; }
            if (pendingOcr != null) pendingOcr.Image.Dispose();
            pendingOcr = new OcrWork { Image = owned, Tag = tag, Seq = seq,
                Clipboard = clipboard, ExplicitLanguage = explicitLanguage };
            if (statusKind != StatusKind.Busy) ocrTimer.Start();
            StartPendingOcr();
        }

        void StartPendingOcr()
        {
            if (runningOcr || pendingOcr == null) return;
            OcrWork work = pendingOcr;
            pendingOcr = null;
            runningOcr = true;
            OcrService service = Ocr;
            ThreadPool.QueueUserWorkItem(async delegate
            {
                OcrResult result;
                try { result = await RunOcrAsync(work, service).ConfigureAwait(false); }
                catch (Exception ex) { result = new OcrResult(OcrStatus.EngineError, null, null, null, ex.HResult); }
                finally { if (work.Image != null) { work.Image.Dispose(); work.Image = null; } }
                PostResult(null, delegate
                {
                    runningOcr = false;
                    if (work.Seq == ocrSeq) ReportOcr(work, result);
                    StartPendingOcr();
                });
            });
        }

        async Task<OcrResult> RunOcrAsync(OcrWork work, OcrService service)
        {
            Stopwatch elapsed = Stopwatch.StartNew();
            int backoff = 60;
            while (work.Seq == ocrSeq)
            {
                int remaining = 15000 - (int)elapsed.ElapsedMilliseconds;
                if (remaining <= 0) return new OcrResult(OcrStatus.TimedOut, null, null, null, 0);
                bool fallback = !work.ExplicitLanguage && !String.IsNullOrEmpty(work.Tag);
                // The service consumes even a Busy request. Retain pixels only if we may need a retry.
                bool retain = drainingOcr || fallback;
                var done = new TaskCompletionSource<OcrResult>();
                Bitmap input = retain ? (Bitmap)work.Image.Clone() : work.Image;
                lock (ocrSubmission)
                {
                    if (work.Seq != ocrSeq)
                    {
                        if (retain) input.Dispose();
                        break;
                    }
                    if (!retain) work.Image = null;
                    int submitted = service.RecognizeAsync(input, work.Tag, remaining,
                        delegate(int id, OcrResult r) { done.TrySetResult(r); });
                    if (submitted == 0) break;
                }
                OcrResult result = await done.Task.ConfigureAwait(false);
                drainingOcr = result.Status == OcrStatus.Cancelled || result.Status == OcrStatus.TimedOut ||
                    result.Status == OcrStatus.Busy;
                if (work.Seq != ocrSeq) return result;
                // A timeout/cancel callback may precede the native terminal state.
                if (result.Status == OcrStatus.Busy && retain)
                {
                    await Task.Delay(backoff).ConfigureAwait(false);
                    backoff = Math.Min(500, backoff * 2);
                    continue;
                }
                if (result.Status != OcrStatus.LanguageUnavailable || !fallback) return result;
                string missing = work.Tag;
                work.Tag = "";
                PostResult(null, delegate
                {
                    if (work.Seq != ocrSeq) return;
                    if (String.Equals(OcrLanguage, missing, StringComparison.OrdinalIgnoreCase))
                    {
                        OcrLanguage = "";
                        SaveSettings(false);
                    }
                    ProbeOcrAsync();
                });
            }
            return new OcrResult(OcrStatus.Cancelled, null, null, null, 0);
        }

        Task<bool> SaveOcrText(string text)
        {
            string customCapture = saveDir, customText = OcrTxtDir, subfolder = L.T("ocr_txt_subfolder");
            int location = OcrTxtLoc;
            bool daily = OcrTxtAppend;
            DateTime now = DateTime.Now;
            var done = new TaskCompletionSource<bool>();
            Thread writer = new Thread(delegate()
            {
                try
                {
                    string folder = OcrTextStore.ResolveFolder(customCapture, location, customText, subfolder);
                    OcrTextStore.Save(folder, text, daily, now);
                    done.TrySetResult(true);
                }
                catch { done.TrySetResult(false); }
            });
            writer.IsBackground = false;
            try { writer.Start(); }
            catch { done.TrySetResult(false); }
            return done.Task;
        }

        async void ReportOcr(OcrWork work, OcrResult result)
        {
            ocrTimer.Stop();
            if (String.IsNullOrEmpty(work.Tag) && !String.IsNullOrEmpty(result.LanguageTag))
                AutomaticLanguageTag = result.LanguageTag;
            if (capabilities == null) ProbeOcrAsync();
            string key = "ocr_failed", shortKey = "failed_short";
            StatusKind kind = StatusKind.Error;
            switch (result.Status)
            {
                case OcrStatus.Ok:
                    if (String.IsNullOrWhiteSpace(result.Text)) goto case OcrStatus.NoText;
                    Task<bool> savingText = OcrTxtSave ? SaveOcrText(result.Text) : null;
                    ClipboardWrite written;
                    try { written = await TrySetClipboardTextIfUnchanged(result.Text, work.Clipboard); }
                    catch (Exception) { written = ClipboardWrite.Failed; }
                    bool saved = savingText != null && await savingText;
                    if (!CaptureWindowAvailable || work.Seq != ocrSeq) return;
                    if (savingText != null)
                    {
                        if (written == ClipboardWrite.Changed)
                        {
                            Flash(L.T(saved ? "ocr_txt_saved" : "ocr_txt_failed"),
                                saved ? StatusKind.Ok : StatusKind.Error,
                                L.T(saved ? "saved_short" : "save_failed_short"), true);
                            return;
                        }
                        bool copied = written == ClipboardWrite.Written;
                        if (saved && copied)
                            Flash(L.F("ocr_copied_saved", OcrService.CountChars(result.Text)), StatusKind.Ok, L.T("copied_short"), true);
                        else if (copied || saved)
                            Flash(L.T(copied ? "ocr_copied_not_saved" : "ocr_saved_not_copied"), StatusKind.Partial,
                                L.T(copied ? "save_failed_short" : "copy_failed_short"), true);
                        else Flash(L.T("ocr_copy_failed"), StatusKind.Error, L.T("failed_short"), true);
                        return;
                    }
                    if (written == ClipboardWrite.Changed)
                    {
                        ClearOcrProgress();
                        return;
                    }
                    key = "ocr_copy_failed";
                    if (written == ClipboardWrite.Written)
                    {
                        key = "ocr_copied";
                        shortKey = "copied_short";
                        kind = StatusKind.Ok;
                    }
                    break;
                case OcrStatus.NoText: key = "ocr_no_text"; shortKey = "ocr_no_text_short"; break;
                case OcrStatus.NoLanguage:
                case OcrStatus.LanguageUnavailable: key = "ocr_no_lang"; break;
                case OcrStatus.ApiUnavailable:
                case OcrStatus.AccessDenied: key = "ocr_unavailable"; break;
                case OcrStatus.Busy: key = "ocr_busy"; kind = StatusKind.Busy; shortKey = "ocr_reading_short"; break;
            }
            Flash(kind == StatusKind.Ok ? L.F(key, OcrService.CountChars(result.Text)) : L.T(key),
                kind, L.T(shortKey), true);
        }

        void StartOcrFromLast(string tag)
        {
            if (!HasLatestCapture)
            {
                Flash(L.T("ocr_need_capture"), StatusKind.Error, L.T("ocr_no_text_short"), true);
                return;
            }
            ReadImage(null, tag ?? OcrLanguage, true, tag != null);
        }

        void RecopyLast(int targetSeq)
        {
            if (targetSeq == captureSeq && HasLatestCapture) ReadImage(null, null, false);
        }

        // A null path follows the newest capture, including a pending save. Recent entries stay pinned.
        void ReadImage(string selectedPath, string tag, bool text, bool explicitLanguage = false, bool commandFile = false)
        {
            CancelOcr();
            int seq = ocrSeq;
            uint clipboard = clipboardTarget.Sequence;
            Action<string> read = delegate(string path)
            {
                if (seq != ocrSeq) return;
                if (path == null) { ocrTimer.Stop(); FileFailed(null, null); return; }
                bool fitRemote = ClipRemoteFit;
                pendingFileRead = delegate { DecodeImage(path, tag, text, explicitLanguage, seq, clipboard, fitRemote, commandFile); };
                StartPendingFileRead();
            };
            if (text) ocrTimer.Start();
            if (selectedPath != null) read(selectedPath);
            else if (latestSaving) afterSave = read;
            else read(lastPath);
        }

        void StartPendingFileRead()
        {
            if (readingFile || pendingFileRead == null) return;
            Action read = pendingFileRead;
            pendingFileRead = null;
            readingFile = true;
            ThreadPool.QueueUserWorkItem(delegate { read(); });
        }

        void DecodeImage(string path, string tag, bool text, bool explicitLanguage, int seq, uint clipboard,
            bool fitRemote, bool commandFile)
        {
            Bitmap decoded = null;
            bool fitted = false;
            ClipboardWrite written = ClipboardWrite.Failed;
            Exception error = null;
            try
            {
                if (seq != ocrSeq) return;
                using (FileStream file = commandFile ? CommandImage.Open(path) : File.OpenRead(path))
                {
                    if (seq != ocrSeq) return;
                    using (Bitmap source = new Bitmap(file))
                    {
                        if (seq != ocrSeq) return;
                        if (commandFile && (long)source.Width * source.Height > 36000000)
                            throw new InvalidDataException("Image dimensions exceed the OCR limit");
                        decoded = source.Clone(new Rectangle(Point.Empty, source.Size), PixelFormat.Format24bppRgb);
                    }
                }
                if (!text && seq == ocrSeq)
                {
                    try
                    {
                        byte[] original;
                        ClipboardImage image = ClipboardImage.Encode(decoded, fitRemote, out original);
                        fitted = image.Fitted;
                        written = CopyImage(image, clipboard, seq);
                    }
                    catch { written = ClipboardWrite.Failed; }
                }
            }
            catch (Exception ex) { error = ex; }
            finally
            {
                if ((!text || seq != ocrSeq || error != null) && decoded != null) { decoded.Dispose(); decoded = null; }
                PostResult(decoded, delegate(Bitmap image)
                {
                    readingFile = false;
                    StartPendingFileRead();
                    if (seq != ocrSeq) { if (image != null) image.Dispose(); return; }
                    if (error != null) { ocrTimer.Stop(); FileFailed(path, error); return; }
                    if (text) Recognize(image, tag, seq, clipboard, explicitLanguage);
                    else if (written == ClipboardWrite.Written)
                        Flash(L.T(fitted ? "clip_fitted" : "image_recopied"), true,
                            L.T(fitted ? "clip_fitted_short" : "copied_short"), true);
                    else if (written == ClipboardWrite.Failed)
                        Flash(L.T("copy_failed_short"), false, L.T("copy_failed_short"), true);
                });
            }
        }

        void ClearLatestFile()
        {
            lastPath = null;
            waitingForDragFile = false;
            ClearFit();
            if (thumb != null) { thumb.Dispose(); thumb = null; }
            if (hot == Hit.Preview) SetTip(null);
            Invalidate();
        }

        void ForgetMissingFile(string path, Exception error)
        {
            if (path != null && (error is FileNotFoundException || error is DirectoryNotFoundException))
            {
                recent.RemoveAll(delegate(KeyValuePair<int, string> item) { return item.Value == path; });
                if (lastPath == path) ClearLatestFile();
            }
        }

        void FileFailed(string path, Exception error)
        {
            ForgetMissingFile(path, error);
            Flash(L.T("image_missing"), false, L.T("failed_short"), true);
        }

        void OpenFolder()
        {
            string custom = saveDir, path = lastPath;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string dir = CaptureFolder.Resolve(custom);
                    Directory.CreateDirectory(dir);
                    bool select = false;
                    if (path != null && IsInsideFolder(path, dir))
                    {
                        try { File.GetAttributes(path); select = true; }
                        catch (IOException ex) { PostResult(null, delegate { ForgetMissingFile(path, ex); }); }
                        catch (UnauthorizedAccessException) { }
                    }
                    if (select)
                    {
                        using (Process opened = Process.Start("explorer.exe", "/select,\"" + path + "\"")) { }
                    }
                    else using (Process opened = Process.Start(dir)) { }
                }
                catch { PostResult(null, delegate { Flash(L.T("open_folder_failed"), false, L.T("failed_short"), true); }); }
            });
        }

        void DragPreviewFile(string path)
        {
            int seq = captureSeq;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { File.GetAttributes(path); }
                catch (Exception ex)
                {
                    PostResult(null, delegate { if (captureSeq == seq) FileFailed(path, ex); });
                    return;
                }
                PostResult(null, delegate
                {
                    if (seq != captureSeq || path != lastPath || !Capture || (MouseButtons & MouseButtons.Left) == 0) return;
                    try
                    {
                        DataObject data = new DataObject(DataFormats.FileDrop, new string[] { path });
                        DoDragDrop(data, DragDropEffects.Copy);
                    }
                    catch (ExternalException ex) { FileFailed(path, ex); }
                });
            });
        }

        void OpenLast()
        {
            if (HasLatestFile) OpenFile(lastPath);
            else if (latestSaving) Flash(L.T("save_busy"), StatusKind.Busy, L.T("save_busy_short"), false);
        }

        void OpenFile(string path)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    File.GetAttributes(path);
                    using (Process opened = Process.Start(path)) { }
                }
                catch (Exception ex) { PostResult(null, delegate { FileFailed(path, ex); }); }
            });
        }

#if DEBUG
        internal Bitmap DebugRender(int w, int h, bool dark, float scale, Bitmap sample, string st, Hit hover,
            StatusKind kind = StatusKind.Ok, string shortText = null)
        {
            SetScale(scale);
            pal = Palette.Get(dark);
            ClearFit();
            thumb = sample;
            lastPath = sample == null ? null : "sample.png";
            status = st;
            statusShort = shortText;
            statusKind = kind;
            hot = hover;
            registered[0] = registered[1] = true;
            Bitmap b = new Bitmap((int)(w * scale), (int)(h * scale), PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(b)) PaintTo(g, b.Width, b.Height);
            thumb = null;
            lastPath = null;
            ClearFit();
            return b;
        }
#endif
    }

    // 설정 창: 열 줄이 한눈에 들어오는 목록. 확인·취소 없이 바꾸는 즉시 적용된다.
    sealed class SettingsForm : Form
    {
        new const TextFormatFlags Left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        // 너비를 잴 때는 말줄임 옵션을 빼야 한다 (넣으면 줄어든 너비가 나온다)
        const TextFormatFlags Measure = TextFormatFlags.Left | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        static readonly string[] Tabs = { "tab_capture", "tab_buttons", "tab_ocr" };
        static readonly string[] CaptureRows = { "row_hk_area", "row_hk_full", "row_hk_yield", "row_folder", "row_format",
            "row_copy", "row_clip_remote_fit", "mini_shape", "hide_mode", "row_drawer_click", "always_top", "row_autostart", "row_lang" };
        static readonly string[] ButtonRows = { "btn_target_main", "btn_preview_label", "btn_capture_fixed",
            "btn_ocr", "btn_screen", "btn_folder", "btn_recopy" };
        static readonly string[] TextRows = { "row_hk_ocr_last", "row_hk_ocr", "row_ocr_lang", "row_ocr_txt_save",
            "row_ocr_txt_loc", "row_ocr_txt_mode" };
        static readonly string[] CustomTextRows = { "row_hk_ocr_last", "row_hk_ocr", "row_ocr_lang", "row_ocr_txt_save",
            "row_ocr_txt_loc", "row_ocr_txt_dir", "row_ocr_txt_mode" };
        int tab, headerHits, textFolderQuery;
        bool miniTarget;
        string textFolderLabel;
        string[] VisibleKeys
        {
            get { return tab == 0 ? CaptureRows : tab == 1 ? ButtonRows :
                main.OcrTxtLoc == 2 ? CustomTextRows : TextRows; }
        }
        int Rows
        {
            get { return tab == 0 ? CaptureRows.Length : tab == 1 ? ButtonRows.Length - (miniTarget ? 1 : 0) :
                main.OcrTxtSave ? VisibleKeys.Length : 4; }
        }
        int HeaderHeight { get { return S(44) + S(36); } }
        int RowTop(int index)
        {
            return S(36) * index + (tab == 1 && index > 1 ? S(66) - S(36) : 0);
        }

        bool autostartOn;

        sealed class HitItem
        {
            public Rectangle Rect;
            public Action Act;
            public int Chip; // 0 또는 1이면 단축키 칸, 아니면 -1
            public HitItem(Rectangle rect, Action act, int chip) { Rect = rect; Act = act; Chip = chip; }
        }

        readonly MainForm main;
        string folderLabel;
        readonly List<HitItem> hits = new List<HitItem>();
        readonly Timer noteTimer = new Timer();
        readonly VScrollBar rowScroll = new VScrollBar();
        ContextMenu langMenu;
        float s = 1f;
        bool dark;
        Font fTitle, fBody;
        Palette pal = Palette.Get(false);
        int recording = -1;   // 단축키를 새로 받는 중인 줄 (-1이면 아님)
        int focusRow = -1;    // 키보드 초점이 있는 줄 (-1이면 마우스 모드)
        int hotIndex = -1;
        bool hoverOn;
        Point hoverPt;
        string note;
        Point downPt;
        bool down, positioning;

        public SettingsForm(MainForm main)
        {
            this.main = main;
            autostartOn = Autostart.Get();
            folderLabel = main.LastKnownSaveFolderShort ?? L.T("app");
            textFolderLabel = L.T("ocr_txt_loc_custom");
            Text = L.T("settings_title");
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            KeyPreview = true;
            Icon = main.Icon;
            rowScroll.Visible = false;
            rowScroll.TabStop = false;
            rowScroll.ValueChanged += delegate { hotIndex = -1; hoverOn = false; Refresh(); };
            Controls.Add(rowScroll);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            noteTimer.Interval = 2600;
            noteTimer.Tick += delegate
            {
                noteTimer.Stop();
                note = null;
                if (!IsDisposed && IsHandleCreated) Invalidate();
            };
            SetScale(1f, Palette.SystemIsDark());
        }

        int S(float v) { return (int)Math.Round(v * s); }

        // 언어가 바뀌면 MainForm.SetLanguage가 부른다: 글꼴과 글자, 창 폭을 새로 맞춘다.
        internal void ApplyLanguage()
        {
            if (IsDisposed) return;
            RefreshFolderLabel();
            RefreshTextFolderLabel();
            Text = L.T("settings_title");
            SetScale(s, dark);
            if (IsHandleCreated) UpdateWindowSize();
            Invalidate();
        }

        int folderQuery;
        internal void RefreshFolderLabel()
        {
            if (!IsHandleCreated || IsDisposed || Disposing) return;
            int query = ++folderQuery;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string label = main.SaveFolderShort;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (query != folderQuery || IsDisposed || Disposing || !IsHandleCreated) return;
                        main.LastKnownSaveFolderShort = folderLabel = label;
                        UpdateWindowSize();
                        Invalidate();
                    });
                }
                catch (InvalidOperationException) { }
            });
        }

        void SetScale(float scale, bool isDark)
        {
            s = scale > 0 ? scale : 1f;
            dark = isDark;
            pal = Palette.Get(dark);
            BackColor = pal.Bg;
            if (fTitle != null) { fTitle.Dispose(); fBody.Dispose(); }
            fTitle = new Font(L.FontName, 13f * s, FontStyle.Bold, GraphicsUnit.Pixel);
            fBody = new Font(L.FontName, 13f * s, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        float WindowScale()
        {
            try
            {
                uint dpi = Native.GetDpiForWindow(Handle);
                if (dpi > 0) return dpi / 96f;
            }
            catch { }
            using (Graphics g = CreateGraphics()) return g.DpiX / 96f;
        }

        void ApplyTheme()
        {
            bool d = Palette.SystemIsDark();
            SetScale(s, d);
            try
            {
                int v = d ? 1 : 0, round = 2;
                Native.DwmSetWindowAttribute(Handle, 20, ref v, 4);
                Native.DwmSetWindowAttribute(Handle, 33, ref round, 4);
            }
            catch { }
            Invalidate();
        }

        int TextW(Graphics g, string text)
        {
            return g != null
                ? TextRenderer.MeasureText(g, text, fBody, Size.Empty, Measure).Width
                : TextRenderer.MeasureText(text, fBody, Size.Empty, Measure).Width;
        }

        int SegWidth(Graphics g, string[] opts)
        {
            int total = S(4);
            for (int i = 0; i < opts.Length; i++)
                total += TextW(g, opts[i]) + S(22);
            return total;
        }

        static string LangValueText()
        {
            return string.IsNullOrEmpty(L.Setting) ? L.T("lang_system") : L.Names[L.Index];
        }

        // 모든 줄의 "라벨 + 간격 + 오른쪽 컨트롤" 폭을 재서 창 크기를 정한다 (최소 S(320))
        Size CalcSize(Graphics g)
        {
            int w = S(320);
            int pad = S(32) + S(16);
            int chip0 = Math.Max(TextW(g, main.HotkeyText(0)), TextW(g, L.T("hk_clear_hint"))) + S(20);
            int chip1 = Math.Max(TextW(g, main.HotkeyText(1)), TextW(g, L.T("hk_clear_hint"))) + S(20);
            int chip2 = Math.Max(TextW(g, main.HotkeyText(2)), TextW(g, L.T("hk_clear_hint"))) + S(20);
            int chip3 = Math.Max(TextW(g, main.HotkeyText(3)), TextW(g, L.T("hk_clear_hint"))) + S(20);
            w = Math.Max(w, pad + TextW(g, L.T("row_hk_ocr_last")) + chip2);
            w = Math.Max(w, pad + TextW(g, L.T("row_hk_ocr")) + chip3);
            w = Math.Max(w, pad + TextW(g, L.T("row_ocr_lang")) + S(180) + S(18));
            int folderW = Math.Min(TextW(g, folderLabel), S(170)) + S(18);
            int fmtW = SegWidth(g, new string[] { "PNG", "JPG" });
            int swW = S(32);
            int shapeW = SegWidth(g, new string[] { L.T("shape_v_short"), L.T("shape_h_short") });
            int hideW = SegWidth(g, new string[] { L.T("hide_none_short"), L.T("hide_drawer_short"), L.T("hide_tray_short") });
            int langW = TextW(g, LangValueText()) + S(18);

            w = Math.Max(w, pad + TextW(g, L.T("row_hk_area")) + chip0);
            w = Math.Max(w, pad + TextW(g, L.T("row_hk_full")) + chip1);
            w = Math.Max(w, pad + TextW(g, L.T("row_folder")) + folderW);
            w = Math.Max(w, pad + TextW(g, L.T("row_format")) + fmtW);
            w = Math.Max(w, pad + TextW(g, L.T("row_copy")) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("row_clip_remote_fit")) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("row_hk_yield")) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("row_drawer_click")) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("mini_shape")) + shapeW);
            w = Math.Max(w, pad + TextW(g, L.T("hide_mode")) + hideW);
            w = Math.Max(w, pad + TextW(g, L.T("always_top")) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("row_autostart")) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("row_lang")) + langW);
            foreach (string key in new string[] { "row_ocr_txt_loc", "row_ocr_txt_mode" })
                w = Math.Max(w, pad + TextW(g, L.T(key)) + SegWidth(g, Options(key)));
            foreach (string key in ButtonRows)
                w = Math.Max(w, pad + TextW(g, L.T(key)) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("row_ocr_txt_save")) + swW);
            w = Math.Max(w, pad + TextW(g, L.T("row_ocr_txt_dir")) + S(130));
            int tabWidth = 0;
            foreach (string key in Tabs) tabWidth = Math.Max(tabWidth, TextW(g, L.T(key)));
            w = Math.Max(w, S(32) + 3 * (tabWidth + S(12)));
            return new Size(w, HeaderHeight + RowTop(Rows) + S(8));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScroll();
        }

        void UpdateScroll()
        {
            if (rowScroll == null || rowScroll.IsDisposed) return;
            int head = HeaderHeight;
            int available = Math.Max(1, ClientSize.Height - head);
            int content = RowTop(Rows) + S(8);
            int scrollWidth = S(17);
            rowScroll.Bounds = new Rectangle(ClientSize.Width - scrollWidth, head, scrollWidth, available);
            rowScroll.Maximum = Math.Max(0, content - 1);
            rowScroll.LargeChange = available;
            rowScroll.SmallChange = S(36);
            rowScroll.Value = Math.Min(rowScroll.Value, Math.Max(0, content - available));
            rowScroll.Visible = available < content;
            EnsureFocusVisible();
        }

        void EnsureFocusVisible()
        {
            if (focusRow < 0 || !rowScroll.Visible) return;
            int top = RowTop(focusRow);
            int bottom = RowTop(focusRow + 1);
            if (top < rowScroll.Value) rowScroll.Value = top;
            else if (bottom > rowScroll.Value + rowScroll.LargeChange)
                rowScroll.Value = Math.Min(top, bottom - rowScroll.LargeChange);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!rowScroll.Visible) return;
            int max = rowScroll.Maximum - rowScroll.LargeChange + 1;
            rowScroll.Value = Math.Max(0, Math.Min(max, rowScroll.Value - e.Delta * S(40) / 120));
        }

        Size SizeForWorkArea(Rectangle wa)
        {
            Size sz = CalcSize(null);
            if (HeaderHeight + CaptureRows.Length * S(36) + S(8) > wa.Height) sz.Width += S(17);
            return new Size(Math.Min(sz.Width, wa.Width), Math.Min(sz.Height, wa.Height));
        }

        void PositionWindow()
        {
            Rectangle wa;
            Point location;
            if (main.Visible)
            {
                Rectangle m = main.OpenBounds;
                wa = Screen.FromRectangle(m).WorkingArea;
                Size sz = SizeForWorkArea(wa);
                int y = m.Top - sz.Height - S(8);
                if (y < wa.Top) y = m.Bottom + S(8);
                location = new Point(m.Right - sz.Width, y);
                Bounds = MainForm.Clamp(new Rectangle(location, sz), wa);
            }
            else
            {
                // 트레이 방식으로 숨어 있을 때는 마우스가 있는 모니터의 오른쪽 아래에 띄운다
                wa = Screen.FromPoint(Cursor.Position).WorkingArea;
                Size sz = SizeForWorkArea(wa);
                location = new Point(wa.Right - sz.Width - S(16), wa.Bottom - sz.Height - S(16));
                Bounds = MainForm.Clamp(new Rectangle(location, sz), wa);
            }
        }

        void UpdateWindowSize()
        {
            Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
            Bounds = MainForm.Clamp(new Rectangle(Location, SizeForWorkArea(wa)), wa);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style &= ~0x00C00000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTheme();
            SetScale(WindowScale(), dark);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RefreshFolderLabel();
            RefreshTextFolderLabel();
            positioning = true;
            try
            {
                PositionWindow();
                float ns = WindowScale();
                if (Math.Abs(ns - s) > 0.001f)
                {
                    SetScale(ns, dark);
                    PositionWindow();
                }
            }
            finally { positioning = false; }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0083) { m.Result = IntPtr.Zero; return; }      // 제목 표시줄 없이 직접 그린다
            if (m.Msg == 0x0084) { m.Result = (IntPtr)1; return; }        // 크기 조절 없음
            if (m.Msg == 0x02E0) // WM_DPICHANGED
            {
                float ns = ((int)(m.WParam.ToInt64() & 0xFFFF)) / 96f;
                SetScale(ns, dark);
                if (!positioning)
                {
                    Native.RECT rc = (Native.RECT)Marshal.PtrToStructure(m.LParam, typeof(Native.RECT));
                    Rectangle wa = Screen.FromRectangle(Rectangle.FromLTRB(rc.Left, rc.Top, rc.Right, rc.Bottom)).WorkingArea;
                    Bounds = MainForm.Clamp(new Rectangle(new Point(rc.Left, rc.Top), SizeForWorkArea(wa)), wa);
                }
                UpdateScroll();
                Invalidate();
                return;
            }
            if (m.Msg == 0x001A) // WM_SETTINGCHANGE — 밝은/어두운 테마 따라가기
            {
                base.WndProc(ref m);
                ApplyTheme();
                if (!positioning && m.WParam.ToInt64() == 0x002F) UpdateWindowSize();
                return;
            }
            if (m.Msg == 0x007E && !positioning) // WM_DISPLAYCHANGE
            {
                base.WndProc(ref m);
                UpdateWindowSize();
                return;
            }
            base.WndProc(ref m);
        }

        internal void Note(string text)
        {
            note = text;
            noteTimer.Stop();
            noteTimer.Start();
            Invalidate();
        }

        void ToggleAutostart()
        {
            if (!Autostart.Set(!autostartOn)) Note(L.T("autostart_failed"));
            autostartOn = Autostart.Get();
            Invalidate();
        }

        void StartRecording(int index)
        {
            if (recording == index) { EndRecording(); return; }
            bool failed = recording < 0 && main.HotkeyAssigned(index) && !main.HotkeyOk(index);
            EndRecording();
            if (failed) Note(L.T("hotkey_failed"));
            recording = index;
            main.SuspendHotkey(index); // 받는 동안에는 지금 단축키가 캡처를 시작하지 않게
            Invalidate();
        }

        void EndRecording()
        {
            if (recording < 0) return;
            int index = recording;
            recording = -1;
            main.ResumeHotkey(index);
            if (!IsDisposed) Invalidate();
        }

        void FinishHotkey(Keys k, uint mods)
        {
            if (Native.GetAsyncKeyState(0x5B) < 0 || Native.GetAsyncKeyState(0x5C) < 0) return;
            bool clear = mods == 0 && (k == Keys.Delete || k == Keys.Back);
            if (clear) k = Keys.None;
            bool fkey = (k >= Keys.F1 && k <= Keys.F24) || k == Keys.PrintScreen;
            if (mods == 0 && !fkey && !clear) { Note(L.T("need_modifier")); return; }
            int row = recording;
            recording = -1;
            if (!main.SetHotkey(row, mods, k)) Note(L.T("key_in_use"));
            main.Invalidate();
            if (!IsDisposed) { UpdateWindowSize(); Invalidate(); }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            EndRecording();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            noteTimer.Stop();
            EndRecording();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                EndRecording();
                noteTimer.Stop();
                noteTimer.Dispose();
                if (fTitle != null) { fTitle.Dispose(); fTitle = null; }
                if (fBody != null) { fBody.Dispose(); fBody = null; }
                if (langMenu != null) { langMenu.Dispose(); langMenu = null; }
            }
            base.Dispose(disposing);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Tab) || keyData == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                SelectTab((tab + ((keyData & Keys.Shift) == 0 ? 1 : 2)) % Tabs.Length);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (recording >= 0) return false;
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Tab || k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right ||
                k == Keys.Enter || k == Keys.Space || k == Keys.Escape)
                return false;
            return base.ProcessDialogKey(keyData);
        }

        void SelectTab(int next)
        {
            if (tab == next) return;
            EndRecording();
            tab = next;
            focusRow = -1;
            rowScroll.Value = 0;
            if (tab == 2)
            {
                main.ProbeOcrAsync();
                RefreshTextFolderLabel();
            }
            RefreshRows();
            if (IsHandleCreated)
            {
                AccessibilityNotifyClients(AccessibleEvents.Selection, tab);
                if (ContainsFocus) AccessibilityNotifyClients(AccessibleEvents.Focus, tab);
            }
        }

        void RefreshRows()
        {
            focusRow = Math.Min(focusRow, Rows - 1);
            hits.Clear();
            hotIndex = -1;
            hoverOn = false;
            if (IsHandleCreated)
            {
                UpdateWindowSize();
                UpdateScroll();
                AccessibilityNotifyClients(AccessibleEvents.Reorder, -1);
            }
            Invalidate();
        }

        static int ShortcutSlot(string key)
        {
            return key == "row_hk_area" ? 0 : key == "row_hk_full" ? 1 :
                key == "row_hk_ocr_last" ? 2 : key == "row_hk_ocr" ? 3 : -1;
        }

        void OnFocusMoved()
        {
            EnsureFocusVisible();
            if (focusRow >= 0) AccessibilityNotifyClients(AccessibleEvents.Focus, Tabs.Length + focusRow);
            int slot = focusRow < 0 ? -1 : ShortcutSlot(VisibleKeys[focusRow]);
            if (recording < 0 && slot >= 0 && main.HotkeyAssigned(slot) && !main.HotkeyOk(slot))
                Note(L.T("hotkey_failed"));
            Invalidate();
        }

        Rectangle RowRect(int index)
        {
            return new Rectangle(S(16), HeaderHeight + RowTop(index) - rowScroll.Value,
                ClientSize.Width - S(32) - (rowScroll.Visible ? rowScroll.Width : 0), RowTop(index + 1) - RowTop(index));
        }

        static string[] Options(string key)
        {
            switch (key)
            {
                case "row_format": return new string[] { "PNG", "JPG" };
                case "mini_shape": return new string[] { L.T("shape_v_short"), L.T("shape_h_short") };
                case "hide_mode": return new string[] { L.T("hide_none_short"), L.T("hide_drawer_short"), L.T("hide_tray_short") };
                case "btn_target_main": return new string[] { L.T("btn_target_main"), L.T("btn_target_mini") };
                case "row_ocr_txt_loc": return new string[] { L.T("ocr_txt_loc_same"), L.T("ocr_txt_loc_sub"), L.T("ocr_txt_loc_custom") };
                case "row_ocr_txt_mode": return new string[] { L.T("ocr_txt_mode_per"), L.T("ocr_txt_mode_daily") };
                default: return null;
            }
        }

        int Choice(string key)
        {
            switch (key)
            {
                case "row_format": return main.Format;
                case "mini_shape": return main.MiniVertical ? 0 : 1;
                case "hide_mode": return main.HideMode;
                case "btn_target_main": return miniTarget ? 1 : 0;
                case "row_ocr_txt_loc": return main.OcrTxtLoc;
                default: return main.OcrTxtAppend ? 1 : 0;
            }
        }

        void SetChoice(string key, int value)
        {
            if (Choice(key) == value) return;
            switch (key)
            {
                case "row_format": main.Format = value; break;
                case "mini_shape": main.SetMiniVertical(value == 0); break;
                case "hide_mode": main.SetHideMode(value); break;
                case "btn_target_main": miniTarget = value == 1; break;
                case "row_ocr_txt_loc": main.OcrTxtLoc = value; main.SaveSettings(); RefreshTextFolderLabel(); break;
                case "row_ocr_txt_mode": main.OcrTxtAppend = value == 1; main.SaveSettings(); break;
            }
            RefreshRows();
        }

        static Hit ButtonFor(string key)
        {
            switch (key)
            {
                case "btn_ocr": return Hit.Ocr;
                case "btn_screen": return Hit.Screen;
                case "btn_folder": return Hit.Folder;
                case "btn_recopy": return Hit.Recopy;
                default: return Hit.Capture;
            }
        }

        bool SwitchValue(string key)
        {
            switch (key)
            {
                case "row_copy": return main.CopyOn;
                case "row_clip_remote_fit": return main.ClipRemoteFit;
                case "row_hk_yield": return main.YieldRemote;
                case "row_drawer_click": return main.DrawerClick;
                case "always_top": return main.HideMode == 1 || main.TopMost;
                case "row_autostart": return autostartOn;
                case "row_ocr_txt_save": return main.OcrTxtSave;
                default: return main.ButtonEnabled(miniTarget, ButtonFor(key));
            }
        }

        void ActivateRow(int row)
        {
            if (row < 0 || row >= Rows) return;
            string key = VisibleKeys[row];
            int slot = ShortcutSlot(key);
            if (slot >= 0) { StartRecording(slot); return; }
            string[] options = Options(key);
            if (options != null) { SetChoice(key, (Choice(key) + 1) % options.Length); return; }
            switch (key)
            {
                case "row_folder": PickFolder(); break;
                case "row_ocr_txt_dir": PickTextFolder(); break;
                case "row_copy": main.CopyOn = !main.CopyOn; break;
                case "row_hk_yield":
                    if (main.SetYieldRemote(!main.YieldRemote)) main.SaveSettings();
                    else Note(L.T("hk_yield_failed"));
                    break;
                case "row_drawer_click": main.DrawerClick = !main.DrawerClick; main.SaveSettings(); break;
                case "row_clip_remote_fit": main.ClipRemoteFit = !main.ClipRemoteFit; main.SaveSettings(); break;
                case "always_top":
                    if (main.HideMode == 1) Note(L.T("top_locked_drawer"));
                    else { main.TopMost = !main.TopMost; main.SaveSettings(); }
                    break;
                case "row_autostart": ToggleAutostart(); break;
                case "row_lang": ShowLangMenu(RowRect(row)); break;
                case "row_ocr_lang": ShowOcrMenu(RowRect(row)); break;
                case "row_ocr_txt_save": main.OcrTxtSave = !main.OcrTxtSave; main.SaveSettings(); RefreshRows(); break;
                case "btn_capture_fixed": case "btn_preview_label": return;
                default: main.ToggleButton(miniTarget, ButtonFor(key)); break;
            }
            main.Invalidate();
            Invalidate();
        }

        void StepRow(int row, int delta)
        {
            string key = VisibleKeys[row];
            string[] options = Options(key);
            if (options != null) SetChoice(key, Math.Max(0, Math.Min(options.Length - 1, Choice(key) + delta)));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Keys k = e.KeyCode;
            if (k == Keys.Tab && e.Control && !e.Alt)
            {
                SelectTab((tab + (e.Shift ? 2 : 1)) % 3);
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            if (recording >= 0)
            {
                e.Handled = e.SuppressKeyPress = true;
                if (k == Keys.Escape) { EndRecording(); return; }
                if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu ||
                    (k >= Keys.LShiftKey && k <= Keys.RMenu) || k == Keys.LWin || k == Keys.RWin) return;
                uint mods = (e.Control ? 2u : 0u) | (e.Shift ? 4u : 0u) | (e.Alt ? 1u : 0u);
                FinishHotkey(k, mods);
                return;
            }
            if (e.Modifiers != Keys.None && !(k == Keys.Tab && e.Modifiers == Keys.Shift)) return;
            if (k == Keys.Escape) { e.SuppressKeyPress = true; Close(); return; }
            if (k == Keys.Tab || k == Keys.Down || k == Keys.Up)
            {
                bool back = k == Keys.Up || (k == Keys.Tab && e.Shift);
                if (focusRow < 0) focusRow = back ? Rows - 1 : 0;
                else focusRow = (focusRow + (back ? Rows - 1 : 1)) % Rows;
                e.Handled = e.SuppressKeyPress = true;
                OnFocusMoved();
                return;
            }
            if (k == Keys.Home) { focusRow = 0; e.Handled = true; OnFocusMoved(); return; }
            if (k == Keys.End) { focusRow = Rows - 1; e.Handled = true; OnFocusMoved(); return; }
            if (focusRow >= 0 && (k == Keys.Enter || k == Keys.Space))
            {
                EnsureFocusVisible();
                e.Handled = e.SuppressKeyPress = true;
                ActivateRow(focusRow);
                return;
            }
            if (focusRow >= 0 && (k == Keys.Left || k == Keys.Right))
            {
                EnsureFocusVisible();
                e.Handled = true;
                StepRow(focusRow, k == Keys.Right ? 1 : -1);
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            // WinForms는 PrintScreen에 대해 KeyDown 대신 KeyUp만 올린다
            if (recording < 0 || e.KeyCode != Keys.PrintScreen) return;
            e.Handled = true;
            uint mods = (e.Control ? 2u : 0u) | (e.Shift ? 4u : 0u) | (e.Alt ? 1u : 0u);
            FinishHotkey(Keys.PrintScreen, mods);
        }

        int FindHitIndex(Point pt)
        {
            for (int i = 0; i < hits.Count; i++)
            {
                if (i >= headerHits && pt.Y < HeaderHeight) break;
                if (hits[i].Rect.Contains(pt)) return i;
            }
            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (focusRow >= 0) { focusRow = -1; Invalidate(); }
            down = true;
            downPt = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (down && e.Button == MouseButtons.Left)
            {
                if (Math.Abs(e.X - downPt.X) <= S(4) && Math.Abs(e.Y - downPt.Y) <= S(4)) return;
                down = false;
                hotIndex = -1;
                hoverOn = false;
                Invalidate();
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
                return;
            }
            int hi = FindHitIndex(e.Location);
            hoverOn = hi >= 0;
            hoverPt = e.Location;
            if (hi != hotIndex) { hotIndex = hi; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hotIndex != -1 || hoverOn) { hotIndex = -1; hoverOn = false; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!down || e.Button != MouseButtons.Left) return;
            down = false;
            int wasRec = recording;
            int hi = FindHitIndex(e.Location);
            HitItem hit = hi >= 0 ? hits[hi] : null;
            if (wasRec >= 0 && (hit == null || hit.Chip != wasRec)) EndRecording();
            if (hit != null && hit.Rect.Contains(downPt)) hit.Act();
            main.Invalidate();
            if (!IsDisposed) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintTo(e.Graphics, ClientSize.Width, ClientSize.Height);
        }

        bool IsHot(Rectangle r) { return hoverOn && r.Contains(hoverPt); }

        internal void PaintTo(Graphics g, int W, int H)
        {
            hits.Clear();
            g.Clear(pal.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int head = S(44), ib = S(28);
            Rectangle close = new Rectangle(W - S(10) - ib, S(8), ib, ib);
            if (IsHot(close)) Draw.FillRound(g, close, S(6), pal.Hover);
            Draw.Cross(g, new RectangleF(close.X + (ib - 16f * s) / 2, close.Y + (ib - 16f * s) / 2, 16f * s, 16f * s), pal.Ink);
            hits.Add(new HitItem(close, delegate { Close(); }, -1));
            TextRenderer.DrawText(g, note ?? L.T("settings"), note != null ? fBody : fTitle,
                new Rectangle(S(16), 0, close.X - S(22), head), pal.Ink, Left);

            DrawSegments(g, TabBar(W),
                new string[] { L.T(Tabs[0]), L.T(Tabs[1]), L.T(Tabs[2]) }, tab, SelectTab);
            headerHits = hits.Count;
            head = HeaderHeight;
            GraphicsState body = g.Save();
            if (rowScroll.Visible) W -= rowScroll.Width;
            g.IntersectClip(new Rectangle(0, head, W, Math.Max(0, H - head)));
            head -= rowScroll.Value;
            for (int i = 0; i < Rows; i++)
            {
                int row = i;
                string key = VisibleKeys[row];
                string label = L.T(key);
                Rectangle r = RowFrame(g, W, head, row);
                Action activate = delegate { ActivateRow(row); };
                int slot = ShortcutSlot(key);
                string[] options = Options(key);
                if (slot >= 0) Chip(g, r, label, slot);
                else if (key == "btn_target_main")
                    DrawSegments(g, Rectangle.Inflate(r, 0, -S(4)), options, Choice(key), delegate(int v) { SetChoice(key, v); });
                else if (options != null) Seg(g, r, label, options, Choice(key), delegate(int v) { SetChoice(key, v); });
                else if (key == "btn_preview_label") DrawBarPreview(g, r);
                else if (key == "row_folder" || key == "row_lang" || key == "row_ocr_txt_dir" || key == "row_ocr_lang")
                {
                    bool enabled = key != "row_ocr_lang" || main.Capabilities == null ||
                        main.Capabilities.Status == OcrStatus.Ok || main.Capabilities.Status == OcrStatus.NoLanguage;
                    Link(g, r, label, RowValue(row), activate, enabled);
                }
                else Switch(g, r, label, SwitchValue(key), key == "btn_capture_fixed" ||
                    (key == "always_top" && main.HideMode == 1), activate);
            }
            g.Restore(body);
        }

        Rectangle TabBar(int width)
        {
            return new Rectangle(S(16), S(44), width - S(32), S(30));
        }

        Rectangle SegmentBounds(Rectangle area, int count, int index)
        {
            Rectangle inner = Rectangle.Inflate(area, -S(2), -S(2));
            int left = inner.Left + inner.Width * index / count;
            int right = inner.Left + inner.Width * (index + 1) / count;
            return Rectangle.FromLTRB(left, inner.Top, right, inner.Bottom);
        }

        void DrawSegments(Graphics g, Rectangle area, string[] labels, int selected, Action<int> select)
        {
            Draw.FillRound(g, area, S(7), pal.Surface);
            for (int i = 0; i < labels.Length; i++)
            {
                Rectangle part = SegmentBounds(area, labels.Length, i);
                bool on = selected == i;
                if (on || IsHot(part)) Draw.FillRound(g, part, S(5), on ? pal.Ink : pal.Hover);
                TextRenderer.DrawText(g, labels[i], fBody, part, on ? pal.Bg : pal.Ink, Center);
                int index = i;
                hits.Add(new HitItem(part, delegate { select(index); }, -1));
            }
        }

        void DrawBarPreview(Graphics g, Rectangle row)
        {
            Rectangle card = Rectangle.Inflate(row, 0, -S(2));
            Draw.FillRound(g, card, S(7), pal.Surface);
            TextRenderer.DrawText(g, L.T("btn_preview_label"), fBody,
                new Rectangle(card.X + S(10), card.Y, card.Width - S(20), S(24)), pal.Muted, Left);
            int h = S(28);
            Rectangle bar = new Rectangle(card.X + S(10), card.Y + S(26), card.Width - S(20), h);
            if (miniTarget) bar.Width = Math.Min(bar.Width, S(68) + S(28) * (2 +
                (main.ButtonEnabled(true, Hit.Ocr) ? 1 : 0) + (main.ButtonEnabled(true, Hit.Screen) ? 1 : 0) +
                (main.ButtonEnabled(true, Hit.Folder) ? 1 : 0)));
            int right = bar.Right;
            if (miniTarget)
            {
                right -= h;
                Draw.Expand(g, new RectangleF(right + S(7), bar.Y + S(7), S(14), S(14)), pal.Muted);
            }
            foreach (Hit hit in new Hit[] { Hit.Folder, Hit.Screen, Hit.Recopy, Hit.Ocr })
            {
                if (!main.ButtonEnabled(miniTarget, hit)) continue;
                right -= h;
                Draw.ActionIcon(g, hit, new RectangleF(right + S(7), bar.Y + S(7), S(14), S(14)), pal.Ink);
            }
            Rectangle capture = new Rectangle(bar.X, bar.Y, Math.Max(S(18), right - bar.X - S(2)), h);
            Draw.FillRound(g, capture, S(6), pal.Ink);
            Draw.Viewfinder(g, new RectangleF(capture.X + (capture.Width - S(16)) / 2,
                capture.Y + (h - S(16)) / 2, S(16), S(16)), pal.Bg);
        }

        Rectangle RowFrame(Graphics g, int W, int head, int index)
        {
            Rectangle r = new Rectangle(S(16), head + RowTop(index), W - S(32), RowTop(index + 1) - RowTop(index));
            g.SmoothingMode = SmoothingMode.None;
            using (Pen pen = new Pen(pal.Line)) g.DrawLine(pen, r.X, r.Y, r.Right - 1, r.Y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (focusRow == index)
            {
                Rectangle f = Rectangle.Inflate(r, S(6), -S(3));
                Draw.FillRound(g, f, S(6), pal.Hover);
                using (GraphicsPath gp = Draw.Round(f, S(6)))
                using (Pen p = new Pen(Palette.Blend(pal.Line, pal.Ink, 0.35f)))
                    g.DrawPath(p, gp);
            }
            return r;
        }

        void DrawLabel(Graphics g, Rectangle row, string label, int maxRight, Color color)
        {
            int w = Math.Max(0, maxRight - row.X);
            if (w > 0)
                TextRenderer.DrawText(g, label, fBody, new Rectangle(row.X, row.Y, w, row.Height), color, Left);
        }

        void Chip(Graphics g, Rectangle row, string label, int index)
        {
            bool rec = recording == index;
            bool failed = recording < 0 && main.HotkeyAssigned(index) && !main.HotkeyOk(index);
            string text = rec ? L.T("hk_clear_hint") : main.HotkeyText(index);
            int w = TextW(g, text) + S(20), h = S(26);
            Rectangle c = new Rectangle(row.Right - w, row.Y + (row.Height - h) / 2, w, h);
            DrawLabel(g, row, label, c.X - S(12), pal.Ink);
            Color bg = rec ? pal.Ink : (IsHot(c) ? pal.Hover : pal.Surface);
            Draw.FillRound(g, c, S(6), bg);
            if (failed)
            {
                using (GraphicsPath gp = Draw.Round(new RectangleF(c.X + 0.5f, c.Y + 0.5f, c.Width - 1f, c.Height - 1f), S(6)))
                using (Pen p = new Pen(Palette.Blend(pal.Line, pal.Muted, 0.45f)))
                    g.DrawPath(p, gp);
            }
            TextRenderer.DrawText(g, text, fBody, c, rec ? pal.Bg : (failed ? pal.Muted : pal.Ink), Center);
            hits.Add(new HitItem(c, delegate { StartRecording(index); }, index));
        }

        void Link(Graphics g, Rectangle row, string label, string text, Action act, bool interactive = true)
        {
            Rectangle hit = Rectangle.Inflate(row, S(6), -S(3));
            if (interactive && IsHot(hit)) Draw.FillRound(g, hit, S(6), pal.Hover);
            float ic = 14f * s;
            int icW = interactive ? (int)Math.Ceiling(ic) : 0;
            int gap = S(12);
            int avail = Math.Max(0, row.Width - icW - S(4) - gap);
            int lw = TextW(g, label), vw = TextW(g, text);
            int labelW = lw + vw <= avail ? lw : Math.Min(lw, avail / 2);
            int valW = Math.Max(0, avail - labelW);
            DrawLabel(g, row, label, row.X + labelW, pal.Ink);
            if (interactive) Draw.Chevron(g, new RectangleF(row.Right - ic, row.Y + (row.Height - ic) / 2f, ic, ic), pal.Muted);
            Rectangle t = new Rectangle(row.X + labelW + gap, row.Y, valW, row.Height);
            TextRenderer.DrawText(g, text, fBody, t, pal.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (interactive) hits.Add(new HitItem(hit, act, -1));
        }

        void Switch(Graphics g, Rectangle row, string label, bool on, bool dimmed, Action act)
        {
            int w = S(32), h = S(18);
            Rectangle c = new Rectangle(row.Right - w, row.Y + (row.Height - h) / 2, w, h);
            Rectangle hit = Rectangle.Inflate(c, S(6), S(8));
            DrawLabel(g, row, label, c.X - S(12), dimmed ? pal.Muted : pal.Ink);
            if (!dimmed && IsHot(hit))
                Draw.FillRound(g, Rectangle.Inflate(c, S(4), S(4)), (h + S(8)) / 2f, pal.Hover);
            Color track = dimmed
                ? Palette.Blend(pal.Line, pal.Muted, 0.55f)
                : (on ? pal.Ink : Palette.Blend(pal.Line, pal.Muted, 0.35f));
            Draw.FillRound(g, c, h / 2f, track);
            int k = h - S(4);
            using (SolidBrush b = new SolidBrush(pal.Bg))
                g.FillEllipse(b, on ? c.Right - S(2) - k : c.X + S(2), c.Y + S(2), k, k);
            hits.Add(new HitItem(hit, act, -1));
        }

        void Seg(Graphics g, Rectangle row, string label, string[] opts, int sel, Action<int> set)
        {
            int h = S(26), total = S(4);
            int[] w = new int[opts.Length];
            for (int i = 0; i < opts.Length; i++)
            {
                w[i] = TextW(g, opts[i]) + S(22);
                total += w[i];
            }
            Rectangle box = new Rectangle(row.Right - total, row.Y + (row.Height - h) / 2, total, h);
            DrawLabel(g, row, label, box.X - S(12), pal.Ink);
            Draw.FillRound(g, box, S(6), pal.Surface);
            // 어두운 테마에서는 고른 칸이 바탕(pal.Surface)보다 밝아야 선택된 느낌이 난다
            Color selBg = dark ? Palette.Blend(pal.Surface, pal.Ink, 0.14f) : pal.Bg;
            int x = box.X + S(2);
            for (int i = 0; i < opts.Length; i++)
            {
                Rectangle c = new Rectangle(x, box.Y + S(2), w[i], h - S(4));
                if (i == sel) Draw.FillRound(g, c, S(4), selBg);
                else if (IsHot(c)) Draw.FillRound(g, c, S(4), pal.Hover);
                TextRenderer.DrawText(g, opts[i], fBody, c, i == sel ? pal.Ink : pal.Muted, Center);
                int v = i;
                hits.Add(new HitItem(c, delegate { set(v); }, -1));
                x += w[i];
            }
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            autostartOn = Autostart.Get();
            if (Visible && tab == 2) main.ProbeOcrAsync();
            Invalidate();
        }

        internal void RefreshOcr()
        {
            UpdateWindowSize();
            Invalidate();
        }

        string OcrLanguageText()
        {
            OcrCapabilities caps = main.Capabilities;
            if (caps == null) return L.T("ocr_lang_loading");
            if (caps.Status == OcrStatus.NoLanguage) return L.T("ocr_lang_install");
            if (caps.Status != OcrStatus.Ok) return L.T("ocr_lang_unsupported");
            if (caps.Languages.Length == 0) return L.T("ocr_lang_install");
            if (caps.Languages.Length == 1) return caps.Languages[0].DisplayName;
            foreach (OcrLanguageInfo lang in caps.Languages)
                if (string.Equals(main.OcrLanguage, lang.Tag, StringComparison.OrdinalIgnoreCase)) return lang.DisplayName;
            return AutomaticLanguageText(caps);
        }

        string AutomaticLanguageText(OcrCapabilities caps)
        {
            foreach (OcrLanguageInfo info in caps.Languages)
                if (String.Equals(info.Tag, main.AutomaticLanguageTag, StringComparison.OrdinalIgnoreCase))
                    return L.F("ocr_lang_auto_named", info.DisplayName);
            return L.T("ocr_lang_auto");
        }

        void OpenLanguageSettings()
        {
            try { using (Process opened = Process.Start("ms-settings:regionlanguage")) { } }
            catch { Note(L.T("ocr_no_lang")); }
        }

        void ShowOcrMenu(Rectangle row)
        {
            OcrCapabilities caps = main.Capabilities;
            if (caps == null) { main.ProbeOcrAsync(); return; }
            if (caps.Status == OcrStatus.NoLanguage || (caps.Status == OcrStatus.Ok && caps.Languages.Length == 0))
            {
                OpenLanguageSettings();
                return;
            }
            if (caps.Status != OcrStatus.Ok) { Note(L.T("ocr_unavailable")); return; }
            FillOcrLanguageMenu(caps);
            langMenu.Show(this, new Point(Math.Max(row.X, row.Right - S(140)), row.Bottom));
        }

        void FillOcrLanguageMenu(OcrCapabilities caps)
        {
            if (langMenu == null) langMenu = new ContextMenu();
            while (langMenu.MenuItems.Count > 0) langMenu.MenuItems[0].Dispose();
            MenuItem automatic = null;
            if (caps.Languages.Length > 1)
            {
                automatic = langMenu.MenuItems.Add(AutomaticLanguageText(caps), delegate { main.SetOcrLanguage(""); RefreshOcr(); });
                automatic.RadioCheck = automatic.Checked = true;
            }
            foreach (OcrLanguageInfo info in caps.Languages)
            {
                string tag = info.Tag;
                MenuItem item = langMenu.MenuItems.Add(info.DisplayName, delegate { main.SetOcrLanguage(tag); RefreshOcr(); });
                item.RadioCheck = true;
                item.Enabled = automatic != null;
                item.Checked = automatic == null || string.Equals(tag, main.OcrLanguage, StringComparison.OrdinalIgnoreCase);
                if (automatic != null && item.Checked) automatic.Checked = false;
            }
            langMenu.MenuItems.Add("-");
            langMenu.MenuItems.Add(L.T("ocr_lang_install"), delegate { OpenLanguageSettings(); });
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new AccessibleRows(this);
        }

        sealed class AccessibleRows : ControlAccessibleObject
        {
            readonly SettingsForm form;
            public AccessibleRows(SettingsForm owner) : base(owner) { form = owner; }
            public override int GetChildCount() { return Tabs.Length + form.Rows; }
            public override AccessibleObject GetChild(int index)
            {
                if (index < 0 || index >= GetChildCount()) return null;
                if (index < Tabs.Length) return new AccessibleTab(form, this, index);
                return new AccessibleRow(form, this, index - Tabs.Length);
            }
            public override AccessibleObject GetSelected() { return GetChild(form.tab); }
            public override AccessibleObject GetFocused()
            {
                if (form.IsDisposed || !form.IsHandleCreated || !form.ContainsFocus) return null;
                return GetChild(form.focusRow < 0 ? form.tab : Tabs.Length + form.focusRow);
            }
            public override string Name { get { return L.T(Tabs[form.tab]); } set { } }
            public override AccessibleRole Role { get { return AccessibleRole.List; } }
        }

        sealed class AccessibleTab : AccessibleObject
        {
            readonly SettingsForm form;
            readonly AccessibleObject parent;
            readonly int page;

            public AccessibleTab(SettingsForm form, AccessibleObject parent, int page)
            {
                this.form = form;
                this.parent = parent;
                this.page = page;
            }

            bool Available { get { return form.IsHandleCreated && !form.IsDisposed && !form.Disposing; } }
            public override AccessibleObject Parent { get { return parent; } }
            public override AccessibleRole Role { get { return AccessibleRole.PageTab; } }
            public override string Name { get { return L.T(Tabs[page]); } set { } }
            public override string DefaultAction { get { return Name; } }
            public override AccessibleStates State
            {
                get
                {
                    if (!Available) return AccessibleStates.Unavailable;
                    AccessibleStates state = AccessibleStates.Selectable | AccessibleStates.Focusable;
                    if (!form.Visible) state |= AccessibleStates.Offscreen;
                    if (page == form.tab)
                    {
                        state |= AccessibleStates.Selected;
                        if (form.focusRow < 0 && form.ContainsFocus) state |= AccessibleStates.Focused;
                    }
                    return state;
                }
            }
            public override Rectangle Bounds
            {
                get
                {
                    if (!Available) return Rectangle.Empty;
                    try { return form.RectangleToScreen(form.SegmentBounds(form.TabBar(form.ClientSize.Width), Tabs.Length, page)); }
                    catch (InvalidOperationException) { return Rectangle.Empty; }
                }
            }
            public override void DoDefaultAction()
            {
                if (!Available) return;
                try
                {
                    form.BeginInvoke((MethodInvoker)delegate { if (Available) form.SelectTab(page); });
                }
                catch (InvalidOperationException) { }
            }
        }

        sealed class AccessibleRow : AccessibleObject
        {
            readonly SettingsForm form;
            readonly AccessibleObject parent;
            readonly int row, page;
            readonly bool mini;
            readonly string key;
            public AccessibleRow(SettingsForm form, AccessibleObject parent, int row)
            {
                this.form = form;
                this.parent = parent;
                this.row = row;
                page = form.tab;
                mini = form.miniTarget;
                key = form.VisibleKeys[row];
            }
            public override AccessibleObject Parent { get { return parent; } }
            public override AccessibleRole Role { get { return AccessibleRole.ListItem; } }
            public override string Name { get { return L.T(key); } set { } }
            public override string Value { get { return CurrentRow ? form.RowValue(row) : ""; } set { } }
            public override string DefaultAction { get { return Name; } }
            bool CurrentRow { get { return page == form.tab && (page != 1 || mini == form.miniTarget) && row < form.Rows && form.VisibleKeys[row] == key; } }
            bool Available { get { return !form.IsDisposed && !form.Disposing && form.IsHandleCreated && CurrentRow; } }
            public override Rectangle Bounds
            {
                get
                {
                    if (!Available) return Rectangle.Empty;
                    try { return form.RectangleToScreen(form.RowRect(row)); }
                    catch (InvalidOperationException) { return Rectangle.Empty; }
                }
            }
            public override AccessibleStates State
            {
                get
                {
                    if (!Available) return AccessibleStates.Unavailable;
                    AccessibleStates state = AccessibleStates.Focusable;
                    if (form.focusRow == row && form.ContainsFocus) state |= AccessibleStates.Focused;
                    if (!form.Visible || form.RowRect(row).Bottom <= form.HeaderHeight ||
                        form.RowRect(row).Top >= form.ClientSize.Height) state |= AccessibleStates.Offscreen;
                    return state;
                }
            }
            public override void DoDefaultAction()
            {
                if (!Available) return;
                try
                {
                    form.BeginInvoke((MethodInvoker)delegate
                    {
                        if (!Available) return;
                        form.focusRow = row;
                        form.OnFocusMoved();
                        form.ActivateRow(row);
                    });
                }
                catch (InvalidOperationException) { }
            }
        }

        string RowValue(int row)
        {
            string key = VisibleKeys[row];
            int slot = ShortcutSlot(key);
            if (slot >= 0) return main.HotkeyText(slot);
            string[] options = Options(key);
            if (options != null) return options[Choice(key)];
            switch (key)
            {
                case "row_folder": return folderLabel;
                case "row_lang": return LangValueText();
                case "row_ocr_lang": return OcrLanguageText();
                case "row_ocr_txt_dir": return textFolderLabel;
                case "btn_preview_label":
                    var names = new List<string> { L.T("capture") };
                    foreach (string button in ButtonRows)
                        if (ButtonFor(button) != Hit.Capture && main.ButtonEnabled(miniTarget, ButtonFor(button))) names.Add(L.T(button));
                    return String.Join(", ", names.ToArray());
                default: return SwitchValue(key).ToString();
            }
        }

        void RefreshTextFolderLabel()
        {
            int seq = ++textFolderQuery;
            string dir = main.OcrTxtDir;
            if (String.IsNullOrEmpty(dir))
            {
                textFolderLabel = L.T("ocr_txt_loc_same");
                return;
            }
            if (!IsHandleCreated || IsDisposed || Disposing) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string label = dir;
                try
                {
                    string name = Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                    if (!String.IsNullOrEmpty(name)) label = name;
                }
                catch (ArgumentException) { }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (seq != textFolderQuery || IsDisposed || Disposing || !IsHandleCreated) return;
                        textFolderLabel = label;
                        Invalidate();
                    });
                }
                catch (InvalidOperationException) { }
            });
        }

        void PickTextFolder()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = L.T("pick_txt_folder");
                if (!String.IsNullOrEmpty(main.OcrTxtDir)) dialog.SelectedPath = main.OcrTxtDir;
                if (dialog.ShowDialog(this) != DialogResult.OK || !CaptureFolder.IsAbsolute(dialog.SelectedPath)) return;
                main.OcrTxtDir = dialog.SelectedPath;
                main.SaveSettings();
                RefreshTextFolderLabel();
            }
        }

        void ShowLangMenu(Rectangle row)
        {
            if (langMenu == null) langMenu = new ContextMenu();
            while (langMenu.MenuItems.Count > 0) langMenu.MenuItems[0].Dispose();
            MenuItem sys = new MenuItem(L.T("lang_system"), delegate { SelectLanguage(""); });
            sys.RadioCheck = true;
            sys.Checked = string.IsNullOrEmpty(L.Setting);
            langMenu.MenuItems.Add(sys);
            for (int i = 0; i < L.Codes.Length; i++)
            {
                string code = L.Codes[i];
                MenuItem it = new MenuItem(L.Names[i], delegate { SelectLanguage(code); });
                it.RadioCheck = true;
                it.Checked = L.Setting == code;
                langMenu.MenuItems.Add(it);
            }
            int mx = Math.Max(row.X, row.Right - S(120));
            langMenu.Show(this, new Point(mx, row.Bottom));
        }

        void SelectLanguage(string code)
        {
            main.SetLanguage(code);
        }

        void PickFolder()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = L.T("pick_folder");
                d.ShowNewFolderButton = true;
                try { d.SelectedPath = main.SaveFolder; } catch { }
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    main.SetSaveFolder(d.SelectedPath);
                    if (!IsDisposed) { UpdateWindowSize(); Invalidate(); }
                }
            }
        }

#if DEBUG
        internal Bitmap DebugRender(bool dark, float scale, int rec, int page = 0)
        {
            tab = page;
            SetScale(scale, dark);
            recording = rec;
            Size sz = CalcSize(null);
            Bitmap b = new Bitmap(sz.Width, sz.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(b)) PaintTo(g, b.Width, b.Height);
            return b;
        }
#endif
    }

    static class Screens
    {
        public static Bitmap Grab(Rectangle vs)
        {
            Bitmap shot = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppRgb);
            try
            {
                using (Graphics g = Graphics.FromImage(shot))
                    g.CopyFromScreen(vs.Location, Point.Empty, vs.Size);
                return shot;
            }
            catch
            {
                shot.Dispose();
                throw;
            }
        }

        public static Bitmap Thumb(Bitmap src, int max)
        {
            float k = Math.Min(1f, (float)max / Math.Max(src.Width, src.Height));
            int w = Math.Max(1, (int)Math.Round(src.Width * k)), h = Math.Max(1, (int)Math.Round(src.Height * k));
            Bitmap t = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            try
            {
                using (Graphics g = Graphics.FromImage(t))
                using (ImageAttributes a = new ImageAttributes())
                {
                    a.SetWrapMode(WrapMode.TileFlipXY);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(src, new Rectangle(0, 0, w, h), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, a);
                }
                return t;
            }
            catch { t.Dispose(); throw; }
        }

        // 화면에 보이는 창들의 영역 (위에 있는 창부터). 좌표는 가상 화면 기준.
        public static List<Rectangle> WindowRects(Rectangle vs)
        {
            List<Rectangle> list = new List<Rectangle>();
            uint me;
            using (Process current = Process.GetCurrentProcess()) me = (uint)current.Id;
            StringBuilder cls = new StringBuilder(64);
            Native.EnumProc proc = delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
                uint pid;
                Native.GetWindowThreadProcessId(h, out pid);
                if (pid == me) return true;
                int cloaked;
                if (Native.DwmGetInt(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                int ex = Native.GetWindowLong(h, -20);
                if ((ex & 0x20) != 0 && (ex & 0x80000) != 0) return true; // 클릭이 통과하는 투명 창
                if ((ex & 0x80000) != 0)
                {
                    uint key, flags;
                    byte alpha;
                    if (Native.GetLayeredWindowAttributes(h, out key, out alpha, out flags) && (flags & 2) != 0 && alpha == 0)
                        return true; // 완전히 투명한 레이어드 창
                }
                cls.Length = 0;
                Native.GetClassName(h, cls, cls.Capacity);
                string c = cls.ToString();
                if (c == "Progman" || c == "WorkerW") return true; // 바탕 화면
                Native.RECT r;
                if (Native.DwmGetRect(h, 9, out r, 16) != 0 && !Native.GetWindowRect(h, out r)) return true;
                Rectangle rc = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                rc.Intersect(vs);
                if (rc.Width < 8 || rc.Height < 8) return true;
                rc.Offset(-vs.X, -vs.Y);
                list.Add(rc);
                return true;
            };
            Native.EnumWindows(proc, IntPtr.Zero);
            GC.KeepAlive(proc);
            return list;
        }
    }

    // 멈춘 화면 위에서 영역을 고르는 전체 화면 창
    sealed class Overlay : Form
    {
        readonly Bitmap shot;
        IntPtr shotDC, shotBmp, shotOld, blackDC, blackBmp, blackOld; // 화면에 빠르게 옮겨 그리기 위한 GDI 사본
        readonly Rectangle vs;
        readonly List<Rectangle> wins;
        readonly Point initCursor;
        bool dragging, moved, locked;
        Rectangle lockedRect;
        int dragThreshold;
        Point start, cur;
        Rectangle hover, lastDirty, lastPill, feedbackScreen;
        float s = 1f;
        Font font;

        public Rectangle Selection { get; private set; }
        public bool TextMode { get; private set; }
        bool textKeyDown, spaceKeyDown;

        public Overlay(Bitmap shot, Rectangle vs, List<Rectangle> wins, Point cursor, bool textMode = false)
        {
            TextMode = textMode;
            this.shot = shot;
            this.vs = vs;
            this.wins = wins;
            this.initCursor = cursor;
            s = MonitorScale(cursor);
            cur = new Point(cursor.X - vs.X, cursor.Y - vs.Y);
            feedbackScreen = ScreenAt(cur);
            hover = HoverAt(cur);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            MaximumSize = vs.Size;
            Bounds = vs;
            TopMost = true;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
            // 어둡게 만든 사본을 따로 두지 않는다. 그릴 때 원본을 옮겨 붙이고(BitBlt) 그 위를 어둡게 덮는다(AlphaBlend).
            try
            {
                shotBmp = shot.GetHbitmap();
                shotDC = Native.CreateCompatibleDC(IntPtr.Zero);
                if (shotDC == IntPtr.Zero) throw new OutOfMemoryException();
                shotOld = Native.SelectObject(shotDC, shotBmp);
                if (shotOld == IntPtr.Zero) throw new OutOfMemoryException();
                using (Bitmap one = new Bitmap(1, 1, PixelFormat.Format32bppRgb))
                {
                    one.SetPixel(0, 0, Color.Black);
                    blackBmp = one.GetHbitmap();
                }
                blackDC = Native.CreateCompatibleDC(IntPtr.Zero);
                if (blackDC == IntPtr.Zero) throw new OutOfMemoryException();
                blackOld = Native.SelectObject(blackDC, blackBmp);
                if (blackOld == IntPtr.Zero) throw new OutOfMemoryException();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        float MonitorScale(Point pt)
        {
            try
            {
                Native.POINT np;
                np.X = pt.X;
                np.Y = pt.Y;
                IntPtr mon = Native.MonitorFromPoint(np, 2); // MONITOR_DEFAULTTONEAREST
                uint dx, dy;
                if (mon != IntPtr.Zero && Native.GetDpiForMonitor(mon, 0, out dx, out dy) == 0 && dx > 0)
                    return dx / 96f;
            }
            catch { }
            try
            {
                uint dpi = IsHandleCreated ? Native.GetDpiForWindow(Handle) : 0;
                if (dpi > 0) return dpi / 96f;
            }
            catch { }
            return 1f;
        }

        void FreeGdi()
        {
            if (shotDC != IntPtr.Zero)
            {
                if (shotOld != IntPtr.Zero) { Native.SelectObject(shotDC, shotOld); shotOld = IntPtr.Zero; }
                Native.DeleteDC(shotDC);
                shotDC = IntPtr.Zero;
            }
            if (shotBmp != IntPtr.Zero) { Native.DeleteObject(shotBmp); shotBmp = IntPtr.Zero; }
            if (blackDC != IntPtr.Zero)
            {
                if (blackOld != IntPtr.Zero) { Native.SelectObject(blackDC, blackOld); blackOld = IntPtr.Zero; }
                Native.DeleteDC(blackDC);
                blackDC = IntPtr.Zero;
            }
            if (blackBmp != IntPtr.Zero) { Native.DeleteObject(blackBmp); blackBmp = IntPtr.Zero; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            feedbackScreen = ScreenAt(cur);
            SetFeedbackScale(MonitorScale(initCursor));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x007E && Modal) { DialogResult = DialogResult.Cancel; return; } // 화면 배치 변경
            if (m.Msg == 0x02E0) { m.Result = IntPtr.Zero; return; } // 여러 모니터에 걸친 창이라 WM_DPICHANGED는 무시
            base.WndProc(ref m);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Form.Bounds는 큰 가상 화면을 기본 최대 추적 크기로 잘라낼 수 있다.
            if (!Native.SetWindowPos(Handle, IntPtr.Zero, vs.X, vs.Y, vs.Width, vs.Height, 0x0004 | 0x0010))
            {
                DialogResult = DialogResult.Abort;
                return;
            }
            Activate();
            Native.SetForegroundWindow(Handle);
            cur = PointToClient(Cursor.Position);
            hover = HoverAt(cur);
            Changed();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && font != null) { font.Dispose(); font = null; }
            FreeGdi();
            base.Dispose(disposing);
        }

        int S(float v) { return (int)Math.Round(v * s); }

        void SetFeedbackScale(float scale)
        {
            if (s == scale) return;
            s = scale;
            if (font != null) { font.Dispose(); font = null; }
        }

        Rectangle ScreenAt(Point p)
        {
            Rectangle sb = Screen.FromPoint(new Point(p.X + vs.X, p.Y + vs.Y)).Bounds;
            sb.Offset(-vs.X, -vs.Y);
            Rectangle full = new Rectangle(0, 0, shot.Width, shot.Height);
            sb.Intersect(full);
            return sb.Width > 0 && sb.Height > 0 ? sb : full;
        }

        Rectangle HoverAt(Point p)
        {
            foreach (Rectangle r in wins) if (r.Contains(p)) return r;
            return ScreenAt(p);
        }

        Rectangle Sel()
        {
            if (locked) return lockedRect;
            if (dragging && moved)
                return Rectangle.FromLTRB(Math.Min(start.X, cur.X), Math.Min(start.Y, cur.Y),
                                          Math.Max(start.X, cur.X) + 1, Math.Max(start.Y, cur.Y) + 1);
            return hover;
        }

        void Changed()
        {
            Rectangle sel = Sel();
            Rectangle d = Rectangle.Inflate(sel, 4, 4);
            Point anchor = locked ? new Point(sel.X + sel.Width / 2, sel.Y + sel.Height / 2) : cur;
            Rectangle mon = ScreenAt(anchor);
            if (feedbackScreen != mon)
            {
                feedbackScreen = mon;
                SetFeedbackScale(MonitorScale(new Point(vs.X + mon.X + mon.Width / 2, vs.Y + mon.Y + mon.Height / 2)));
                // Both the old and new monitors have a hint to repaint.
                lastDirty = Rectangle.Empty;
            }
            int px = Math.Max(mon.Left, Math.Min(sel.X - 4, mon.Right - S(220)));
            int py = Math.Max(mon.Top, Math.Min(sel.Y - S(48), mon.Bottom - S(48)));
            d = Rectangle.Union(d, new Rectangle(px, py, S(230), S(172)));
            if (!lastPill.IsEmpty) d = Rectangle.Union(d, Rectangle.Inflate(lastPill, 2, 2));
            if (lastDirty.IsEmpty) Invalidate();
            else Invalidate(Rectangle.Union(lastDirty, d));
            lastDirty = d;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
            if (e.Button != MouseButtons.Left) return;
            if (locked) { locked = false; Invalidate(); }
            dragging = true;
            moved = false;
            start = cur = e.Location;
            Point screenPoint = new Point(vs.X + start.X, vs.Y + start.Y);
            dragThreshold = Math.Max(3, (int)Math.Round(4 * MonitorScale(screenPoint)));
            hover = HoverAt(start);
            Changed();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (locked) return;
            if (dragging)
            {
                bool wasMoved = moved;
                UpdateDrag(e.Location);
                if (!wasMoved && moved)
                {
                    Invalidate();
                }
                if (moved) Changed();
            }
            else
            {
                cur = e.Location;
                Rectangle h = HoverAt(cur);
                if (h != hover || !feedbackScreen.Contains(cur)) { hover = h; Changed(); }
            }
        }

        void UpdateDrag(Point p)
        {
            cur = new Point(Math.Max(0, Math.Min(p.X, shot.Width - 1)),
                            Math.Max(0, Math.Min(p.Y, shot.Height - 1)));
            if (Math.Abs(cur.X - start.X) > dragThreshold || Math.Abs(cur.Y - start.Y) > dragThreshold) moved = true;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!dragging || Capture) return;
            dragging = moved = false;
            cur = PointToClient(Cursor.Position);
            hover = HoverAt(cur);
            lastDirty = Rectangle.Empty;
            Changed();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (locked || e.Button != MouseButtons.Left || !dragging) return;
            UpdateDrag(e.Location);
            Rectangle r = Sel();
            dragging = false;
            moved = false;
            r.Intersect(new Rectangle(0, 0, shot.Width, shot.Height));
            if (r.Width <= 0 || r.Height <= 0) { DialogResult = DialogResult.Cancel; return; }
            Selection = r;
            DialogResult = DialogResult.OK;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; return; }
            if (e.KeyCode == Keys.T && e.Modifiers == Keys.None)
            {
                if (!textKeyDown)
                {
                    textKeyDown = true;
                    TextMode = !TextMode;
                    Invalidate();
                }
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            if (e.KeyCode == Keys.Space && e.Modifiers == Keys.None)
            {
                e.Handled = e.SuppressKeyPress = true;
                if (spaceKeyDown) return;
                spaceKeyDown = true;
                if (locked)
                {
                    locked = false;
                    cur = PointToClient(Cursor.Position);
                    hover = HoverAt(cur);
                }
                else
                {
                    lockedRect = Rectangle.Intersect(Sel(), new Rectangle(Point.Empty, shot.Size));
                    if (lockedRect.Width <= 0 || lockedRect.Height <= 0) return;
                    locked = true;
                    dragging = moved = false;
                }
                lastDirty = Rectangle.Empty;
                Changed();
            }
            else if (locked && e.KeyCode == Keys.Enter)
            {
                Selection = lockedRect;
                DialogResult = DialogResult.OK;
            }
            else if (locked)
            {
                int dx = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0;
                int dy = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
                if (dx == 0 && dy == 0) return;
                if (e.Control) { dx *= 10; dy *= 10; }
                if (e.Shift)
                {
                    lockedRect.Width = Math.Max(1, Math.Min(shot.Width - lockedRect.X, lockedRect.Width + dx));
                    lockedRect.Height = Math.Max(1, Math.Min(shot.Height - lockedRect.Y, lockedRect.Height + dy));
                }
                else
                {
                    lockedRect.X = Math.Max(0, Math.Min(shot.Width - lockedRect.Width, lockedRect.X + dx));
                    lockedRect.Y = Math.Max(0, Math.Min(shot.Height - lockedRect.Height, lockedRect.Y + dy));
                }
                Changed();
            }
            else return;
            e.Handled = e.SuppressKeyPress = true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.T) textKeyDown = false;
            if (e.KeyCode == Keys.Space) spaceKeyDown = false;
            base.OnKeyUp(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return (locked && (key == Keys.Left || key == Keys.Right || key == Keys.Up ||
                key == Keys.Down || key == Keys.Enter)) || base.IsInputKey(keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintTo(e.Graphics, e.ClipRectangle);
        }

        string HintText()
        {
            if (locked) return L.T("overlay_hint_nudge");
            if (dragging && moved) return null;
            return L.F("overlay_hint", L.T(TextMode ? "overlay_hint_text_mode" : "overlay_hint_ocr"));
        }

        RectangleF BadgeBounds(Graphics g)
        {
            if (!TextMode) return RectangleF.Empty;
            SizeF text = g.MeasureString(L.T("overlay_text_badge"), font);
            float w = text.Width + S(24);
            return new RectangleF(feedbackScreen.X + (feedbackScreen.Width - w) / 2, feedbackScreen.Y + S(10), w, text.Height + S(6));
        }

        RectangleF HintBounds(Graphics g)
        {
            string hint = HintText();
            if (hint == null) return RectangleF.Empty;
            int limit = Math.Max(1, feedbackScreen.Width - S(32));
            SizeF text = g.MeasureString(hint, font, limit);
            float w = Math.Min(limit, (float)Math.Ceiling(text.Width)) + S(16);
            return new RectangleF(feedbackScreen.X + (feedbackScreen.Width - w) / 2, feedbackScreen.Y + S(40), w, text.Height + S(8));
        }

        void Pill(Graphics g, string text, RectangleF box)
        {
            Draw.FillRound(g, box, S(5), Color.FromArgb(232, 24, 24, 22));
            using (SolidBrush b = new SolidBrush(Color.FromArgb(245, 244, 240)))
            using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(text, font, b, box, format);
        }

        RectangleF SizePillBounds(Graphics g, Rectangle sel, string text)
        {
            SizeF ts = g.MeasureString(text, font);
            float w = ts.Width + S(16), h = ts.Height + S(8);
            Rectangle mon = feedbackScreen;
            float y = sel.Y - h - S(7);
            bool inside = y < mon.Y + 2;
            if (inside) y = sel.Y + S(7);
            float x = inside ? sel.X + S(7) : sel.X - 1;
            if (x + w > mon.Right - S(4)) x = mon.Right - S(4) - w;
            if (x < mon.X + S(4)) x = mon.X + S(4);
            if (y + h > mon.Bottom - S(4)) y = mon.Bottom - S(4) - h;
            if (y < mon.Y + 2) y = mon.Y + 2;
            RectangleF badge = BadgeBounds(g), hint = HintBounds(g);
            RectangleF size = new RectangleF(x, y, w, h);
            if (size.IntersectsWith(badge) || size.IntersectsWith(hint))
                size.Y = Math.Min(mon.Bottom - h - S(4), Math.Max(badge.Bottom, hint.Bottom) + S(5));
            return size;
        }

        void Dim(IntPtr hdc, Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            // 검은색을 118/255 만큼 덮는다 (BLENDFUNCTION: SourceConstantAlpha = 118)
            Native.AlphaBlend(hdc, r.X, r.Y, r.Width, r.Height, blackDC, 0, 0, 1, 1, 118 << 16);
        }

        internal void PaintTo(Graphics g, Rectangle c)
        {
            if (font == null) font = new Font(L.FontName, 12.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            Rectangle sel = Sel();
            Rectangle hole = Rectangle.Intersect(sel, c);
            IntPtr hdc = g.GetHdc();
            try
            {
                Native.BitBlt(hdc, c.X, c.Y, c.Width, c.Height, shotDC, c.X, c.Y, 0x00CC0020);
                if (hole.Width <= 0 || hole.Height <= 0) Dim(hdc, c);
                else
                {
                    // 고른 영역만 밝게 남기고 둘레 네 조각을 어둡게
                    Dim(hdc, Rectangle.FromLTRB(c.X, c.Y, c.Right, hole.Y));
                    Dim(hdc, Rectangle.FromLTRB(c.X, hole.Bottom, c.Right, c.Bottom));
                    Dim(hdc, Rectangle.FromLTRB(c.X, hole.Y, hole.X, hole.Bottom));
                    Dim(hdc, Rectangle.FromLTRB(hole.Right, hole.Y, c.Right, hole.Bottom));
                }
            }
            finally { g.ReleaseHdc(hdc); }

            if (sel.Width > 0 && sel.Height > 0)
            {
                // 모니터 가장자리에 닿는 변은 안쪽에 그려 테두리가 화면 밖으로 사라지지 않게 한다
                Rectangle mon = ScreenAt(new Point(sel.X + sel.Width / 2, sel.Y + sel.Height / 2));
                int wl = sel.X <= mon.X ? sel.X : sel.X - 1;
                int wt = sel.Y <= mon.Y ? sel.Y : sel.Y - 1;
                int wr = sel.Right >= mon.Right ? sel.Right - 1 : sel.Right;
                int wb = sel.Bottom >= mon.Bottom ? sel.Bottom - 1 : sel.Bottom;
                int dl = sel.X <= mon.X ? wl + 1 : wl - 1;
                int dt = sel.Y <= mon.Y ? wt + 1 : wt - 1;
                int dr = sel.Right >= mon.Right ? wr - 1 : wr + 1;
                int db = sel.Bottom >= mon.Bottom ? wb - 1 : wb + 1;
                if (dr > dl && db > dt)
                    using (Pen darkPen = new Pen(Color.FromArgb(110, 0, 0, 0)))
                        g.DrawRectangle(darkPen, dl, dt, dr - dl, db - dt);
                if (wr > wl && wb > wt)
                    using (Pen whitePen = new Pen(Color.White))
                        g.DrawRectangle(whitePen, wl, wt, wr - wl, wb - wt);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            if ((dragging && moved) || locked)
            {
                string t = sel.Width + " × " + sel.Height;
                RectangleF pb = SizePillBounds(g, sel, t);
                lastPill = Rectangle.Ceiling(pb);
                Pill(g, t, pb);
            }
            else lastPill = Rectangle.Empty;
            if (TextMode)
            {
                RectangleF tag = BadgeBounds(g);
                Draw.FillRound(g, tag, tag.Height / 2, Color.FromArgb(250, 247, 246, 243));
                using (Brush ink = new SolidBrush(Color.FromArgb(31, 30, 28)))
                    g.DrawString(L.T("overlay_text_badge"), font, ink, tag.X + S(12), tag.Y + S(3));
            }
            string hint = HintText();
            if (hint != null) Pill(g, hint, HintBounds(g));
        }

#if DEBUG
        internal static Bitmap DebugRender(bool drag, float scale, bool textMode = false, bool locked = false)
        {
            using (Bitmap shot = new Bitmap(1100, 640, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(shot))
                {
                    g.Clear(Color.FromArgb(70, 110, 150));
                    g.FillRectangle(Brushes.White, 160, 150, 620, 400);
                    g.FillRectangle(Brushes.Gainsboro, 160, 150, 620, 36);
                    g.FillRectangle(Brushes.SteelBlue, 200, 230, 240, 120);
                    g.FillRectangle(Brushes.DarkSlateGray, 0, 600, 1100, 40);
                }
                List<Rectangle> wins = new List<Rectangle>();
                wins.Add(new Rectangle(160, 150, 620, 400));
                using (Overlay o = new Overlay(shot, new Rectangle(0, 0, 1100, 640), wins, Point.Empty, textMode))
                {
                    o.s = scale;
                    o.hover = wins[0];
                    if (drag)
                    {
                        o.dragging = o.moved = true;
                        o.start = new Point(190, 215);
                        o.cur = new Point(520, 400);
                    }
                    if (locked) o.OnKeyDown(new KeyEventArgs(Keys.Space));
                    Bitmap b = new Bitmap(1100, 640, PixelFormat.Format24bppRgb);
                    using (Graphics g = Graphics.FromImage(b)) o.PaintTo(g, new Rectangle(0, 0, 1100, 640));
                    return b;
                }
            }
        }
#endif
    }

    static class CommandImage
    {
        const int MaxBytes = 32 * 1024 * 1024;
        const FileAttributes Invalid = FileAttributes.Device | FileAttributes.Directory | FileAttributes.ReparsePoint;
        [StructLayout(LayoutKind.Sequential)]
        struct AttributeTag { public FileAttributes Attributes; public uint Tag; }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetDriveType(string root);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
            uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll")] static extern uint GetFileType(SafeFileHandle handle);
        [DllImport("kernel32.dll")] static extern bool GetFileInformationByHandleEx(
            SafeFileHandle handle, int kind, out AttributeTag info, uint size);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder name, uint size, uint flags);

        // No I/O in the receiver's synchronous WM_COPYDATA handler.
        public static string ValidateName(string path)
        {
            if (String.IsNullOrEmpty(path) || path.Length < 4 || path.Length > 32740 ||
                path[1] != ':' || !CaptureFolder.IsAbsolute(path))
                throw new InvalidDataException("Expected a local absolute path");
            string full = Path.GetFullPath(path);
            if (!String.Equals(path.Replace('/', '\\'), full, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Non-canonical path");
            string ext = Path.GetExtension(full).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".bmp")
                throw new InvalidDataException("Unsupported image type");
            return full;
        }

        // Revalidate the opened file in the decoding worker. Never follow a junction or use a network drive.
        public static FileStream Open(string path)
        {
            string full = ValidateName(path);
            string ext = Path.GetExtension(full).ToLowerInvariant();
            uint drive = GetDriveType(Path.GetPathRoot(full));
            if (drive != 2 && drive != 3 && drive != 5 && drive != 6)
                throw new InvalidDataException("Not a local drive");
            string current = Path.GetPathRoot(full);
            foreach (string part in full.Substring(current.Length).Split('\\'))
            {
                current = Path.Combine(current, part);
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Reparse point");
            }
            SafeFileHandle handle = CreateFile(@"\\?\" + full, 0x80000000, 1, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
            FileStream file = null;
            try
            {
                AttributeTag tag;
                if (handle.IsInvalid || GetFileType(handle) != 1 ||
                    !GetFileInformationByHandleEx(handle, 9, out tag, 8) || (tag.Attributes & Invalid) != 0)
                    throw new InvalidDataException("Not a regular file");
                StringBuilder final = new StringBuilder(32768);
                uint length = GetFinalPathNameByHandle(handle, final, (uint)final.Capacity, 0);
                if (length == 0 || length >= final.Capacity ||
                    !String.Equals(final.ToString(), @"\\?\" + full, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("File path changed");
                file = new FileStream(handle, FileAccess.Read);
                if (file.Length < 8 || file.Length > MaxBytes) throw new InvalidDataException("Invalid image length");
                byte[] header = new byte[8];
                if (file.Read(header, 0, header.Length) != header.Length ||
                    !(ext == ".png" ? BitConverter.ToUInt64(header, 0) == 0x0a1a0a0d474e5089UL :
                      ext == ".bmp" ? header[0] == 'B' && header[1] == 'M' :
                      header[0] == 255 && header[1] == 216 && header[2] == 255))
                    throw new InvalidDataException("Image signature mismatch");
                file.Position = 0;
                return file;
            }
            catch
            {
                if (file != null) file.Dispose();
                else handle.Dispose();
                throw;
            }
        }
    }

    sealed class AppCommand
    {
        public readonly string Name, Path;
        AppCommand(string name, string path) { Name = name; Path = path; }

        public static AppCommand Parse(string[] args) { return Parse(args, true); }

        static AppCommand Parse(string[] args, bool checkFile)
        {
            if (args == null) return null;
            if (args.Length == 0) return new AppCommand("", null);
            if (args.Length == 1)
            {
                switch (args[0])
                {
                    case "--capture":
                    case "--capture-monitor":
                    case "--ocr-screen":
                    case "--toggle-hotkeys":
                        return new AppCommand(args[0], null);
                }
            }
            if (args.Length != 2 || args[0] != "--ocr-file") return null;
            try
            {
                if (checkFile) { using (CommandImage.Open(args[1])) { } }
                else CommandImage.ValidateName(args[1]);
                return new AppCommand(args[0], args[1]);
            }
            catch (Exception) { return null; }
        }

        public string WireText { get { return Path == null ? Name : Name + "\0" + Path; } }

        public static AppCommand Decode(string text, bool checkFile)
        {
            if (text == null || text.Length > 32766) return null;
            return Parse(text.Length == 0 ? new string[0] : text.Split('\0'), checkFile);
        }
    }

    static class AppIpc
    {
        public const string ReceiverName = "Chalkak.CommandReceiver.v1";
        const int Magic = 0x43484B31;
        const int MaxBytes = 65536;
        public const int CopyData = 0x004A;
        [StructLayout(LayoutKind.Sequential)]
        struct Packet { public IntPtr Magic; public int Bytes; public IntPtr Data; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr SendMessageTimeout(IntPtr hwnd, int message, IntPtr sender, ref Packet packet,
            uint flags, uint timeout, out IntPtr result);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int length);

        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();

        // A window handle is a routing check, not authentication. Validate every message and
        // open the image independently in the worker even when this check succeeds.
        static bool Peer(IntPtr hwnd, out uint pid)
        {
            pid = 0;
            if (hwnd == IntPtr.Zero || Native.GetWindowThreadProcessId(hwnd, out pid) == 0 || pid == 0 ||
                pid == GetCurrentProcessId()) return false;
            IntPtr process = OpenProcess(0x1000, false, pid), token = IntPtr.Zero;
            if (process == IntPtr.Zero) return false;
            try
            {
                int length = 32768;
                StringBuilder name = new StringBuilder(length);
                if (!QueryFullProcessImageName(process, 0, name, ref length) ||
                    !String.Equals(Application.ExecutablePath, name.ToString(), StringComparison.OrdinalIgnoreCase) ||
                    !OpenProcessToken(process, 8, out token)) return false;
                using (WindowsIdentity other = new WindowsIdentity(token))
                using (WindowsIdentity self = WindowsIdentity.GetCurrent())
                    return self.User != null && self.User.Equals(other.User);
            }
            catch (Exception) { return false; }
            finally
            {
                if (token != IntPtr.Zero) CloseHandle(token);
                CloseHandle(process);
            }
        }

        public static AppCommand Receive(IntPtr sender, IntPtr payload)
        {
            uint pid;
            if (payload == IntPtr.Zero || !Peer(sender, out pid)) return null;
            Packet packet = (Packet)Marshal.PtrToStructure(payload, typeof(Packet));
            if (packet.Magic != new IntPtr(Magic) || packet.Bytes < 2 || packet.Bytes > MaxBytes ||
                (packet.Bytes & 1) != 0 || packet.Data == IntPtr.Zero) return null;
            // Copy the bounded message before returning to the sender. No native pointer escapes.
            string text = Marshal.PtrToStringUni(packet.Data, packet.Bytes / 2);
            if (text[text.Length - 1] != '\0') return null;
            return AppCommand.Decode(text.Substring(0, text.Length - 1), false);
        }

        public static int Forward(AppCommand command)
        {
            IntPtr receiver = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr hwnd, IntPtr unused)
            {
                StringBuilder caption = new StringBuilder(64);
                Native.GetWindowText(hwnd, caption, caption.Capacity);
                uint pid;
                if (caption.ToString() != ReceiverName || !Peer(hwnd, out pid)) return true;
                receiver = hwnd;
                if (command.Name == "" || command.Name == "--capture" || command.Name == "--ocr-screen")
                    Native.AllowSetForegroundWindow((int)pid);
                return false;
            }, IntPtr.Zero);
            if (receiver == IntPtr.Zero) return 1460;
            NativeWindow sender = new NativeWindow();
            Packet packet = new Packet { Magic = new IntPtr(Magic) };
            try
            {
                sender.CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
                string wire = command.WireText;
                packet.Bytes = checked((wire.Length + 1) * 2);
                packet.Data = Marshal.StringToHGlobalUni(wire);
                IntPtr result;
                if (SendMessageTimeout(receiver, CopyData, sender.Handle, ref packet, 0x23, 3000, out result) == IntPtr.Zero)
                    return 1460;
                return result == new IntPtr(1) ? 0 : 87;
            }
            finally
            {
                if (packet.Data != IntPtr.Zero) Marshal.FreeHGlobal(packet.Data);
                if (sender.Handle != IntPtr.Zero) sender.DestroyHandle();
            }
        }
    }

    static class Program
    {
        static readonly object errLock = new object();
        static int errShown;
        static string lastErrKey;
        static int errCount;

        static void HandleError(Exception ex)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Chalkak");
            string log = Path.Combine(dir, "error.log");
            try
            {
                string key = ex != null ? (ex.GetType().FullName + ":" + ex.Message) : "Unknown";
                lock (errLock)
                {
                    if (errCount < 20 && key != lastErrKey)
                    {
                        lastErrKey = key;
                        errCount++;
                        Directory.CreateDirectory(dir);
                        if (File.Exists(log) && new FileInfo(log).Length > 256 * 1024)
                        {
                            string old = log + ".old";
                            try { if (File.Exists(old)) File.Delete(old); File.Move(log, old); }
                            catch { try { File.WriteAllText(log, ""); } catch { } }
                        }
                        string entry = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] "
                            + (ex != null ? ex.ToString() : "Unknown error") + "\r\n\r\n";
                        File.AppendAllText(log, entry, Encoding.UTF8);
                    }
                }
            }
            catch { }
            if (Interlocked.Exchange(ref errShown, 1) == 0)
            {
                try { MessageBox.Show(L.F("crash_msg", log), L.T("app"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
                catch { }
            }
        }

        static void EnableLongPaths()
        {
            // Avoid a hard dependency on AppContext on older .NET Framework installations.
            Type context = typeof(object).Assembly.GetType("System.AppContext");
            MethodInfo setter = context == null ? null : context.GetMethod("SetSwitch", new Type[] { typeof(string), typeof(bool) });
            if (setter == null) return;
            setter.Invoke(null, new object[] { "Switch.System.IO.UseLegacyPathHandling", false });
            setter.Invoke(null, new object[] { "Switch.System.IO.BlockLongPaths", false });
        }

        [STAThread]
        static int Main(string[] args)
        {
            EnableLongPaths();
            // 모니터마다 배율이 달라도 실제 픽셀 그대로 캡처
            try { if (!Native.SetProcessDpiAwarenessContext(new IntPtr(-4))) Native.SetProcessDPIAware(); }
            catch { try { Native.SetProcessDPIAware(); } catch { } }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { HandleError(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e)
            {
                HandleError(e.ExceptionObject as Exception ?? new Exception(Convert.ToString(e.ExceptionObject)));
            };

#if DEBUG
            if (args.Length == 2 && args[0] == "--render") { DebugRender(args[1]); return 0; }
#endif

            AppCommand command = AppCommand.Parse(args);
            if (command == null) return 87;
            bool first;
            using (EventWaitHandle ready = new EventWaitHandle(false, EventResetMode.ManualReset,
                "Chalkak.ReceiverReady"))
            using (Mutex mutex = new Mutex(true, "Chalkak.SingleInstance", out first))
            {
                if (!first)
                {
                    if (!ready.WaitOne(3000)) return 1460;
                    return AppIpc.Forward(command);
                }
                ready.Reset();
                using (MainForm form = new MainForm())
                {
                    form.CreateMessageReceiver();
                    // A tray-only launch never raises Shown. Queue after creating the UI handle.
                    IntPtr hwnd = form.Handle;
                    if (command.Name != "") form.QueueCommand(command);
                    ready.Set();
                    Application.Run(form);
                }
            }
            return 0;
        }

#if DEBUG
        static void DebugRender(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (string code in L.Codes)
            {
                L.Use(code);
                string sub = Path.Combine(dir, code);
                Directory.CreateDirectory(sub);
                string st = L.T("copied_saved");
                using (Bitmap sample = Overlay.DebugRender(false, 1f))
                {
                    foreach (bool dark in new bool[] { false, true })
                    {
                        string tag = dark ? "dark" : "light";
                        using (MainForm f = new MainForm())
                        {
                            L.Use(code); // MainForm.LoadSettings가 사용자 언어를 읽더라도 지정 언어를 유지
                            using (Bitmap b = f.DebugRender(300, 232, dark, 2f, null, null, Hit.None)) b.Save(Path.Combine(sub, tag + "-empty.png"));
                            using (Bitmap b = f.DebugRender(300, 232, dark, 2f, sample, st, Hit.Toggle)) b.Save(Path.Combine(sub, tag + "-shot.png"));
                            using (Bitmap b = f.DebugRender(300, 232, dark, 2f, sample, L.T("ocr_txt_failed"), Hit.Header, StatusKind.Error))
                                b.Save(Path.Combine(sub, tag + "-error.png"));
                            using (Bitmap b = f.DebugRender(300, 232, dark, 2f, sample, L.T("ocr_copied_not_saved"), Hit.Header, StatusKind.Partial))
                                b.Save(Path.Combine(sub, tag + "-partial.png"));
                            using (Bitmap b = f.DebugRender(206, 44, dark, 2f, sample, L.T("save_busy"), Hit.None, StatusKind.Busy, L.T("save_busy_short")))
                                b.Save(Path.Combine(sub, tag + "-mini-busy.png"));
                            using (Bitmap b = f.DebugRender(206, 44, dark, 2f, sample, null, Hit.None)) b.Save(Path.Combine(sub, tag + "-mini.png"));
                            using (Bitmap b = f.DebugRender(206, 44, dark, 2f, sample, st, Hit.Toggle)) b.Save(Path.Combine(sub, tag + "-mini-done.png"));
                            using (Bitmap b = f.DebugRender(84, 40, dark, 2f, sample, null, Hit.None)) b.Save(Path.Combine(sub, tag + "-tiny.png"));
                            using (Bitmap b = f.DebugRender(46, 162, dark, 3f, sample, null, Hit.None)) b.Save(Path.Combine(sub, tag + "-vert.png"));
                            using (Bitmap b = f.DebugRender(172, 44, dark, 2f, sample, null, Hit.Screen)) b.Save(Path.Combine(sub, tag + "-wide.png"));
                            using (Bitmap b = f.DebugRender(46, 132, dark, 3f, null, st, Hit.Folder)) b.Save(Path.Combine(sub, tag + "-vert-done.png"));
                            using (Bitmap b = f.DebugRender(46, 70, dark, 3f, sample, null, Hit.None)) b.Save(Path.Combine(sub, tag + "-vert-short.png"));
                            using (Bitmap b = f.DebugRender(520, 380, dark, 1f, sample, null, Hit.None)) b.Save(Path.Combine(sub, tag + "-large.png"));
                            using (SettingsForm sf = new SettingsForm(f))
                            {
                                for (int page = 0; page < 3; page++)
                                using (Bitmap b = sf.DebugRender(dark, 2f, -1, page))
                                {
                                    b.Save(Path.Combine(sub, tag + "-settings-tab" + page + ".png"));
                                    if (page == 0) b.Save(Path.Combine(sub, tag + "-settings.png"));
                                }
                            }
                        }
                    }
                    sample.Save(Path.Combine(sub, "overlay-hover.png"));
                }
                L.Use(code);
                using (Bitmap b = Overlay.DebugRender(true, 1f))
                    b.Save(Path.Combine(sub, "overlay-drag.png"));
                using (Bitmap b = Overlay.DebugRender(false, 1f, true))
                    b.Save(Path.Combine(sub, "overlay-text.png"));
                using (Bitmap b = Overlay.DebugRender(true, 1f, true))
                    b.Save(Path.Combine(sub, "overlay-text-drag.png"));
                using (Bitmap b = Overlay.DebugRender(true, 1.5f, true, true))
                    b.Save(Path.Combine(sub, "overlay-tune.png"));
            }
            // 화면이 없는 세션(원격·서비스)에서는 실제 화면을 찍지 못한다. 그림 저장은 그와 상관없이 끝낸다.
            try
            {
                using (Bitmap real = Screens.Grab(SystemInformation.VirtualScreen))
                    File.WriteAllText(Path.Combine(dir, "grab.txt"),
                        real.Width + "x" + real.Height + " windows=" + Screens.WindowRects(SystemInformation.VirtualScreen).Count);
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(dir, "grab.txt"), "failed: " + ex.Message);
            }
        }
#endif
    }
}
