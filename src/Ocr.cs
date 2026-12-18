using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Chalkak
{
    static class OcrTextStore
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        static readonly object appendLock = new object();

        public static string ResolveFolder(string captureFolder, int locMode, string customFolder, string subfolderName)
        {
            if (locMode == 2 && CaptureFolder.IsAbsolute(customFolder))
                return Path.GetFullPath(customFolder);

            string baseDir = CaptureFolder.Resolve(captureFolder);
            if (locMode != 1) return baseDir;
            // Reuse one existing localized folder, even after changing the UI language.
            foreach (string name in L.Row("ocr_txt_subfolder"))
            {
                string existing = Path.Combine(baseDir, name);
                if (Directory.Exists(existing)) return existing;
            }
            if (!String.IsNullOrWhiteSpace(subfolderName) && subfolderName != "." && subfolderName != ".." &&
                subfolderName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
            {
                string child = Path.Combine(baseDir, subfolderName);
                if (CaptureFolder.IsAbsolute(child)) return child;
            }
            return Path.Combine(baseDir, "Text");
        }

        public static string Save(string folder, string text, bool appendDaily, DateTime now)
        {
            if (String.IsNullOrWhiteSpace(folder)) throw new ArgumentException("A folder is required.", "folder");
            if (text == null) throw new ArgumentNullException("text");
            string directory = Path.GetFullPath(folder);
            Directory.CreateDirectory(directory);
            if (appendDaily)
            {
                string file = Path.Combine(directory, now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".txt");
                AppendEntry(file, text, now);
                return file;
            }

            string stem = now.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture);
            string temp = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
            bool ownsTemp = false;
            try
            {
                using (FileStream stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsTemp = true;
                    using (StreamWriter writer = new StreamWriter(stream, Utf8)) writer.Write(text);
                }
                for (int n = 1; ; n = checked(n + 1))
                {
                    string suffix = n == 1 ? "" : " (" + n.ToString(CultureInfo.InvariantCulture) + ")";
                    string target = Path.Combine(directory, stem + suffix + ".txt");
                    try { File.Move(temp, target); }
                    catch (IOException ex)
                    {
                        if (ex.HResult != unchecked((int)0x80070050) && ex.HResult != unchecked((int)0x800700B7)) throw;
                        continue;
                    }
                    ownsTemp = false;
                    return target;
                }
            }
            finally { if (ownsTemp) File.Delete(temp); }
        }

        static void AppendEntry(string file, string text, DateTime now)
        {
            string header = now.ToString("'['HH:mm:ss']'", CultureInfo.InvariantCulture);
            string lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
            byte[] entry = Utf8.GetBytes(header + "\r\n" + lines + "\r\n\r\n");
            lock (appendLock)
            using (FileStream stream = new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
            {
                long start = stream.Length;
                if (start >= 2)
                {
                    int first = stream.ReadByte(), second = stream.ReadByte();
                    // UTF-32LE shares the first two bytes of the UTF-16LE BOM.
                    if ((first == 0xff && second == 0xfe) || (first == 0xfe && second == 0xff) ||
                        (start >= 4 && first == 0 && second == 0 && stream.ReadByte() == 0xfe && stream.ReadByte() == 0xff))
                        throw new IOException("Cannot append UTF-8 text to a UTF-16 or UTF-32 file.");
                }
                int last = '\n';
                if (start > 0)
                {
                    stream.Seek(-1, SeekOrigin.End);
                    last = stream.ReadByte();
                }
                try
                {
                    if (last != '\n')
                    {
                        if (last != '\r') stream.WriteByte((byte)'\r');
                        stream.WriteByte((byte)'\n');
                    }
                    stream.Write(entry, 0, entry.Length);
                    stream.Flush();
                }
                catch (IOException)
                {
                    stream.SetLength(start);
                    throw;
                }
            }
        }
    }

    enum OcrStatus
    {
        Ok,
        NoText,
        NoLanguage,
        LanguageUnavailable,
        ApiUnavailable,
        AccessDenied,
        InsufficientMemory,
        InvalidInput,
        Cancelled,
        TimedOut,
        Busy,
        EngineError
    }

    sealed class OcrLanguageInfo
    {
        public readonly string Tag;
        public readonly string DisplayName;
        public OcrLanguageInfo(string tag, string displayName)
        {
            Tag = tag ?? "";
            DisplayName = string.IsNullOrEmpty(displayName) ? Tag : displayName;
        }
    }

    sealed class OcrCapabilities
    {
        public readonly OcrStatus Status;
        public readonly OcrLanguageInfo[] Languages;
        public readonly int MaxImageDimension;
        public readonly string AutomaticTag;
        public readonly int HResult;
        public OcrCapabilities(OcrStatus status, OcrLanguageInfo[] languages, int maxImageDimension, int hresult, string automaticTag = null)
        {
            Status = status;
            Languages = languages ?? new OcrLanguageInfo[0];
            MaxImageDimension = maxImageDimension;
            AutomaticTag = automaticTag;
            HResult = hresult;
        }
    }

    sealed class OcrResult
    {
        public readonly OcrStatus Status;
        public readonly string Text;
        public readonly string RawText;
        public readonly string LanguageTag;
        public readonly int HResult;
        public OcrResult(OcrStatus status, string text, string rawText, string languageTag, int hresult)
        {
            Status = status;
            Text = text ?? "";
            RawText = rawText ?? "";
            LanguageTag = languageTag ?? "";
            HResult = hresult;
        }
    }


    sealed class OcrService : IDisposable
    {
        readonly object gate = new object();
        Request current;
        int lastId;
        bool disposed;

        public OcrService() { }

        sealed class Request
        {
            public readonly int Id;
            public Bitmap Bitmap;
            public readonly string Tag;
            readonly Stopwatch elapsed = Stopwatch.StartNew();
            readonly int timeout;
            public volatile bool Cancelled;
            Action<int, OcrResult> callback;

            public Request(int id, Bitmap bitmap, string tag, int timeoutMs, Action<int, OcrResult> onDone)
            {
                Id = id;
                Bitmap = bitmap;
                Tag = tag;
                timeout = timeoutMs;
                callback = onDone;
            }

            public OcrStatus State
            {
                get
                {
                    if (Cancelled) return OcrStatus.Cancelled;
                    return timeout >= 0 && elapsed.ElapsedMilliseconds >= timeout ? OcrStatus.TimedOut : OcrStatus.Ok;
                }
            }

            public void ReleaseBitmap()
            {
                if (Bitmap == null) return;
                Bitmap.Dispose();
                Bitmap = null;
            }

            public void Notify(OcrResult result)
            {
                Action<int, OcrResult> done = Interlocked.Exchange(ref callback, null);
                NotifyCallback(done, Id, result);
            }
        }

        static Thread MtaThread(ThreadStart work)
        {
            Thread thread = new Thread(work);
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.MTA);
            return thread;
        }

        static OcrResult Result(OcrStatus status, int hr)
        {
            return new OcrResult(status, null, null, null, hr);
        }

        static readonly OcrResult NoMemory = Result(OcrStatus.InsufficientMemory, unchecked((int)0x8007000e));

        static void NotifyCallback(Action<int, OcrResult> callback, int id, OcrResult result)
        {
            if (callback == null) return;
            try { callback(id, result); }
            catch (Exception ex) { Trace.WriteLine(ex); }
        }

        static OcrStatus Failure(Exception ex)
        {
            if (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is PlatformNotSupportedException ||
                ex.HResult == unchecked((int)0x80040154) || ex.HResult == unchecked((int)0x80004002) ||
                ex.HResult == unchecked((int)0x80073d54)) return OcrStatus.ApiUnavailable;
            if (ex is UnauthorizedAccessException) return OcrStatus.AccessDenied;
            if (ex is OutOfMemoryException) return OcrStatus.InsufficientMemory;
            if (ex is ArgumentException) return OcrStatus.InvalidInput;
            return OcrStatus.EngineError;
        }

        OcrCapabilities ProbeOnMta()
        {
            try
            {
                lock (gate)
                    if (disposed) return new OcrCapabilities(OcrStatus.Cancelled, null, 0, 0);
                Check(RoInitialize(1));
                try
                {
                    using (ComPtr api = OpenOcr())
                    using (ComPtr languages = api.Get(7))
                    {
                        int max = api.Number(6);
                        int count = languages.Number(7);
                        var result = new OcrLanguageInfo[count];
                        for (int i = 0; i < count; i++)
                        {
                            using (ComPtr language = languages.At(6, i))
                            {
                                string tag = language.StringAt(6);
                                string name = language.StringAt(8, true);
                                if (String.IsNullOrEmpty(name)) name = language.StringAt(7, true);
                                result[i] = new OcrLanguageInfo(tag, name);
                            }
                        }
                        if (count == 0) return new OcrCapabilities(OcrStatus.NoLanguage, result, max, 0);
                        string automaticTag = null;
                        // Probe the same Windows profile selection used by recognition, off the UI thread.
                        using (ComPtr engine = SelectEngine(api, languages, count, null))
                            if (engine != null)
                                using (ComPtr language = engine.Get(7)) automaticTag = language.StringAt(6);
                        return new OcrCapabilities(OcrStatus.Ok, result, max, 0, automaticTag);
                    }
                }
                finally { RoUninitialize(); }
            }
            catch (Exception ex) { return new OcrCapabilities(Failure(ex), null, 0, ex.HResult); }
        }

        public OcrCapabilities Probe()
        {
            if (Thread.CurrentThread.GetApartmentState() == ApartmentState.MTA) return ProbeOnMta();
            try
            {
                OcrCapabilities result = null;
                Thread worker = MtaThread(delegate { result = ProbeOnMta(); });
                worker.Start();
                worker.Join();
                return result;
            }
            catch (Exception ex) { return new OcrCapabilities(Failure(ex), null, 0, ex.HResult); }
        }

        public void ProbeAsync(Action<OcrCapabilities> callback)
        {
            if (callback == null) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                OcrCapabilities result = Probe();
                try { callback(result); }
                catch (Exception ex) { Trace.WriteLine(ex); }
            });
        }

        public int RecognizeAsync(Bitmap ownedBitmap, string languageTag, int timeoutMs, Action<int, OcrResult> callback)
        {
            Bitmap toDispose = ownedBitmap;
            Request request = null;
            int id = 0;
            OcrResult rejection;
            try
            {
                lock (gate)
                {
                    if (disposed) return 0;
                    id = lastId = lastId == Int32.MaxValue ? 1 : lastId + 1;
                    if (current == null)
                    {
                        request = new Request(id, toDispose, languageTag, timeoutMs, callback);
                        toDispose = null;
                        current = request;
                    }
                }
                if (request != null)
                {
                    StartRequest(request, timeoutMs);
                    return id;
                }
                rejection = Result(OcrStatus.Busy, 0);
            }
            catch (Exception ex)
            {
                if (request != null)
                {
                    // Starting the worker failed. Return ownership to the caller-side cleanup.
                    toDispose = request.Bitmap;
                    request.Bitmap = null;
                    lock (gate) { current = null; }
                }
                rejection = ex is OutOfMemoryException ? NoMemory : Result(Failure(ex), ex.HResult);
            }
            finally
            {
                if (toDispose != null) toDispose.Dispose();
            }
            NotifyCallback(callback, id, rejection);
            return id;
        }

        void StartRequest(Request request, int timeoutMs)
        {
            MtaThread(delegate { Run(request, timeoutMs); }).Start();
        }

        void Finish(Request request, OcrResult result)
        {
            request.ReleaseBitmap();
            lock (gate)
            {
                OcrStatus state = request.State;
                if (state != OcrStatus.Ok) result = Result(state, 0);
                current = null;
            }
            request.Notify(result);
        }

        void Run(Request request, int timeoutMs)
        {
            OcrResult result;
            try
            {
                if (request.Bitmap == null || timeoutMs < -1) result = Result(OcrStatus.InvalidInput, 0);
                else if (request.State != OcrStatus.Ok) result = Result(request.State, 0);
                else
                {
                    Check(RoInitialize(1));
                    try { result = Recognize(request); }
                    finally { RoUninitialize(); }
                }
            }
            catch (Exception ex) { result = Result(Failure(ex), ex.HResult); }
            Finish(request, result);
        }

        public void CancelCurrent()
        {
            lock (gate) { if (current != null) current.Cancelled = true; }
        }

        public void Dispose()
        {
            lock (gate)
            {
                disposed = true;
                if (current != null) current.Cancelled = true;
            }
        }

        const string SoftwareFactory = "c99feb69-2d62-4d47-a6b3-4fdb6a07fdf8";
        const string MemoryBuffer = "fbc4dd2a-245b-11e4-af98-689423260cf8";
        const string MemoryBufferBytes = "5b0d3235-4dba-4d44-865e-8f1d0e4fd04d";
        const string Closable = "30d5a829-7fa4-4026-83bb-d75bae4ea99e";

        [DllImport("combase.dll")] static extern int RoInitialize(uint type);
        [DllImport("combase.dll")] static extern void RoUninitialize();
        [DllImport("combase.dll")] static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string value, uint length, out IntPtr hstring);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr hstring);
        [DllImport("combase.dll")] static extern IntPtr WindowsGetStringRawBuffer(IntPtr hstring, out uint length);
        [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr name, ref Guid iid, out IntPtr value);
        [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")] static extern void CopyMemory(IntPtr dest, IntPtr source, UIntPtr length);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int GetPtr(IntPtr self, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int GetInt(IntPtr self, out int value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int IndexPtr(IntPtr self, int index, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int InputPtr(IntPtr self, IntPtr input, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int CreateBitmap(IntPtr self, int format, int w, int h, int alpha, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int PlaneInfo(IntPtr self, int index, out Plane plane);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int ByteAccess(IntPtr self, out IntPtr data, out uint capacity);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int ActionFn(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int WordRect(IntPtr self, out RectangleF value);
        [StructLayout(LayoutKind.Sequential)]
        struct Plane { public int Offset, Width, Height, Stride; }

        static T Method<T>(IntPtr self, int slot) where T : class
        {
            IntPtr address = Marshal.ReadIntPtr(Marshal.ReadIntPtr(self), slot * IntPtr.Size);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
        }

        static void Check(int hr)
        {
            if (hr < 0) Marshal.ThrowExceptionForHR(hr, new IntPtr(-1));
        }

        // Raw ABI references are individually owned. No RCW cache or shared ReleaseComObject.
        sealed class ComPtr : IDisposable
        {
            public readonly IntPtr P;
            readonly bool close;
            bool released;

            public ComPtr(IntPtr p, bool closeOnDispose)
            {
                if (p == IntPtr.Zero) throw new InvalidDataException("Missing WinRT interface");
                P = p;
                close = closeOnDispose;
                TrackCom(1);
            }

            public ComPtr As(string id)
            {
                Guid iid = new Guid(id);
                IntPtr p;
                Check(Marshal.QueryInterface(P, ref iid, out p));
                return new ComPtr(p, false);
            }

            public ComPtr Get(int slot, bool closeOnDispose = false)
            {
                IntPtr p;
                Check(Method<GetPtr>(P, slot)(P, out p));
                return new ComPtr(p, closeOnDispose);
            }

            public ComPtr At(int slot, int index, bool closeOnDispose = false)
            {
                IntPtr p;
                Check(Method<IndexPtr>(P, slot)(P, index, out p));
                return new ComPtr(p, closeOnDispose);
            }

            public int Number(int slot)
            {
                int value;
                Check(Method<GetInt>(P, slot)(P, out value));
                return value;
            }

            public string StringAt(int slot, bool optional = false)
            {
                IntPtr h;
                int hr = Method<GetPtr>(P, slot)(P, out h);
                if (optional && hr < 0) return "";
                Check(hr);
                TrackString(h, 1);
                try
                {
                    uint length;
                    IntPtr p = WindowsGetStringRawBuffer(h, out length);
                    return length == 0 ? "" : Marshal.PtrToStringUni(p, checked((int)length));
                }
                finally { DeleteString(h); }
            }

            public void Dispose()
            {
                if (released) return;
                released = true;
                try
                {
                    if (close)
                    {
                        using (ComPtr closer = As(Closable)) Method<ActionFn>(closer.P, 6)(closer.P);
                    }
                }
                catch (Exception ex) { Trace.WriteLine(ex); } // Never mask the original failure on Close.
                finally { Marshal.Release(P); TrackCom(-1); }
            }
        }

#if OCR_VERIFY
        internal static int OutstandingCom, OutstandingStrings, NativeStarts, NativeCancels;
#endif
        [Conditional("OCR_VERIFY")]
        static void TrackCom(int delta)
        {
#if OCR_VERIFY
            Interlocked.Add(ref OutstandingCom, delta);
#endif
        }
        [Conditional("OCR_VERIFY")]
        static void TrackString(IntPtr h, int delta)
        {
#if OCR_VERIFY
            if (h != IntPtr.Zero) Interlocked.Add(ref OutstandingStrings, delta);
#endif
        }

        static void DeleteString(IntPtr h)
        {
            Check(WindowsDeleteString(h));
            TrackString(h, -1);
        }

        static ComPtr Factory(string name, string id)
        {
            IntPtr h;
            Check(WindowsCreateString(name, (uint)name.Length, out h));
            TrackString(h, 1);
            try
            {
                IntPtr p;
                Guid iid = new Guid(id);
                Check(RoGetActivationFactory(h, ref iid, out p));
                return new ComPtr(p, false);
            }
            finally { DeleteString(h); }
        }

        static ComPtr OpenOcr()
        {
            return Factory("Windows.Media.Ocr.OcrEngine", "5bffa85a-3384-3540-9940-699120d428a8");
        }

        static OcrResult Recognize(Request request)
        {
            using (ComPtr api = OpenOcr())
            using (ComPtr languages = api.Get(7))
            {
                int count = languages.Number(7);
                if (count == 0) return Result(OcrStatus.NoLanguage, 0);
                using (ComPtr engine = SelectEngine(api, languages, count, request.Tag))
                {
                    if (engine == null) return Result(OcrStatus.LanguageUnavailable, 0);
                    string tag;
                    using (ComPtr language = engine.Get(7)) tag = language.StringAt(6);
                    if (request.State != OcrStatus.Ok) return Result(request.State, 0);
                    int limit = api.Number(6);
                    for (int pass = 0; ; pass++)
                    {
                        bool canRetry;
                        ComPtr image;
                        using (Bitmap prepared = PrepareBitmap(request.Bitmap, limit, pass != 0, out canRetry))
                            image = CopyBitmap(prepared ?? request.Bitmap);
                        using (image)
                        {
                            // Keep the original only while a second pass can still use it.
                            if (!canRetry) request.ReleaseBitmap();
                            if (request.State != OcrStatus.Ok) return Result(request.State, 0);
                            IntPtr op;
                            Check(Method<InputPtr>(engine.P, 6)(engine.P, image.P, out op));
                            OcrResult result;
                            using (ComPtr operation = new ComPtr(op, false))
                                result = AwaitRecognition(operation, request, tag);
                            if (!canRetry || result.Status != OcrStatus.NoText || request.State != OcrStatus.Ok)
                                return result;
                        }
                    }
                }
            }
        }

        static ComPtr SelectEngine(ComPtr api, ComPtr languages, int count, string tag)
        {
            bool automatic = String.IsNullOrEmpty(tag);
            IntPtr engine;
            if (automatic)
            {
                Check(Method<GetPtr>(api.P, 10)(api.P, out engine));
                if (engine != IntPtr.Zero) return new ComPtr(engine, false);
            }
            for (int i = 0; i < count; i++)
            {
                using (ComPtr language = languages.At(6, i))
                {
                    if (!automatic && !String.Equals(language.StringAt(6), tag, StringComparison.OrdinalIgnoreCase)) continue;
                    Check(Method<InputPtr>(api.P, 9)(api.P, language.P, out engine));
                    return engine == IntPtr.Zero ? null : new ComPtr(engine, false);
                }
            }
            return null;
        }

        static OcrResult AwaitRecognition(ComPtr operation, Request request, string tag)
        {
            using (ComPtr info = operation.As("00000036-0000-0000-c000-000000000046"))
            {
#if OCR_VERIFY
                Interlocked.Increment(ref NativeStarts);
#endif
                Stopwatch draining = null;
                bool notified = false;
                OcrStatus stopped = OcrStatus.Ok;
                int status;
                while ((status = info.Number(7)) == 0)
                {
                    if (draining == null && request.State != OcrStatus.Ok)
                    {
                        stopped = request.State;
                        // Cancellation can race native completion. Observe terminal status before closing.
                        Method<ActionFn>(info.P, 9)(info.P);
#if OCR_VERIFY
                        Interlocked.Increment(ref NativeCancels);
#endif
                        draining = Stopwatch.StartNew();
                    }
                    if (draining != null)
                    {
                        if (!notified && draining.ElapsedMilliseconds >= 100)
                        {
                            notified = true;
                            request.Notify(Result(stopped, 0));
                        }
                        // IAsyncInfo.Close is illegal while Started. Release our references and
                        // let Finish clear the service slot even if the native engine stalls.
                        if (draining.ElapsedMilliseconds >= 3000) return Result(stopped, 0);
                    }
                    Thread.Sleep(5);
                }
                try
                {
                    if (stopped != OcrStatus.Ok) return Result(stopped, 0);
                    if (status == 2) return Result(OcrStatus.Cancelled, 0);
                    if (status == 3) Check(info.Number(8));
                    if (status != 1) throw new InvalidDataException("Invalid WinRT async state");
                    using (ComPtr result = operation.Get(8))
                    {
                        string raw = result.StringAt(8);
                        string text = ReadLines(result);
                        OcrStatus outcome = String.IsNullOrWhiteSpace(text) ? OcrStatus.NoText : OcrStatus.Ok;
                        return new OcrResult(outcome, text, raw, tag, 0);
                    }
                }
                finally { Method<ActionFn>(info.P, 10)(info.P); }
            }
        }

        const int PixelBudget = 36000000;

        // A null return borrows the original. Only allocate a second GDI bitmap when needed.
        static Bitmap PrepareBitmap(Bitmap original, int maxDim, bool retry, out bool canRetry)
        {
            if (maxDim <= 0) throw new InvalidDataException("Invalid OCR image limit");
            int w = original.Width, h = original.Height;
            int limit = Math.Min(PixelBudget, maxDim);
            double scale = Math.Min(1, (double)limit / Math.Max(w, h));
            scale = Math.Min(scale, Math.Sqrt(PixelBudget / ((double)w * h)));
            int pad = 0;
            bool canDouble = scale == 1 && 2L * Math.Max(w, h) + 16 <= limit &&
                (2L * w + 16) * (2L * h + 16) <= PixelBudget;
            bool tiny = h <= 48 || w <= 96;
            canRetry = !retry && !tiny && canDouble;
            if (canDouble && (tiny || retry))
            {
                scale = 2;
                pad = 8;
            }
            if (scale == 1 && (original.PixelFormat == PixelFormat.Format32bppRgb ||
                               original.PixelFormat == PixelFormat.Format24bppRgb)) return null;

            int dw = Math.Max(1, (int)Math.Floor(w * scale));
            int dh = Math.Max(1, (int)Math.Floor(h * scale));
            Bitmap output = new Bitmap(dw + 2 * pad, dh + 2 * pad, PixelFormat.Format32bppRgb);
            try
            {
                using (Graphics g = Graphics.FromImage(output))
                using (ImageAttributes edges = new ImageAttributes())
                {
                    Color background = pad == 0 ? Color.White : CornerBackground(original);
                    if (Image.IsAlphaPixelFormat(original.PixelFormat))
                        background = AlphaBackground(original, background);
                    g.Clear(background);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    edges.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(original, new Rectangle(pad, pad, dw, dh), 0, 0, w, h, GraphicsUnit.Pixel, edges);
                }
                if (retry) Sharpen(output);
                return output;
            }
            catch { output.Dispose(); throw; }
        }

        // A 3x3 Gaussian unsharp mask. Preserve the unmodified neighbours in a three-row ring.
        static void Sharpen(Bitmap bitmap)
        {
            int width = bitmap.Width, height = bitmap.Height;
            BitmapData bits = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size),
                ImageLockMode.ReadWrite, PixelFormat.Format32bppRgb);
            try
            {
                int length = checked(width * 4);
                byte[] above = new byte[length], row = new byte[length], below = new byte[length], output = new byte[length];
                Marshal.Copy(bits.Scan0, above, 0, length);
                Marshal.Copy(IntPtr.Add(bits.Scan0, bits.Stride), row, 0, length);
                for (int y = 1; y < height - 1; y++)
                {
                    Marshal.Copy(IntPtr.Add(bits.Scan0, (y + 1) * bits.Stride), below, 0, length);
                    Buffer.BlockCopy(row, 0, output, 0, length);
                    for (int x = 4; x < length - 4; x += 4)
                    {
                        for (int i = x; i < x + 3; i++)
                        {
                            int blur = above[i - 4] + 2 * above[i] + above[i + 4] +
                                2 * (row[i - 4] + 2 * row[i] + row[i + 4]) +
                                below[i - 4] + 2 * below[i] + below[i + 4];
                            output[i] = (byte)Math.Max(0, Math.Min(255, 2 * row[i] - (blur + 8) / 16));
                        }
                    }
                    Marshal.Copy(output, 0, IntPtr.Add(bits.Scan0, y * bits.Stride), length);
                    byte[] reuse = above;
                    above = row;
                    row = below;
                    below = reuse;
                }
            }
            finally { bitmap.UnlockBits(bits); }
        }

        static Color CornerBackground(Bitmap bitmap)
        {
            int r = 0, g = 0, b = 0;
            for (int i = 0; i < 4; i++)
            {
                Color c = bitmap.GetPixel((i & 1) * (bitmap.Width - 1), (i >> 1) * (bitmap.Height - 1));
                // Composite transparent corners over white before averaging.
                r += (c.R * c.A / 255) + 255 - c.A;
                g += (c.G * c.A / 255) + 255 - c.A;
                b += (c.B * c.A / 255) + 255 - c.A;
            }
            return Color.FromArgb(r / 4, g / 4, b / 4);
        }

        static Color AlphaBackground(Bitmap bitmap, Color opaqueBackground)
        {
            // Scan in tiles so format conversion never needs another full-size ARGB frame.
            // Straight ARGB also gives the actual ink color of premultiplied input.
            int width = bitmap.Width, height = bitmap.Height;
            byte[] row = new byte[Math.Min(width, 1024) * 4];
            long luminance = 0, visible = 0;
            bool transparent = false;
            for (int top = 0; top < height; )
            {
                int rows = Math.Min(64, height - top);
                for (int left = 0; left < width; )
                {
                    int columns = Math.Min(row.Length / 4, width - left);
                    Rectangle tile = new Rectangle(left, top, columns, rows);
                    BitmapData data = bitmap.LockBits(tile, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    try
                    {
                        for (int y = 0; y < rows; y++)
                        {
                            Marshal.Copy(IntPtr.Add(data.Scan0, checked(y * data.Stride)), row, 0, columns * 4);
                            for (int x = 0; x < columns * 4; x += 4)
                            {
                                if (row[x + 3] < 255) transparent = true;
                                if (row[x + 3] < 32) continue;
                                luminance += 299 * row[x + 2] + 587 * row[x + 1] + 114 * row[x];
                                visible++;
                            }
                        }
                    }
                    finally { bitmap.UnlockBits(data); }
                    left += columns;
                }
                top += rows;
            }
            if (!transparent) return opaqueBackground;
            return visible > 0 && luminance >= visible * 128000 ? Color.FromArgb(24, 24, 24) : Color.White;
        }

        static ComPtr CopyBitmap(Bitmap bitmap)
        {
            IntPtr p;
            using (ComPtr factory = Factory("Windows.Graphics.Imaging.SoftwareBitmap", SoftwareFactory))
                Check(Method<CreateBitmap>(factory.P, 7)(factory.P, 87, bitmap.Width, bitmap.Height, 2, out p));
            ComPtr image = new ComPtr(p, true);
            try
            {
                using (ComPtr buffer = image.At(15, 2, true))
                using (ComPtr memory = buffer.As(MemoryBuffer))
                using (ComPtr reference = memory.Get(6, true))
                using (ComPtr access = reference.As(MemoryBufferBytes))
                {
                    Plane plane;
                    Check(Method<PlaneInfo>(buffer.P, 7)(buffer.P, 0, out plane));
                    IntPtr destination;
                    uint capacity;
                    Check(Method<ByteAccess>(access.P, 3)(access.P, out destination, out capacity));
                    CopyRows(bitmap, plane, destination, capacity);
                }
                return image;
            }
            catch { image.Dispose(); throw; }
        }

        static void CopyRows(Bitmap bitmap, Plane plane, IntPtr destination, uint capacity)
        {
            int height = bitmap.Height;
            int rowBytes = checked(bitmap.Width * 4);
            long last = plane.Offset + (long)(height - 1) * plane.Stride;
            if (destination == IntPtr.Zero || plane.Width != bitmap.Width || plane.Height != height ||
                Math.Abs((long)plane.Stride) < rowBytes || Math.Min(last, plane.Offset) < 0 ||
                Math.Max(last, plane.Offset) + rowBytes > capacity)
                throw new InvalidDataException("Invalid WinRT bitmap plane");

            BitmapData src = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            try
            {
                if (Math.Abs((long)src.Stride) < rowBytes) throw new InvalidDataException("Invalid source stride");
                if (src.Stride == rowBytes && plane.Stride == rowBytes)
                    CopyMemory(IntPtr.Add(destination, plane.Offset), src.Scan0, (UIntPtr)checked((uint)(rowBytes * height)));
                else for (int y = 0; y < height; y++)
                    CopyMemory(IntPtr.Add(destination, checked(plane.Offset + y * plane.Stride)),
                        IntPtr.Add(src.Scan0, checked(y * src.Stride)), (UIntPtr)(uint)rowBytes);
            }
            finally { bitmap.UnlockBits(src); }
        }

        static bool Cjk(int c)
        {
            return (c >= 0x3001 && c <= 0x301f) || (c >= 0x3030 && c <= 0x303f) ||
                   (c >= 0xff01 && c <= 0xff0f) || (c >= 0xff1a && c <= 0xff20) ||
                   (c >= 0xff3b && c <= 0xff40) || (c >= 0xff5b && c <= 0xff65) ||
                   (c >= 0x1100 && c <= 0x11ff) || (c >= 0x3040 && c <= 0x30ff) ||
                   (c >= 0x3130 && c <= 0x318f) || (c >= 0x31f0 && c <= 0x31ff) ||
                   (c >= 0x3400 && c <= 0x4dbf) || (c >= 0x4e00 && c <= 0x9fff) ||
                   (c >= 0xa960 && c <= 0xa97f) || (c >= 0xac00 && c <= 0xd7a3) ||
                   (c >= 0xd7b0 && c <= 0xd7ff) || (c >= 0xf900 && c <= 0xfaff) ||
                   (c >= 0xff66 && c <= 0xff9f) || (c >= 0x20000 && c <= 0x2ee5f) ||
                   (c >= 0x2f800 && c <= 0x2fa1f) || (c >= 0x30000 && c <= 0x3347f);
        }

        static int EdgeScalar(string word, bool first)
        {
            if (word.Length >= 2)
            {
                int index = first ? 0 : word.Length - 2;
                if (Char.IsSurrogatePair(word, index)) return Char.ConvertToUtf32(word, index);
            }
            return word[first ? 0 : word.Length - 1];
        }

        static bool Join(string left, RectangleF a, string right, RectangleF b)
        {
            float height = Math.Min(a.Height, b.Height);
            return height > 0 && a.Width > 0 && b.Width > 0 && Cjk(EdgeScalar(left, false)) &&
                   Cjk(EdgeScalar(right, true)) && Math.Abs(a.Y - b.Y) <= 0.5f * height &&
                   b.X >= a.X && b.X - a.Right <= 0.22f * height;
        }

        public static string JoinLineWords(string[] words, float[] xs, float[] ys, float[] ws, float[] hs)
        {
            if (words == null) return "";
            int n = words.Length;
            bool geometry = xs != null && ys != null && ws != null && hs != null &&
                            xs.Length >= n && ys.Length >= n && ws.Length >= n && hs.Length >= n;
            StringBuilder line = new StringBuilder();
            string previous = null;
            RectangleF last = RectangleF.Empty;
            for (int i = 0; i < n; i++)
            {
                string word = words[i];
                if (String.IsNullOrEmpty(word)) continue;
                RectangleF box = geometry ? new RectangleF(xs[i], ys[i], ws[i], hs[i]) : RectangleF.Empty;
                if (previous != null && !Join(previous, last, word, box)) line.Append(' ');
                line.Append(word);
                previous = word;
                last = box;
            }
            return line.ToString();
        }

        static string ReadLines(ComPtr result)
        {
            List<string> text = new List<string>();
            using (ComPtr lines = result.Get(6))
            {
                int count = lines.Number(7);
                for (int i = 0; i < count; i++)
                {
                    using (ComPtr line = lines.At(6, i))
                    using (ComPtr words = line.Get(6))
                    {
                        StringBuilder output = new StringBuilder();
                        string previous = null;
                        RectangleF last = RectangleF.Empty;
                        int length = words.Number(7);
                        for (int j = 0; j < length; j++)
                        {
                            using (ComPtr word = words.At(6, j))
                            {
                                string value = word.StringAt(7);
                                if (value.Length == 0) continue;
                                RectangleF box;
                                Check(Method<WordRect>(word.P, 6)(word.P, out box));
                                if (previous != null && !Join(previous, last, value, box)) output.Append(' ');
                                output.Append(value);
                                previous = value;
                                last = box;
                            }
                        }
                        text.Add(output.ToString());
                    }
                }
            }
            return String.Join(Environment.NewLine, text);
        }

        public static int CountChars(string text)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text.Replace("\r", "").Replace("\n", ""));
            int count = 0;
            while (elements.MoveNext()) count++;
            return count;
        }

        static void CheckSpacing(string expected, float gap, params string[] words)
        {
            int n = words.Length;
            float[] xs = new float[n], ys = new float[n], widths = new float[n], heights = new float[n];
            for (int i = 0; i < n; i++)
            {
                xs[i] = i * (12 + gap);
                widths[i] = 12;
                heights[i] = 16;
            }
            if (JoinLineWords(words, xs, ys, widths, heights) != expected)
                throw new InvalidDataException("OCR spacing: " + expected);
        }

        static void CheckImage(OcrService service, Bitmap image, string tag, OcrStatus expected, string expectedText = null)
        {
            var completion = new System.Threading.Tasks.TaskCompletionSource<OcrResult>();
            service.RecognizeAsync(image, tag, 15000, delegate(int id, OcrResult r) { completion.TrySetResult(r); });
            if (!completion.Task.Wait(20000)) throw new TimeoutException("OCR self-test callback");
            OcrResult result = completion.Task.Result;
            if (result.Status != expected || (expected == OcrStatus.Ok &&
                (String.IsNullOrWhiteSpace(result.Text) || String.IsNullOrWhiteSpace(result.LanguageTag))))
                throw new InvalidDataException("OCR self-test: " + result.Status + ", HRESULT " + result.HResult.ToString("X8"));
            if (expectedText != null && result.Text != expectedText)
                throw new InvalidDataException("OCR self-test expected [" + expectedText + "], got [" + result.Text + "]");
            try { image.GetPixel(0, 0); }
            catch (ArgumentException) { return; }
            throw new InvalidDataException("Input bitmap still accessible after recognition");
        }

        static Bitmap Sample(bool dark, PixelFormat format)
        {
            Bitmap b = new Bitmap(240, dark ? 32 : 64, format);
            try
            {
                using (Graphics g = Graphics.FromImage(b))
                using (Font font = new Font(FontFamily.GenericSansSerif, dark ? 24 : 32, FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    g.Clear(Image.IsAlphaPixelFormat(format) ? Color.Transparent :
                        dark ? Color.FromArgb(28, 30, 33) : Color.White);
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.DrawString("12345", font, dark ? Brushes.White : Brushes.Black, 5, 0);
                }
                return b;
            }
            catch { b.Dispose(); throw; }
        }

        static void CheckTextStore()
        {
            string folder = Path.Combine(Path.GetTempPath(), "chalkak-ocr-selftest-" + Guid.NewGuid().ToString("N"));
            string custom = Path.Combine(folder, "custom");
            string sub = Path.Combine(folder, "텍스트");
            if (OcrTextStore.ResolveFolder(folder, 0, custom, "텍스트") != folder ||
                OcrTextStore.ResolveFolder(folder, 1, custom, "텍스트") != sub ||
                OcrTextStore.ResolveFolder(folder, 2, custom, null) != custom ||
                OcrTextStore.ResolveFolder(folder, 2, "relative", null) != folder ||
                OcrTextStore.ResolveFolder(folder, 2, @"\\server\pipe\name", null) != folder ||
                OcrTextStore.ResolveFolder(folder, 2, @"C:\NUL", null) != folder ||
                OcrTextStore.ResolveFolder(folder, 1, null, "..") != Path.Combine(folder, "Text") ||
                OcrTextStore.ResolveFolder(folder, 1, null, "a/b") != Path.Combine(folder, "Text"))
                throw new InvalidDataException("OCR text folder resolution");

            DateTime now = new DateTime(2026, 3, 4, 9, 8, 7);
            const string firstText = "첫 줄\n日本語 😀";
            const string secondText = "二〇二六\r다음 줄";
            UTF8Encoding strictUtf8 = new UTF8Encoding(false, true);
            Directory.CreateDirectory(folder);
            try
            {
                string first = OcrTextStore.Save(sub, firstText, false, now);
                if (OcrTextStore.ResolveFolder(folder, 1, null, "Text") != sub ||
                    OcrTextStore.ResolveFolder(folder, 2, null, "Text") != folder)
                    throw new InvalidDataException("OCR folder language change or unset custom folder");
                string second = OcrTextStore.Save(sub, secondText, false, now);
                if (first != Path.Combine(sub, "2026-03-04 09.08.07.txt") ||
                    second != Path.Combine(sub, "2026-03-04 09.08.07 (2).txt") ||
                    strictUtf8.GetString(File.ReadAllBytes(first)) != firstText ||
                    strictUtf8.GetString(File.ReadAllBytes(second)) != secondText ||
                    Directory.GetFiles(sub).Length != 2)
                    throw new InvalidDataException("OCR UTF-8 text publication or name collision");

                string daily = OcrTextStore.Save(custom, firstText, true, now);
                string sameDay = OcrTextStore.Save(custom, secondText, true, now.AddSeconds(1));
                const string expected = "[09:08:07]\r\n첫 줄\r\n日本語 😀\r\n\r\n[09:08:08]\r\n二〇二六\r\n다음 줄\r\n\r\n";
                if (daily != Path.Combine(custom, "2026-03-04.txt") || sameDay != daily ||
                    Directory.GetFiles(custom).Length != 1 || strictUtf8.GetString(File.ReadAllBytes(daily)) != expected)
                    throw new InvalidDataException("OCR daily UTF-8 record order or line endings");

                File.WriteAllText(daily, "previous", strictUtf8);
                OcrTextStore.Save(custom, "next", true, now);
                if (strictUtf8.GetString(File.ReadAllBytes(daily)) != "previous\r\n[09:08:07]\r\nnext\r\n\r\n")
                    throw new InvalidDataException("OCR daily entry after unterminated text");

                foreach (Encoding encoding in new Encoding[] {
                    Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32, new UTF32Encoding(true, true) })
                {
                    File.WriteAllText(daily, "기존 기록", encoding);
                    byte[] original = File.ReadAllBytes(daily);
                    bool rejected = false;
                    try { OcrTextStore.Save(custom, "새 기록", true, now); }
                    catch (IOException) { rejected = true; }
                    if (!rejected || !System.Linq.Enumerable.SequenceEqual(original, File.ReadAllBytes(daily)))
                        throw new InvalidDataException("OCR daily file preservation: " + encoding.WebName);
                }
            }
            finally { Directory.Delete(folder, true); }
        }

        static void CheckPreprocessing()
        {
            bool retry;
            using (Bitmap tiny = new Bitmap(120, 48, PixelFormat.Format24bppRgb))
            using (Bitmap scaled = PrepareBitmap(tiny, 1024, false, out retry))
                if (retry || scaled == null || scaled.Size != new Size(256, 112))
                    throw new InvalidDataException("Tiny OCR scale / padding");
            using (Bitmap normal = new Bitmap(128, 64, PixelFormat.Format32bppRgb))
            {
                using (Bitmap original = PrepareBitmap(normal, 1024, false, out retry))
                    if (!retry || original != null) throw new InvalidDataException("Unnecessary first-pass processing");
                using (Bitmap limited = PrepareBitmap(normal, 256, false, out retry))
                    if (retry || limited != null) throw new InvalidDataException("OCR dimension cap");
                using (Bitmap enhanced = PrepareBitmap(normal, 1024, true, out retry))
                    if (retry || enhanced == null || enhanced.Size != new Size(272, 144) ||
                        enhanced.GetPixel(0, 0).R != 0) throw new InvalidDataException("OCR second pass");
                normal.SetPixel(32, 32, Color.FromArgb(100, 100, 100));
                Sharpen(normal);
                if (normal.GetPixel(32, 32).R != 175 || normal.GetPixel(31, 31).R != 0)
                    throw new InvalidDataException("OCR unsharp mask");
            }
        }

        public static string SelfTest()
        {
            CheckPreprocessing();
            CheckTextStore();
            CheckSpacing("한글", 1, "한", "글");
            CheckSpacing("日本", 1, "日", "本");
            CheckSpacing("日々", 1, "日", "々");
            CheckSpacing("日 々", 8, "日", "々");
            CheckSpacing("二〇二六", 1, "二", "〇", "二", "六");
            CheckSpacing("二 〇 二 六", 8, "二", "〇", "二", "六");
            CheckSpacing("かな", 1, "か", "な");
            CheckSpacing("「日本」、中国。", 1, "「", "日", "本", "」", "、", "中", "国", "。");
            CheckSpacing("中，文！？", 1, "中", "，", "文", "！", "？");
            CheckSpacing("本 。", 8, "本", "。");
            CheckSpacing("𠀀中", 1, "𠀀", "中");
            CheckSpacing("할 수 있다", 8, "할", "수", "있다");
            CheckSpacing("10 mm", 1, "10", "mm");
            CheckSpacing("서울 AI 연구소", 1, "서울", "AI", "연구소");
            if (CountChars("한\r\n😀e\u0301\n글") != 4 || CountChars(null) != 0)
                throw new InvalidDataException("OCR text element count");
            using (OcrService service = new OcrService())
            {
                OcrCapabilities caps = service.Probe();
                if (caps.Status == OcrStatus.NoLanguage && caps.Languages.Length == 0)
                {
                    CheckImage(service, Sample(false, PixelFormat.Format32bppRgb), null, OcrStatus.NoLanguage);
                    return "PASS (no language pack installed)";
                }
                if (caps.Status != OcrStatus.Ok || caps.MaxImageDimension <= 0 || caps.Languages.Length == 0 ||
                    String.IsNullOrEmpty(caps.AutomaticTag))
                    throw new InvalidDataException("OCR probe: " + caps.Status + ", HRESULT " + caps.HResult.ToString("X8"));
#if OCR_VERIFY
                int before = NativeStarts;
#endif
                CheckImage(service, new Bitmap(160, 80, PixelFormat.Format24bppRgb), null, OcrStatus.NoText);
#if OCR_VERIFY
                if (NativeStarts != before + 2) throw new InvalidDataException("Expected one NoText retry");
#endif
                CheckImage(service, Sample(false, PixelFormat.Format32bppRgb), null, OcrStatus.Ok);
#if OCR_VERIFY
                if (NativeStarts != before + 3) throw new InvalidDataException("Retried a successful OCR");
#endif
                CheckImage(service, Sample(true, PixelFormat.Format32bppRgb), null, OcrStatus.Ok);
                CheckImage(service, Sample(false, PixelFormat.Format24bppRgb), caps.Languages[0].Tag, OcrStatus.Ok);
                CheckImage(service, Sample(true, PixelFormat.Format32bppArgb), null, OcrStatus.Ok, "12345");
                CheckImage(service, Sample(false, PixelFormat.Format32bppPArgb), null, OcrStatus.Ok, "12345");
                return "PASS (UTF-8 text storage, CJK punctuation and U+3005/U+3007, text elements, probe, light/dark/24bpp OCR, transparent white/black 12345, NoText retry, bitmap ownership)";
            }
        }
    }
}


