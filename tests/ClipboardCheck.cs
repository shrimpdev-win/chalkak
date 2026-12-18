using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Diagnostics;
using Chalkak;

// Exercise real Win32 owner windows and movable memory without accessing the user's clipboard.
internal static class ClipboardCheck
{
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);

    static void Require(bool value, string message)
    {
        if (!value) throw new InvalidDataException(message);
    }

    sealed class Target : MainForm.ClipboardTarget
    {
        public int Attempts, Blocked, Clears, Closes;
        public bool RejectDib, IsOpen;
        public IntPtr Owner;
        public uint Current = 1;
        public readonly Dictionary<uint, byte[]> Data = new Dictionary<uint, byte[]>();

        public override uint Sequence { get { return Current; } }
        public override bool Open(IntPtr owner)
        {
            Require(!IsOpen && owner != IntPtr.Zero && IsWindow(owner), "Missing owner window");
            Owner = owner;
            return IsOpen = ++Attempts > Blocked;
        }
        public override bool Empty()
        {
            Require(IsOpen, "Empty before Open");
            Data.Clear();
            Clears++;
            Current++;
            return true;
        }
        public override bool Set(uint format, IntPtr block)
        {
            Require(IsOpen && Clears > 0, "Set before Empty");
            if (format == 8 && RejectDib) return false;
            IntPtr address = Native.GlobalLock(block);
            Require(address != IntPtr.Zero, "Expected movable memory");
            int length = format == 8 ? 64 : PngLength;
            byte[] bytes = new byte[length];
            try { Marshal.Copy(address, bytes, 0, bytes.Length); }
            finally { Native.GlobalUnlock(block); }
            Data.Add(format, bytes);
            Native.GlobalFree(block); // Mimic the transfer of ownership after success.
            return true;
        }
        public int PngLength;
        public override void Close()
        {
            Require(IsOpen, "Unbalanced Close");
            Closes++;
            IsOpen = false;
        }
    }

    [STAThread]
    static int Main()
    {
        try
        {
            Test();
            Console.WriteLine("PASS private test target: real HWND/HGLOBAL, PNG + 24bpp DIB, retries, sequence guard, rollback, fit, original PNG");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void Test()
    {
        Require(ClipboardImage.FitSize(new Size(16384, 32)) == new Size(8192, 16), "Side limit");
        Require(ClipboardImage.FitSize(new Size(5120, 5120)) == new Size(4096, 4096), "Area limit");
        Target target = new Target { Blocked = 8 };
        using (MainForm form = new MainForm(target))
        using (Bitmap pixels = new Bitmap(3, 2, PixelFormat.Format32bppRgb))
        {
            pixels.SetPixel(0, 0, Color.Red);
            pixels.SetPixel(2, 1, Color.Blue);
            byte[] disk;
            ClipboardImage pair = ClipboardImage.Encode(pixels, false, out disk);
            byte[] png = pair.Png;
            byte[] dib = pair.Dib;
            Require(Object.ReferenceEquals(disk, png), "PNG not reused");
            Require(png.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "Not a raw PNG");
            Require(dib.Length == 64 && BitConverter.ToInt32(dib, 0) == 40 &&
                BitConverter.ToInt32(dib, 4) == 3 && BitConverter.ToInt32(dib, 8) == 2 &&
                BitConverter.ToInt16(dib, 14) == 24 && dib[46] == 255 && dib[54] == 255, "DIB geometry / stride / BGR");

            target.PngLength = png.Length;
            Stopwatch clock = Stopwatch.StartNew();
            Require(form.CopyImage(pair, 1, 0) == MainForm.ClipboardWrite.Written, "Contended write failed");
            Require(!IsWindow(target.Owner) && clock.ElapsedMilliseconds >= 300 && target.Attempts == 9 &&
                target.Closes == 1 && target.Clears == 1 && !target.IsOpen, "Transaction / retry / owner lifetime");
            Require(target.Data.Count == 2 && target.Data[8].SequenceEqual(dib) &&
                target.Data[Native.RegisterClipboardFormatW("PNG")].SequenceEqual(png), "Published formats or bytes");
            Require(form.CopyImage(pair, 1, 0) == MainForm.ClipboardWrite.Changed && target.Clears == 1 &&
                target.Data.Count == 2 && !target.IsOpen, "Stale request changed clipboard");
            target.RejectDib = true;
            Require(form.CopyImage(pair, target.Current, 0) == MainForm.ClipboardWrite.Failed &&
                target.Data.Count == 0 && !target.IsOpen, "Partial image left behind");
        }

        using (Bitmap noise = new Bitmap(2048, 1536, PixelFormat.Format24bppRgb))
        {
            BitmapData data = noise.LockBits(new Rectangle(Point.Empty, noise.Size), ImageLockMode.WriteOnly, noise.PixelFormat);
            try
            {
                byte[] random = new byte[data.Stride * data.Height];
                new Random(7).NextBytes(random);
                Marshal.Copy(random, 0, data.Scan0, random.Length);
            }
            finally { noise.UnlockBits(data); }
            byte[] original;
            ClipboardImage pair = ClipboardImage.Encode(noise, true, out original);
            byte[] reduced = pair.Png;
            Require(original.Length > 7.8 * 1024 * 1024 && reduced.Length <= 7.8 * 1024 * 1024 &&
                pair.Fitted, "PNG size cap");
            using (Bitmap small = new Bitmap(new MemoryStream(reduced)))
                Require(small.Size == new Size(1536, 1152), "Expected 0.75x copy");
            string stem = Path.Combine(Path.GetTempPath(), "chalkak-test-" + Guid.NewGuid().ToString("N"));
            string path = (string)typeof(MainForm).GetMethod("SaveCapture", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { noise, stem, ".png", 1, original });
            try
            {
                Require(File.ReadAllBytes(path).SequenceEqual(original), "Original PNG bytes changed");
                using (Bitmap saved = new Bitmap(path)) Require(saved.Size == noise.Size, "Disk image resized");
            }
            finally { File.Delete(path); }
        }
    }
}
