// 찰칵 설치 프로그램
// 찰칵.exe를 리소스로 품고 있다가 이 계정에만 설치한다. 관리자 권한이 필요 없다.
//   찰칵 설치.exe                                 설치 창
//   찰칵 설치.exe /silent [/desktop] [/autostart] 묻지 않고 설치
//   uninstall.exe [/uninstall] [/silent]          제거 (설정 > 앱에서 제거할 때 실행됨)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Chalkak;

[assembly: AssemblyTitle("Chalkak Setup (찰칵 설치)")]
[assembly: AssemblyProduct("Chalkak (찰칵)")]
[assembly: AssemblyDescription("Chalkak Setup - installs Chalkak for the current user")]
[assembly: AssemblyCompany("shrimpdev")]
[assembly: AssemblyCopyright("Copyright © 2026 shrimpdev. GPL-3.0-only.")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

namespace ChalkakSetup
{
    // Use the Unicode shell-link API for both the link filename and its target.
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink { }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, IntPtr findData, uint flags);
        void GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int count);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int count);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int count);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetHotkey(out short key);
        void SetHotkey(short key);
        void GetShowCmd(out int cmd);
        void SetShowCmd(int cmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(IntPtr hwnd, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }

    sealed class SetupFault : IOException
    {
        public readonly int Code;
        public SetupFault(int code, string message) : base(message) { Code = code; }
    }

    static class Installer
    {
        const string ExeName = "찰칵";
        const string Id = "Chalkak";
        public const string DisplayName = "Chalkak (찰칵)";
        static readonly string[] AllLinkNames = { DisplayName, ExeName, Id };
#if SETUP_VERIFY
        static readonly string UninstallKey = SetupTest.Keys + @"\Uninstall\Chalkak";
        static readonly string RunKey = SetupTest.Keys + @"\Run";
        static readonly string PendingCleanupKey = SetupTest.Keys + @"\PendingCleanup";
#else
        const string PendingCleanupKey = @"Software\Chalkak\PendingCleanup";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Id;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
#endif

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
        delegate bool EnumWindowProc(IntPtr hwnd, IntPtr param);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowProc callback, IntPtr param);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);

        public static string Version
        {
            get
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                return v.Major + "." + v.Minor + "." + v.Build;
            }
        }

        public static string Dir
        {
            get
            {
                return Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", Id);
            }
        }

        public static string ExePath { get { return Path.Combine(Dir, ExeName + ".exe"); } }
        static string UninstallerPath { get { return Path.Combine(Dir, "uninstall.exe"); } }

        static string SettingsDir
        {
            get { return Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), Id); }
        }

        static string SettingsPath { get { return Path.Combine(SettingsDir, "settings.txt"); } }
        static string Folder(Environment.SpecialFolder folder)
        {
#if SETUP_VERIFY
            string path = Path.Combine(SetupTest.Root, folder.ToString());
#else
            string path = Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
#endif
            if (!Path.IsPathRooted(path)) throw new DirectoryNotFoundException(folder.ToString());
            return path;
        }

        static string StartMenuDir { get { return Folder(Environment.SpecialFolder.Programs); } }
        static string DesktopDir { get { return Folder(Environment.SpecialFolder.DesktopDirectory); } }
        static string LinkPath(string dir, string name) { return Path.Combine(dir, name + ".lnk"); }

        public static string ReadSetting(string key)
        {
            try
            {
                if (!File.Exists(SettingsPath)) return null;
                foreach (string line in File.ReadAllLines(SettingsPath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0 && line.Substring(0, i).Trim() == key)
                        return line.Substring(i + 1).Trim();
                }
            }
            catch { }
            return null;
        }

        // 본체와 같은 규칙: settings.txt의 dir=, 없으면 사진\찰칵 → 사진\Chalkak → 언어별 기본
        public static string SaveFolder()
        {
            return CaptureFolder.Resolve(ReadSetting("dir"));
        }

        public static bool HasDesktopShortcut()
        {
            if (!SafeShortcutFolder(DesktopDir)) return false;
            foreach (string name in AllLinkNames)
                if (IsAppLink(LinkPath(DesktopDir, name))) return true;
            return false;
        }

        static bool IsAppCommand(object command)
        {
            string value = command as string;
            return SamePath(value, ExePath) || SamePath(value, "\"" + ExePath + "\"");
        }

        public static bool HasAutostart()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && IsAppCommand(k.GetValue(Id));
        }

        sealed class Changes
        {
            readonly Stack<Action> undo = new Stack<Action>();
            readonly Dictionary<string, string> retired = new Dictionary<string, string>();
            readonly List<RegistryKey> keys = new List<RegistryKey>();

            public static void Apply(Action<Changes> operation)
            {
                Changes changes = new Changes();
                try
                {
                    try { operation(changes); }
                    catch (Exception original)
                    {
                        List<Exception> errors = new List<Exception> { original };
                        while (changes.undo.Count != 0)
                        {
                            try { changes.undo.Pop()(); }
                            catch (Exception failure) { errors.Add(failure); }
                        }
                        if (errors.Count > 1) throw new AggregateException(errors);
                        throw;
                    }
                    foreach (KeyValuePair<string, string> backup in changes.retired)
                        DiscardTemp(backup.Key, backup.Value);
                }
                finally { foreach (RegistryKey key in changes.keys) key.Dispose(); }
            }

            public void EnsureDirectory(string dir)
            {
                if (Directory.Exists(dir)) return;
                string parent = Path.GetDirectoryName(dir);
                if (parent != null) EnsureDirectory(parent);
                Directory.CreateDirectory(dir);
                undo.Push(delegate {
                    if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
                });
            }

            public RegistryKey WritableKey(string path)
            {
                RegistryKey key = Registry.CurrentUser.OpenSubKey(path, true);
                if (key == null)
                {
                    key = Registry.CurrentUser.CreateSubKey(path);
                    undo.Push(delegate {
                        if (key.ValueCount == 0 && key.SubKeyCount == 0)
                            Registry.CurrentUser.DeleteSubKey(path, false);
                    });
                }
                keys.Add(key);
                return key;
            }

            public void Write(RegistryKey key, string name, object value, RegistryValueKind kind)
            {
                object previous = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                RegistryValueKind oldKind = previous == null ? RegistryValueKind.Unknown : key.GetValueKind(name);
                if (object.Equals(previous, value) && (value == null || kind == oldKind)) return;
                if (value == null) key.DeleteValue(name, false);
                else key.SetValue(name, value, kind);
                undo.Push(delegate {
                    if (previous == null) key.DeleteValue(name, false);
                    else key.SetValue(name, previous, oldKind);
                });
            }

            public void Retire(string path, string backup, bool deleteAtCommit)
            {
                FileAttributes attributes = File.GetAttributes(path);
                if ((attributes & (FileAttributes.ReadOnly | FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new SetupFault(183, L.F("setup_occupied", path));
                string identity = deleteAtCommit ? ReadTempIdentity(path) : null;
                File.Move(path, backup);
                undo.Push(delegate { File.Move(backup, path); });
                if (identity != null) retired.Add(backup, identity);
            }

            public void PublishLink(string temp, string path)
            {
                File.Move(temp, path);
                undo.Push(delegate { if (IsAppLink(path)) File.Delete(path); });
            }
        }

        static void SetAutostart(Changes changes, bool enable)
        {
            using (RegistryKey existing = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                object value = existing == null ? null : existing.GetValue(Id);
                if (value != null && !IsAppCommand(value) && enable)
                    throw new SetupFault(183, L.F("setup_occupied", RunKey + "\\" + Id));
                if (!enable && !IsAppCommand(value)) return;
            }
            changes.Write(changes.WritableKey(RunKey), Id, enable ? "\"" + ExePath + "\"" : null,
                RegistryValueKind.String);
        }

        static bool SamePath(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        public static string InstalledVersion()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKey))
            {
                string raw = k == null ? null : k.GetValue("DisplayVersion") as string;
                System.Version value;
                if (!System.Version.TryParse(raw, out value)) return "";
                return new System.Version(value.Major, value.Minor, Math.Max(0, value.Build),
                    Math.Max(0, value.Revision)).ToString(value.Revision > 0 ? 4 : 3);
            }
        }

        public static void BlockDowngrade()
        {
            System.Version installed;
            if (System.Version.TryParse(InstalledVersion(), out installed) &&
                installed > Assembly.GetExecutingAssembly().GetName().Version)
                throw new SetupFault(1638, L.T("setup_newer"));
        }

        static void RejectReparse(string path)
        {
            for (; !string.IsNullOrEmpty(path); path = Path.GetDirectoryName(path))
            {
                try
                {
                    if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                        throw new SetupFault(183, L.F("setup_occupied", path));
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
        }

        static bool HasOwnedRegistration()
        {
            RejectReparse(ExePath);
            RejectReparse(UninstallerPath);
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKey))
            {
                if (k != null && (k.ValueCount != 0 || k.SubKeyCount != 0))
                {
                    string location = k.GetValue("InstallLocation") as string;
                    if (SamePath(location, Dir)) return true;
                    if (location == null && SamePath(k.GetValue("UninstallString") as string,
                        "\"" + UninstallerPath + "\" /uninstall")) return true;
                    throw new SetupFault(183, L.F("setup_occupied", UninstallKey));
                }
            }
            foreach (string path in new string[] { ExePath, UninstallerPath })
            {
                try { File.GetAttributes(path); }
                catch (FileNotFoundException) { continue; }
                catch (DirectoryNotFoundException) { continue; }
                throw new SetupFault(183, L.F("setup_occupied", path));
            }
            return false;
        }

        static void StopApp()
        {
            int session;
            using (Process self = Process.GetCurrentProcess()) session = self.SessionId;
            Process[] matches = Process.GetProcessesByName(ExeName);
            try
            {
                foreach (Process p in matches)
                {
                    try
                    {
                        if (p.SessionId != session || !SamePath(p.MainModule.FileName, ExePath)) continue;
                    }
                    catch (InvalidOperationException) { continue; } // Already exited.
                    catch (System.ComponentModel.Win32Exception) { continue; } // Cannot verify ownership.

                    int msg = RegisterWindowMessage("Chalkak.Quit");
                    EnumWindows(delegate(IntPtr hwnd, IntPtr unused) {
                        uint pid;
                        GetWindowThreadProcessId(hwnd, out pid);
                        if (pid == p.Id) PostMessage(hwnd, msg, IntPtr.Zero, IntPtr.Zero);
                        return true;
                    }, IntPtr.Zero);
                    if (!p.WaitForExit(5000)) throw new SetupFault(1460, L.T("setup_close_app"));
                }
            }
            finally { foreach (Process p in matches) p.Dispose(); }
        }

        static void ReplaceFile(string src, string dst, string backup)
        {
            for (int i = 0; ; i++)
            {
                try
                {
                    if (File.Exists(dst)) File.Replace(src, dst, backup);
                    else File.Move(src, dst);
                    return;
                }
                catch (IOException) { if (i >= 9) throw; }
                catch (UnauthorizedAccessException) { if (i >= 9) throw; }
                Thread.Sleep(200);
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern uint GetLongPathNameW(string shortPath, StringBuilder longPath, int capacity);

        static string ExpandLocalName(string path)
        {
            // Never resolve an untrusted UNC, device or relative shell target.
            if (path.Length < 3 || path[1] != ':' || path[2] != '\\' ||
                !string.Equals(Path.GetPathRoot(ExePath), path.Substring(0, 3), StringComparison.OrdinalIgnoreCase))
                return path;
            StringBuilder value = new StringBuilder(32768);
            uint size = GetLongPathNameW(path, value, value.Capacity);
            return size > 0 && size < value.Capacity ? value.ToString() : path;
        }

        static bool IsAppLink(string path)
        {
            if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return false;
            IShellLinkW link = (IShellLinkW)new ShellLink();
            try
            {
                ((IPersistFile)link).Load(path, 0);
                StringBuilder value = new StringBuilder(32768);
                link.GetPath(value, value.Capacity, IntPtr.Zero, 4); // SLGP_RAWPATH, no target resolution.
                if (!SamePath(value.ToString(), ExePath) &&
                    !SamePath(ExpandLocalName(value.ToString()), ExpandLocalName(ExePath))) return false;
                value.Length = 0;
                link.GetArguments(value, value.Capacity);
                return value.Length == 0;
            }
            catch (COMException ex)
            {
                // The shell returns E_FAIL or STG_E_INVALIDHEADER for malformed link data.
                if (ex.ErrorCode != unchecked((int)0x80004005) && ex.ErrorCode != unchecked((int)0x800300FB)) throw;
                return false;
            }
            catch (FileNotFoundException) { return false; }
            finally { Marshal.FinalReleaseComObject(link); }
        }

        static void DeleteAppLinks(Changes changes, string dir, bool keepDisplayName)
        {
            if (!SafeShortcutFolder(dir)) return;
            foreach (string name in AllLinkNames)
            {
                if (keepDisplayName && name == DisplayName) continue;
                string path = LinkPath(dir, name);
                if (IsAppLink(path))
                    changes.Retire(path, Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp"), true);
            }
        }

        // A redirected folder is not ours to clean up. Only a requested write must fail.
        static bool SafeShortcutFolder(string dir)
        {
            try { RejectReparse(dir); return true; }
            catch (SetupFault) { return false; }
        }

        static bool NeedsShortcut(string dir)
        {
            RejectReparse(dir);
            string path = LinkPath(dir, DisplayName);
            if (IsAppLink(path)) return false;
            if (File.Exists(path) || Directory.Exists(path)) throw new SetupFault(183, L.F("setup_occupied", path));
            return true;
        }

        static void EnsureShortcut(Changes changes, string dir)
        {
            if (!NeedsShortcut(dir)) return;
            changes.EnsureDirectory(dir);
            string temp = LinkPath(dir, Guid.NewGuid().ToString("N"));
            string identity = null;
            try
            {
                IShellLinkW link = (IShellLinkW)new ShellLink();
                try
                {
                    link.SetPath(ExePath);
                    link.SetWorkingDirectory(Dir);
                    link.SetDescription(L.T("shortcut_desc"));
                    ((IPersistFile)link).Save(temp, true);
                }
                finally { Marshal.FinalReleaseComObject(link); }
                identity = ReadTempIdentity(temp);
                if (!IsAppLink(temp)) throw new IOException(L.F("setup_link_failed", dir));
                changes.PublishLink(temp, LinkPath(dir, DisplayName));
                temp = null;
            }
            finally
            {
                if (temp != null && identity != null) TryDiscardRecordedTemp(temp, identity);
            }
        }

        static string NewTempPath()
        {
            return Path.Combine(Dir, Guid.NewGuid().ToString("N") + ".tmp");
        }

        static string StageFile(Stream source, out string identity)
        {
            string temp = NewTempPath();
            SafeFileHandle original = null;
            try
            {
                using (FileStream output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                {
                    // Pin the created file while the writer is exclusive. Read its final timestamps after close.
                    original = OpenTempMetadata(temp);
                    source.CopyTo(output);
                }
                identity = TempIdentity(original);
                return temp;
            }
            catch
            {
                if (original != null) DiscardTemp(temp, TempIdentity(original));
                throw;
            }
            finally { if (original != null) original.Dispose(); }
        }

        static void InstallImages(Stream app)
        {
            string appIdentity, setupIdentity = null;
            string stagedApp = StageFile(app, out appIdentity);
            string stagedSetup = null;
            string backup = NewTempPath();
            try
            {
                if (!SamePath(Application.ExecutablePath, UninstallerPath))
                    using (Stream self = File.OpenRead(Application.ExecutablePath))
                        stagedSetup = StageFile(self, out setupIdentity);

                string backupIdentity = ReadTempIdentity(ExePath);
                ReplaceFile(stagedApp, ExePath, backup);
                stagedApp = null;
                try
                {
                    if (stagedSetup != null)
                    {
                        ReplaceFile(stagedSetup, UninstallerPath, null);
                        stagedSetup = null;
                    }
                }
                catch
                {
                    // Keep the backup on disk if the old image itself cannot be restored.
                    if (File.Exists(backup)) ReplaceFile(backup, ExePath, null);
                    else File.Delete(ExePath);
                    throw;
                }
                DiscardTemp(backup, backupIdentity);
            }
            finally
            {
                if (stagedApp != null) DiscardTemp(stagedApp, appIdentity);
                if (stagedSetup != null) DiscardTemp(stagedSetup, setupIdentity);
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string path, uint access, FileShare share, IntPtr security,
            FileMode mode, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetFileInformationByHandle(SafeFileHandle file, int infoClass, ref byte disposition, uint size);

        const uint OpenReparsePoint = 0x00200000;

        [StructLayout(LayoutKind.Sequential)]
        struct FileInformation
        {
            public uint Attributes, CreationLow, CreationHigh, AccessLow, AccessHigh, WriteLow, WriteHigh;
            public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileInformation info);

        static string TempIdentity(SafeFileHandle file)
        {
            FileInformation info;
            if (file.IsInvalid || !GetFileInformationByHandle(file, out info) ||
                (info.Attributes & (uint)(FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0 ||
                (info.IndexHigh == 0 && info.IndexLow == 0)) return null;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0:X8}{1:X8}{2:X8}-{3:X8}{4:X8}-{5:X8}{6:X8}-{7:X8}{8:X8}",
                info.Volume, info.IndexHigh, info.IndexLow, info.CreationHigh, info.CreationLow,
                info.WriteHigh, info.WriteLow, info.SizeHigh, info.SizeLow);
        }

        static SafeFileHandle OpenTempMetadata(string path)
        {
            return CreateFile(path, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero,
                FileMode.Open, OpenReparsePoint, IntPtr.Zero);
        }

        static string ReadTempIdentity(string path)
        {
            using (SafeFileHandle file = OpenTempMetadata(path)) return TempIdentity(file);
        }

        // Immediate cleanup and retries both verify and delete through the same handle.
        static void DiscardTemp(string path, string identity)
        {
            if (identity == null) return;
            try
            {
                if (TryDiscardRecordedTemp(path, identity)) return;
                using (RegistryKey pending = Registry.CurrentUser.CreateSubKey(PendingCleanupKey))
                    pending.SetValue(path, identity, RegistryValueKind.String);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
        }

        static bool IsGeneratedTempPath(string path)
        {
            // Match the exact directory and generated basename before opening anything.
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) return false;
            int slash = path.LastIndexOf('\\');
            if (slash <= 0) return false;
            string fileName = path.Substring(slash + 1);
            string name = fileName.Substring(0, fileName.Length - ".tmp".Length);
            bool retiredInstaller = name.StartsWith("Chalkak-", StringComparison.Ordinal);
            if (retiredInstaller) name = name.Substring("Chalkak-".Length);
            Guid id;
            if (!Guid.TryParseExact(name, "N", out id) || !SamePath(name, id.ToString("N"))) return false;
            if (retiredInstaller) return SamePath(path, Path.Combine(Path.GetDirectoryName(Dir), fileName));
            return SamePath(path, Path.Combine(Dir, fileName)) || SamePath(path, Path.Combine(StartMenuDir, fileName)) ||
                SamePath(path, Path.Combine(DesktopDir, fileName));
        }

        // Return true when this receipt can be removed (deleted, already gone, or replaced).
        static bool TryDiscardRecordedTemp(string path, string expected)
        {
            RejectReparse(Path.GetDirectoryName(path));
            using (SafeFileHandle file = CreateFile(path, 0x80010000, FileShare.Read, IntPtr.Zero,
                FileMode.Open, OpenReparsePoint, IntPtr.Zero))
            {
                if (file.IsInvalid)
                {
                    int error = Marshal.GetLastWin32Error();
                    return error == 2 || error == 3;
                }
                string identity = TempIdentity(file);
                if (identity == null) return false;
                if (identity != expected) return true;
                byte delete = 1;
                return SetFileInformationByHandle(file, 4, ref delete, 1);
            }
        }

        static void RetryDiscardedTemps()
        {
            try
            {
                using (RegistryKey pending = Registry.CurrentUser.OpenSubKey(PendingCleanupKey, true))
                {
                    if (pending == null) return;
                    foreach (string path in pending.GetValueNames())
                    {
                        try
                        {
                            if (IsGeneratedTempPath(path) && pending.GetValueKind(path) == RegistryValueKind.String)
                            {
                                string identity = pending.GetValue(path, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                                if (identity != null && System.Text.RegularExpressions.Regex.IsMatch(identity,
                                    @"\A[0-9A-F]{24}(-[0-9A-F]{16}){3}\z") && !TryDiscardRecordedTemp(path, identity))
                                    continue;
                            }
                            pending.DeleteValue(path, false);
                        }
                        catch (IOException) { }
                        catch (ArgumentException) { }
                        catch (UnauthorizedAccessException) { }
                        catch (System.Security.SecurityException) { }
                    }
                }
            }
            catch (ArgumentException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
        }

        static void CleanRetiredCopies()
        {
            // 1.1.1 had no cleanup manifest. Accept only its exact filename format and a byte-identical
            // installer. Mark the verified handle for deletion so a later path replacement is safe.
            string parent = Path.GetDirectoryName(Dir);
            if (!Directory.Exists(parent)) return;
            string reference = File.Exists(UninstallerPath) ? UninstallerPath : Application.ExecutablePath;
            try
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream original = File.OpenRead(reference))
                {
                    byte[] expected = null;
                    foreach (string path in Directory.EnumerateFiles(parent, "Chalkak-*.tmp"))
                    {
                        string stem = Path.GetFileNameWithoutExtension(path);
                        Guid id;
                        if (!stem.StartsWith("Chalkak-", StringComparison.OrdinalIgnoreCase) ||
                            !Guid.TryParseExact(stem.Substring(8), "N", out id) ||
                            !SamePath(Path.GetFileName(path), "Chalkak-" + id.ToString("N") + ".tmp")) continue;
                        // GENERIC_READ | DELETE, FILE_FLAG_OPEN_REPARSE_POINT. Never follow a link.
                        using (SafeFileHandle h = CreateFile(path, 0x80010000, FileShare.Read, IntPtr.Zero,
                            FileMode.Open, 0x00200000, IntPtr.Zero))
                        {
                            if (h.IsInvalid) continue;
                            try
                            {
                                using (FileStream copy = new FileStream(h, FileAccess.Read))
                                {
                                    if (copy.Length != original.Length) continue;
                                    if (expected == null) expected = sha.ComputeHash(original);
                                    if (!System.Linq.Enumerable.SequenceEqual(expected, sha.ComputeHash(copy))) continue;
                                    byte delete = 1;
                                    SetFileInformationByHandle(h, 4, ref delete, 1); // FileDispositionInfo
                                }
                            }
                            catch (IOException) { } // A running or unreadable copy can be retried later.
                        }
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static void VerifyApp(Stream image)
        {
            using (Stream expected = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.sha256"))
            using (SHA256 sha = SHA256.Create())
            {
                if (image == null || image.Length == 0 || expected == null ||
                    BitConverter.ToString(sha.ComputeHash(image)).Replace("-", "") !=
                        new StreamReader(expected, Encoding.ASCII).ReadToEnd())
                    throw new SetupFault(13, L.T("setup_missing"));
                image.Position = 0;
            }
        }

        static void SetOptions(Changes changes, bool desktop, bool autostart)
        {
            SetAutostart(changes, autostart);
            EnsureShortcut(changes, StartMenuDir);
            if (desktop) EnsureShortcut(changes, DesktopDir);
            DeleteAppLinks(changes, StartMenuDir, true);
            DeleteAppLinks(changes, DesktopDir, desktop);
        }

        static FileStream OpenInstalledApp()
        {
            if (!HasOwnedRegistration() || InstalledVersion() != Version)
                throw new SetupFault(183, L.F("setup_occupied", Dir));
            FileStream app = File.Open(ExePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            try { VerifyApp(app); return app; }
            catch { app.Dispose(); throw; }
        }

        public static void Launch()
        {
            using (OpenInstalledApp())
            using (Process child = Process.Start(new ProcessStartInfo(ExePath) {
                WorkingDirectory = Dir, UseShellExecute = false
            }))
                if (child == null) throw new IOException(L.T("setup_launch_error"));
        }

        public static void ApplyOptions(bool desktop, bool autostart)
        {
            BlockDowngrade();
            using (OpenInstalledApp())
            {
                try { Changes.Apply(delegate(Changes changes) { SetOptions(changes, desktop, autostart); }); }
                catch (Exception ex) { throw new SetupFault(1601, ex.Message); }
            }
        }

        public static void Install(bool desktop, bool autostart, Action optionsStage = null)
        {
            BlockDowngrade();
            using (Stream src = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
            {
                VerifyApp(src);
                HasOwnedRegistration();
                // Silent and fallback installs keep a single transaction. The wizard can separately
                // retry the last stage, under the same SID mutex, after committing both images.
                Changes.Apply(delegate(Changes changes) {
                    RegistryKey k = changes.WritableKey(UninstallKey);
                    changes.Write(k, "InstallLocation", Dir, RegistryValueKind.String);
                    changes.Write(k, "DisplayName", DisplayName, RegistryValueKind.String);
                    changes.Write(k, "DisplayVersion", Version, RegistryValueKind.String);
                    changes.Write(k, "Publisher", "shrimpdev", RegistryValueKind.String);
                    changes.Write(k, "URLInfoAbout", "https://shrimpdev.win/en/programs/chalkak/", RegistryValueKind.String);
                    changes.Write(k, "DisplayIcon", ExePath, RegistryValueKind.String);
                    changes.Write(k, "UninstallString", "\"" + UninstallerPath + "\" /uninstall", RegistryValueKind.String);
                    changes.Write(k, "QuietUninstallString", "\"" + UninstallerPath + "\" /uninstall /silent", RegistryValueKind.String);
                    changes.Write(k, "NoModify", 1, RegistryValueKind.DWord);
                    changes.Write(k, "NoRepair", 1, RegistryValueKind.DWord);
                    long kb = (src.Length + new FileInfo(Application.ExecutablePath).Length) / 1024;
                    changes.Write(k, "EstimatedSize", (int)kb, RegistryValueKind.DWord);

                    changes.EnsureDirectory(Dir);
                    if (optionsStage == null) SetOptions(changes, desktop, autostart);
                    CleanRetiredCopies();
                    StopApp();
                    InstallImages(src);
                });
                if (optionsStage != null)
                {
                    optionsStage();
                    ApplyOptions(desktop, autostart);
                }
            }
        }

        // Keep the write end open until this process exits, including while its final dialog is open.
        static Process cleanupProcess;

        static void PrepareImageRemoval(string retired)
        {
            string command = "echo READY&set /p waitForExit=>nul&" +
                "for /l %i in (1,1,15) do (del /q \"!ChalkakRetiredImage!\" 2>nul & " +
                "if exist \"!ChalkakRetiredImage!\" (.\\ping.exe -n 2 127.0.0.1 >nul) else (exit /b 0))";
            ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                "/d /e:on /q /v:on /c " + command);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = Environment.SystemDirectory;
            // Delayed expansion passes the literal path after cmd has parsed shell metacharacters.
            psi.EnvironmentVariables["ChalkakRetiredImage"] = retired;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            cleanupProcess = Process.Start(psi);
            try
            {
                var ready = cleanupProcess.StandardOutput.ReadLineAsync();
                if (!ready.Wait(5000)) throw new TimeoutException(psi.FileName);
                if (ready.Result != "READY" || cleanupProcess.HasExited)
                    throw new IOException(psi.FileName + " — " + new System.ComponentModel.Win32Exception(1067).Message);
            }
            catch
            {
                CloseCleanupPipe();
                throw;
            }
        }

        static void CloseCleanupPipe()
        {
            if (cleanupProcess == null) return;
            cleanupProcess.StandardInput.Close();
            cleanupProcess.Dispose();
            cleanupProcess = null;
        }

        static void CheckExclusiveAccess(string path)
        {
            try { using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None)) { } }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }

        public static void Uninstall()
        {
            if (!HasOwnedRegistration()) return;
            bool runningSelf = SamePath(Application.ExecutablePath, UninstallerPath);
            string retired = Path.Combine(Path.GetDirectoryName(Dir), "Chalkak-" + Guid.NewGuid().ToString("N") + ".tmp");
            if (!runningSelf) CheckExclusiveAccess(UninstallerPath);
            if (runningSelf) PrepareImageRemoval(retired);
            try
            {
                StopApp();
                CheckExclusiveAccess(ExePath);
                CleanRetiredCopies();
                Changes.Apply(delegate(Changes changes) {
                    SetAutostart(changes, false);
                    DeleteAppLinks(changes, StartMenuDir, false);
                    DeleteAppLinks(changes, DesktopDir, false);
                    if (File.Exists(ExePath)) changes.Retire(ExePath, NewTempPath(), true);
                    if (File.Exists(UninstallerPath)) changes.Retire(UninstallerPath, retired, !runningSelf);
                    Registry.CurrentUser.DeleteSubKey(UninstallKey, false);
                });
                try
                {
                    if (Directory.Exists(Dir) && Directory.GetFileSystemEntries(Dir).Length == 0)
                        Directory.Delete(Dir);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            catch
            {
                CloseCleanupPipe();
                throw;
            }
        }

        public static void WithSetupLock(Action operation)
        {
            string name;
            using (WindowsIdentity user = WindowsIdentity.GetCurrent())
                name = @"Global\Chalkak.Setup." + user.User.Value;
#if SETUP_VERIFY
            name += "." + Path.GetFileName(SetupTest.Root);
#endif
            using (Mutex mutex = new Mutex(false, name))
            {
                try { if (!mutex.WaitOne(0)) throw new SetupFault(1618, L.T("setup_busy")); }
                catch (AbandonedMutexException) { } // We now own it and can retry the interrupted operation.
                try { RetryDiscardedTemps(); operation(); }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }

    sealed class SetupForm : Form
    {
        static readonly Color Paper = Color.FromArgb(0xF7, 0xF6, 0xF3);
        static readonly Color Ink = Color.FromArgb(0x1F, 0x1E, 0x1C);
        static readonly Color Muted = Color.FromArgb(0x66, 0x63, 0x5C);

        readonly Font fBase, fTitle, fBtn;
        readonly Label title = new Label();
        readonly Label body = new Label();
        readonly Label where = new Label();
        readonly CheckBox desktop = new CheckBox();
        readonly CheckBox autostart = new CheckBox();
        readonly Button go = new Button();
        bool done;
        public int ExitCode { get; private set; }

        public SetupForm(bool? optDesktop = null, bool? optAutostart = null)
        {
            ExitCode = 1;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = L.T("setup_title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(380, 262);
            BackColor = Paper;
            ForeColor = Ink;
            fBase = new Font(L.FontName, 9.5f);
            fTitle = new Font(L.FontName, 17f, FontStyle.Bold);
            fBtn = new Font(L.FontName, 10f, FontStyle.Bold);
            Font = fBase;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            title.Text = L.T("app");
            title.Font = fTitle;
            title.SetBounds(22, 20, 336, 36);

            body.Text = L.T("setup_body");
            body.SetBounds(24, 62, 332, 42);

            where.ForeColor = Muted;
            where.AutoEllipsis = true;
            where.Text = Installer.Dir;
            where.SetBounds(24, 106, 332, 20);

            desktop.Text = L.T("setup_desktop");
            desktop.Checked = optDesktop ?? Installer.HasDesktopShortcut();
            desktop.SetBounds(24, 140, 332, 24);
            autostart.Text = L.T("setup_autostart");
            autostart.Checked = optAutostart ?? Installer.HasAutostart();
            autostart.SetBounds(24, 166, 332, 24);

            string installed = Installer.InstalledVersion();
            go.Text = L.T(installed == "" ? "setup_install" : installed == Installer.Version ?
                "setup_reinstall" : "setup_update");
            go.FlatStyle = FlatStyle.Flat;
            go.FlatAppearance.BorderSize = 0;
            go.BackColor = Ink;
            go.ForeColor = Paper;
            go.Font = fBtn;
            go.SetBounds(24, 206, 332, 38);
            go.Click += delegate { OnGo(); };

            Controls.AddRange(new Control[] { title, body, where, desktop, autostart, go });
            AcceptButton = go;
            ResumeLayout(false);
        }

        int S(int v)
        {
            float scale = CurrentAutoScaleDimensions.Width / 96f;
            if (scale <= 0f) scale = 1f;
            return (int)Math.Round(v * scale);
        }

        void LayoutControls()
        {
            int pad = S(24);
            int w = ClientSize.Width - pad * 2;
            int titleW = ClientSize.Width - S(44);
            int titleH = Math.Max(S(36), title.GetPreferredSize(new Size(titleW, 0)).Height + S(2));
            title.SetBounds(S(22), S(20), titleW, titleH);

            int y = title.Bottom + S(6);
            int bodyH = Math.Max(S(42), body.GetPreferredSize(new Size(w, 0)).Height + S(4));
            body.SetBounds(pad, y, w, bodyH);

            y = body.Bottom + S(4);
            int whereH = Math.Max(S(20), fBase.Height + S(2));
            where.SetBounds(pad, y, w, whereH);

            y = where.Bottom + S(14);
            int btnH = S(38);
            if (!done)
            {
                int dh = Math.Max(S(24), desktop.GetPreferredSize(new Size(w, 0)).Height + S(2));
                desktop.SetBounds(pad, y, w, dh);
                y = desktop.Bottom + S(2);

                int ah = Math.Max(S(24), autostart.GetPreferredSize(new Size(w, 0)).Height + S(2));
                autostart.SetBounds(pad, y, w, ah);
                y = autostart.Bottom + S(16);

                go.SetBounds(pad, y, w, btnH);
                ClientSize = new Size(ClientSize.Width, go.Bottom + S(18));
            }
            else
            {
                int goY = Math.Max(go.Top, y + S(6));
                go.SetBounds(pad, goY, w, btnH);
                int needH = go.Bottom + S(18);
                if (needH > ClientSize.Height) ClientSize = new Size(ClientSize.Width, needH);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            LayoutControls();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && go.Enabled) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                fBase.Dispose();
                fTitle.Dispose();
                fBtn.Dispose();
            }
        }

        internal void ShowDone()
        {
            done = true;
            body.Text = L.F("setup_done", Installer.DisplayName);
            desktop.Visible = autostart.Visible = false;
            go.Text = L.T("setup_run");
            LayoutControls();
        }

        void OnGo()
        {
            if (done)
            {
                try
                {
                    Installer.WithSetupLock(Installer.Launch);
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, L.T("setup_run"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }
            go.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                Installer.WithSetupLock(delegate { Installer.Install(desktop.Checked, autostart.Checked); });
                ExitCode = 0;
                ShowDone();
            }
            catch (Exception ex)
            {
                SetupFault failure = ex as SetupFault;
                ExitCode = failure == null ? 2 : failure.Code;
                MessageBox.Show(this, L.T("setup_failed") + "\n\n" + ex.Message, L.T("setup_title"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            go.Enabled = true;
            Cursor = Cursors.Default;
        }
    }

    static class Program
    {
        [DllImport("kernel32.dll")] static extern bool SetDefaultDllDirectories(uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern bool SetDllDirectoryW(string path);

        // Only the verified wrapper consumes this fixed ASCII protocol. No paths or arbitrary
        // strings are accepted. Closing its progress pipe must not interrupt a transaction.
        static void Signal(string value)
        {
            try
            {
                byte[] bytes = Encoding.ASCII.GetBytes(value + "\n");
                Stream output = Console.OpenStandardOutput();
                output.Write(bytes, 0, bytes.Length);
                output.Flush();
            }
            catch (IOException) { }
        }

        [STAThread]
        static int Main(string[] args)
        {
            if (!SetDefaultDllDirectories(0x1000) || !SetDllDirectoryW("")) return 1603;
            L.Use(Installer.ReadSetting("lang"));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

#if DEBUG
            if (args.Length >= 2 && (args[0] == "/render" || args[0] == "/render-done"))
            {
                if (args.Length >= 3) L.Use(args[2]);
                using (SetupForm f = new SetupForm())
                {
                    f.Show();
                    if (args[0] == "/render-done") f.ShowDone();
                    Application.DoEvents();
                    string outDir = Path.GetDirectoryName(args[1]);
                    if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);
                    using (Bitmap b = new Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height));
                        b.Save(args[1]);
                    }
                }
                return 0;
            }
#endif
            bool silent = false, modern = false;
            bool uninstall = string.Equals(Path.GetFileName(Application.ExecutablePath),
                "uninstall.exe", StringComparison.OrdinalIgnoreCase);
            bool? optDesktop = null, optAutostart = null;
            string action = null;
            foreach (string argument in args)
            {
                string a = argument.ToLowerInvariant();
                switch (a)
                {
                    case "/s": case "/silent": case "--silent": silent = true; break;
                    case "/uninstall": uninstall = true; break;
                    case "/desktop": case "/desktop=1": case "/desktop=0":
                        if (optDesktop.HasValue) return 87;
                        optDesktop = a != "/desktop=0"; break;
                    case "/autostart": case "/autostart=1": case "/autostart=0":
                        if (optAutostart.HasValue) return 87;
                        optAutostart = a != "/autostart=0"; break;
                    case "/modern": modern = true; break;
                    case "/inspect": case "/retryoptions": case "/launch":
                        if (action != null) return 87;
                        action = a; break;
                    default: return 87;
                }
            }
            bool hasOptions = optDesktop.HasValue || optAutostart.HasValue;
            if ((uninstall && hasOptions) || (action != null && !modern) ||
                (modern && (!silent || uninstall || ((action == "/inspect" || action == "/launch")
                    ? hasOptions : !(optDesktop.HasValue && optAutostart.HasValue))))) return 87;

            try
            {
                if (uninstall)
                {
                    if (!silent && MessageBox.Show(L.F("uninstall_confirm", Installer.SaveFolder()), L.T("uninstall_title"),
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 1;
                    Installer.WithSetupLock(Installer.Uninstall);
                    if (!silent) MessageBox.Show(L.T("uninstall_done"), L.T("uninstall_title"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }
                if (action == "/inspect")
                {
                    Signal(string.Join("|", new string[] { L.Codes[L.Index], Installer.InstalledVersion(),
                        Installer.HasDesktopShortcut() ? "1" : "0", Installer.HasAutostart() ? "1" : "0" }));
                    return 0;
                }
                if (silent)
                {
                    Installer.WithSetupLock(delegate {
                        if (action == "/launch") { Installer.Launch(); return; }
                        bool desktop = optDesktop ?? Installer.HasDesktopShortcut();
                        bool autostart = optAutostart ?? Installer.HasAutostart();
                        if (action == "/retryoptions") Installer.ApplyOptions(desktop, autostart);
                        else Installer.Install(desktop, autostart,
                            modern ? new Action(delegate { Signal("options"); }) : null);
                    });
                    return 0;
                }
                Installer.BlockDowngrade();
                using (SetupForm form = new SetupForm(optDesktop, optAutostart))
                {
#if SETUP_VERIFY
                    SetupTest.CloseOnShow(form);
#endif
                    Application.Run(form);
                    return form.ExitCode;
                }
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show(ex.Message, L.T("app"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                SetupFault failure = ex as SetupFault;
                return failure == null ? 2 : failure.Code;
            }
        }
    }
}
