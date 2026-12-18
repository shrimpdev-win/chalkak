using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Chalkak;
using Microsoft.Win32;

internal static class AppCheck
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    static object Call(object instance, string name, params object[] args)
    {
        return instance.GetType().GetMethod(name, Private).Invoke(instance, args);
    }

    static T Field<T>(object instance, string name)
    {
        return (T)instance.GetType().GetField(name, Private).GetValue(instance);
    }

    static void SetField(object instance, string name, object value)
    {
        instance.GetType().GetField(name, Private).SetValue(instance, value);
    }

    static void CheckOverlay()
    {
        using (Bitmap shot = new Bitmap(1100, 640))
        using (Overlay overlay = new Overlay(shot, new Rectangle(Point.Empty, shot.Size),
            new List<Rectangle>(), Point.Empty, true))
        using (Graphics g = Graphics.FromImage(shot))
        {
            Call(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 518, 3, 0));
            Call(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 1, 708, 73, 0));
            overlay.PaintTo(g, new Rectangle(Point.Empty, shot.Size));
            Require(!((RectangleF)Call(overlay, "BadgeBounds", g)).IntersectsWith(Field<Rectangle>(overlay, "lastPill")),
                "Text badge covered the selection size");
        }
        Rectangle window = new Rectangle(4, 5, 192, 64);
        using (Bitmap shot = new Bitmap(320, 240))
        using (Overlay overlay = new Overlay(shot, new Rectangle(Point.Empty, shot.Size),
            new List<Rectangle> { window }, new Point(12, 12)))
        {
            Require(!overlay.TextMode, "Unexpected text default");
            for (int i = 0; i < 3; i++)
            {
                Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.T));
                Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.T));
                Call(overlay, "OnKeyUp", new KeyEventArgs(Keys.T));
                Require(overlay.TextMode == (i % 2 == 0), "T toggle or key repeat failed");
            }
            Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.Space));
            Call(overlay, "OnKeyUp", new KeyEventArgs(Keys.Space));
            Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.Control | Keys.Right));
            Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.Control | Keys.Shift | Keys.Down));
            Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.Up));
            Require(Field<Rectangle>(overlay, "lockedRect") == new Rectangle(14, 4, 192, 74), "Keyboard fine-tune");
            Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.Space));
            Call(overlay, "OnKeyUp", new KeyEventArgs(Keys.Space));
            Require(!Field<bool>(overlay, "locked"), "Space did not unlock");
            Call(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 12, 12, 0));
            Call(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 12, 12, 0));
            Require(overlay.Selection == window && overlay.TextMode, "Window OCR selection");
        }
        using (Bitmap shot = new Bitmap(320, 240))
        using (Overlay overlay = new Overlay(shot, new Rectangle(Point.Empty, shot.Size),
            new List<Rectangle>(), Point.Empty, true))
        {
            Call(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 32, 32, 0));
            Call(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 92, 82, 0));
            Require(overlay.Selection == new Rectangle(32, 32, 61, 51) && overlay.TextMode, "Area OCR selection");
        }
    }

    sealed class TextTarget : MainForm.ClipboardTarget
    {
        public volatile string Value;
        public override uint Sequence { get { return 42; } }
        public override bool Open(IntPtr owner) { return owner != IntPtr.Zero; }
        public override bool Empty() { return true; }
        public override bool Set(uint format, IntPtr memory)
        {
            Require(format == 13, "Screen OCR published an image");
            IntPtr address = Native.GlobalLock(memory);
            try { Value = Marshal.PtrToStringUni(address); }
            finally { Native.GlobalUnlock(memory); }
            Native.GlobalFree(memory);
            return true;
        }
        public override void Close() { }
    }

    static void CheckScreenOcr(string root)
    {
        string settings = Path.Combine(root, "settings.txt");
        File.WriteAllLines(settings, new string[] { "dir=" + root, "ocr_txt=1", "k2m=6", "k2k=75", "k3m=6", "k3k=84" });
        TextTarget clipboard = new TextTarget();
        using (MainForm form = new MainForm(clipboard, settings))
        {
            Require(form.HotkeyText(2).EndsWith("K") && form.HotkeyText(3).EndsWith("T"), "Separate OCR bindings");
            // Avoid registering test shortcuts on the live desktop.
            Keys[] keys = Field<Keys[]>(form, "hkKeys");
            Array.Clear(keys, 0, keys.Length);
            IntPtr hwnd = form.Handle;
            Bitmap sample = (Bitmap)typeof(OcrService).GetMethod("Sample", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { false, PixelFormat.Format32bppRgb });
            form.AcceptCapture(sample, true);
            Stopwatch clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < 20000 && (clipboard.Value == null || Field<StatusKind>(form, "statusKind") != StatusKind.Ok))
            {
                Application.DoEvents();
                Thread.Sleep(5);
            }
            Require(clipboard.Value == "12345" && Field<int>(form, "captureSeq") == 0 &&
                Field<string>(form, "lastPath") == null && Directory.GetFiles(root, "*.png").Length == 0,
                "Direct OCR must copy text without saving an image");
            string[] files = Directory.GetFiles(root, "*.txt");
            Require(files.Length == 2, "Expected one OCR text file");
            foreach (string file in files)
                if (file != settings) Require(File.ReadAllText(file) == clipboard.Value, "OCR .txt mismatch");
            try { sample.GetPixel(0, 0); }
            catch (ArgumentException) { return; }
            throw new InvalidDataException("Screen OCR bitmap was not released");
        }
    }

    static void CheckWindowState(string root)
    {
        Require(Foreground.MatchesRemote("", "tailnet-desk", "PC — TailnetDesk") &&
            Foreground.MatchesRemote("TscShellContainerClass", null, null) &&
            Foreground.MatchesRemote("", "Parsecd", null) &&
            Foreground.MatchesRemote("", "rustdesk", null), "Remote viewer not detected");
        Require(!Foreground.MatchesRemote("", "tailnet-desk", "TailnetDesk") &&
            !Foreground.MatchesRemote("", "other", "PC — TailnetDesk") &&
            !Foreground.MatchesRemote("TscShellContainerClass2", "parsec", null), "Remote viewer false positive");

        string settings = Path.Combine(root, "window.ini");
        File.WriteAllLines(settings, new string[] { "k0k=0", "k1k=0", "k2k=0", "k3k=0", "hide=1" });
        MainForm form = new MainForm(new TextTarget(), settings);
        using (form)
        {
            Require(!form.DrawerClick && !form.YieldRemote && !form.ClipRemoteFit, "Unexpected opt-in");
            for (int i = 0; i < 4; i++) Require(!form.HotkeyAssigned(i), "Unassigned shortcut restored");
            IntPtr hwnd = form.Handle;
            SetField(form, "canSave", true);
            Require(form.SetYieldRemote(true) && Field<IntPtr>(form, "foregroundHook") != IntPtr.Zero, "Foreground hook");
            form.ToggleHotkeys();
            Require(form.SetHotkey(0, 6, Keys.A) && !form.SetHotkey(1, 6, Keys.A), "Paused conflict checks");
            form.SuspendHotkey(0);
            form.ToggleHotkeys();
            Require(!((bool)Call(form, "WantsHotkey", 0)), "Recording lost during resume");
            form.ToggleHotkeys();
            form.ResumeHotkey(0);
            Require(!((bool)Call(form, "WantsHotkey", 0)) && form.HotkeyOk(0), "Pause lost during recording");
            SetField(form, "remoteForeground", true);
            form.ToggleHotkeys();
            Require(!((bool)Call(form, "WantsHotkey", 0)), "Remote yield lost on resume");
            form.ToggleHotkeys();
            Require(form.SetHotkey(0, 0, Keys.None), "Clear primary hotkey");
            form.ToggleHotkeys();
            Require(!form.ShouldOpenDrawer(true, false) && !form.ShouldOpenDrawer(false, false) &&
                !form.ShouldOpenDrawer(true, false) && form.ShouldOpenDrawer(true, false), "Drawer dwell");
            Require(!form.ShouldOpenDrawer(true, true) && !form.ShouldOpenDrawer(true, true), "Fullscreen hover");
            form.DrawerClick = true;
            Require(!form.ShouldOpenDrawer(true, false) && !form.ShouldOpenDrawer(true, false), "Click-only drawer");

            SetField(form, "layoutReady", true);
            SetField(form, "normalSize", new Size(20000, 20000));
            SetField(form, "outBounds", new Rectangle(90000, -90000, 300, 232));
            SetField(form, "tucked", true);
            SetField(form, "slide", 1f);
            Call(form, "RestoreDisplay");
            Rectangle work = Screen.FromRectangle(form.Bounds).WorkingArea;
            Size normal = Field<Size>(form, "normalSize");
            Require(work.Contains(form.Bounds) && normal.Width <= work.Width && normal.Height <= work.Height,
                "Unreachable window after monitor removal");
            float currentScale = Field<float>(form, "s");
            int originalWidth = work.Width + work.Width / 2;
            SetField(form, "outBounds", new Rectangle(90000, -90000, originalWidth, 500));
            SetField(form, "tucked", true);
            SetField(form, "slide", 1f);
            Call(form, "SetScale", 2 * currentScale);
            Call(form, "RestoreDisplay");
            Require(Math.Abs(form.Width - originalWidth / 2) <= 1, "Window was clamped before DPI rescaling");
            bool right = Field<bool>(form, "dockRight");
            Call(form, "MoveDrawerAcross");
            Require(Field<bool>(form, "dockRight") != right &&
                (right ? form.Left == work.Left : form.Right == work.Right), "Drawer did not change edges");

            using (Bitmap shot = new Bitmap(320, 240))
            using (Overlay overlay = new Overlay(shot, new Rectangle(Point.Empty, shot.Size), new List<Rectangle>(), Point.Empty))
            {
                SetField(form, "activeOverlay", overlay);
                foreach (SessionSwitchReason reason in new[] { SessionSwitchReason.SessionLock, SessionSwitchReason.RemoteDisconnect })
                {
                    overlay.DialogResult = DialogResult.None;
                    Call(form, "SessionChanged", null, new SessionSwitchEventArgs(reason));
                    Application.DoEvents();
                    Require(overlay.DialogResult == DialogResult.Cancel, "Overlay did not cancel on " + reason);
                }
                SetField(form, "activeOverlay", null);
            }
            form.SaveSettings();
        }
        Require(!Field<bool>(form, "eventsSubscribed") && Field<IntPtr>(form, "foregroundHook") == IntPtr.Zero,
            "Window event handlers left registered");
        using (MainForm restored = new MainForm(new TextTarget(), settings))
        {
            Require(restored.DrawerClick && restored.YieldRemote, "Opt-ins lost");
            for (int i = 0; i < 4; i++) Require(!restored.HotkeyAssigned(i), "Hotkey resurrected on restart");
        }
        Console.WriteLine("PASS opt-ins, four unassigned shortcuts, foreground hook, recording/pause, drawer, display and session recovery");
    }

    static void CheckCommands(string root)
    {
        string folder = Path.Combine(root, "command images");
        Directory.CreateDirectory(folder);
        foreach (string ext in new[] { ".png", ".jpg", ".jpeg", ".bmp" })
        {
            string name = Path.Combine(folder, "Capture 01" + ext);
            using (Bitmap b = new Bitmap(16, 16))
                b.Save(name, ext == ".bmp" ? ImageFormat.Bmp : ext == ".png" ? ImageFormat.Png : ImageFormat.Jpeg);
            AppCommand valid = AppCommand.Parse(new[] { "--ocr-file", name });
            Require(valid != null && AppCommand.Decode(valid.WireText, false).Path == name, "Command rejected " + name);
        }
        string large = Path.Combine(folder, "oversize.png");
        File.Copy(Path.Combine(folder, "Capture 01.png"), large);
        using (FileStream file = File.OpenWrite(large)) file.SetLength(32 * 1024 * 1024 + 1);
        string mismatch = Path.Combine(folder, "bad.jpg");
        File.WriteAllText(mismatch, "Not an image");
        foreach (string bad in new[] { large, mismatch, folder, @"C:\NUL.png", @"\\.\pipe\test.jpg",
            @"\\server\pictures\shot.png", "file.png", @"C:\folder\bad.jpg:stream", @"C:\missing.png" })
            Require(AppCommand.Parse(new[] { "--ocr-file", bad }) == null, "Accepted " + bad);
        Require(AppCommand.Decode("--capture\0extra", false) == null && AppCommand.Decode(new string('x', 32768), false) == null &&
            AppCommand.Parse(new[] { "--ocr-file" }) == null && AppCommand.Decode("--arbitrary", false) == null, "Unknown command");

        string settings = Path.Combine(root, "command.ini");
        File.WriteAllLines(settings, new[] { "k0k=0", "k1k=0" });
        using (MainForm form = new MainForm(new TextTarget(), settings))
        {
            IntPtr hwnd = form.Handle;
            form.CreateMessageReceiver();
            ProcessStartInfo start = new ProcessStartInfo(Application.ExecutablePath, "--forward-test");
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            using (Process peer = Process.Start(start))
            {
                Stopwatch clock = Stopwatch.StartNew();
                while (!peer.HasExited && clock.ElapsedMilliseconds < 10000)
                {
                    Application.DoEvents();
                    Thread.Sleep(10);
                }
                Require(peer.HasExited && peer.ExitCode == 0, "Command was not acknowledged");
                Application.DoEvents();
                Require(Field<bool>(form, "hotkeysPaused"), "WM_COPYDATA did not reach receiver");
            }
            string missing = Path.Combine(root, "missing.png");
            var recent = Field<List<KeyValuePair<int, string>>>(form, "recent");
            for (int i = 0; i < 5; i++)
                recent.Add(new KeyValuePair<int, string>(i, i == 0 ? missing : Path.Combine(root, i + ".png")));
            SetField(form, "lastPath", missing);
            SetField(form, "thumb", new Bitmap(8, 8));
            using (ContextMenu menu = new ContextMenu())
            {
                Call(form, "FillMenu", menu);
                MenuItem list = null;
                foreach (MenuItem item in menu.MenuItems) if (item.Text == L.T("menu_recent")) list = item;
                Require(list != null && list.MenuItems.Count == 5, "Recent list");
                foreach (MenuItem item in list.MenuItems) Require(item.MenuItems.Count == 3, "Missing recent action");
                list.MenuItems[0].MenuItems[1].PerformClick();
                Stopwatch wait = Stopwatch.StartNew();
                while (recent.Count == 5 && wait.ElapsedMilliseconds < 5000) { Application.DoEvents(); Thread.Sleep(10); }
                Require(recent.Count == 4 && Field<Bitmap>(form, "thumb") == null &&
                    Field<string>(form, "lastPath") == null, "Missing recent file left a ghost preview");
            }
            Require((bool)Call(form, "ProcessCmdKey", new Message(), Keys.Control | Keys.C) &&
                Field<string>(form, "status") == L.T("ocr_need_capture"), "Ctrl+C empty state");
        }
        Console.WriteLine("PASS two-process WM_COPYDATA, safe image input, recent actions, missing preview, Ctrl+C");
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--forward-test")
            return AppIpc.Forward(AppCommand.Parse(new[] { "--toggle-hotkeys" }));
        string root = Path.Combine(Path.GetTempPath(), "chalkak-app-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            CheckOverlay();
            CheckWindowState(root);
            CheckCommands(root);
            string result = OcrService.SelfTest();
            Console.WriteLine("PASS overlay T, area/window selection, Space and 1/10px move/resize");
            if (result.Contains("no language pack")) Console.WriteLine("SKIP Windows OCR integration: no language pack");
            else
            {
                Require(OcrService.OutstandingCom == 0 && OcrService.OutstandingStrings == 0, "OCR resource leak");
                CheckScreenOcr(root);
                Console.WriteLine("PASS separate hotkeys, direct OCR, .txt, NoText pass count and ownership");
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { Directory.Delete(root, true); }
    }
}
