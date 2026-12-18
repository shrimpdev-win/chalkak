using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace ChalkakChecks
{
    public static class Pe
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
        [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);
        [DllImport("kernel32.dll")] static extern IntPtr LoadResource(IntPtr module, IntPtr info);
        [DllImport("kernel32.dll")] static extern uint SizeofResource(IntPtr module, IntPtr info);
        [DllImport("kernel32.dll")] static extern IntPtr LockResource(IntPtr resource);

        static bool Contains(byte[] image, byte[] value)
        {
            if (value.Length == 0) return false;
            for (int i = 0; i <= image.Length - value.Length; i++)
            {
                if (image[i] != value[0]) continue;
                int j = 1;
                while (j < value.Length && image[i + j] == value[j]) j++;
                if (j == value.Length) return true;
            }
            return false;
        }

        public static void VerifyWrapper(string path, string setup, string license)
        {
            byte[] image = File.ReadAllBytes(path);
            int header = BitConverter.ToInt32(image, 0x3c);
            if (BitConverter.ToUInt32(image, header) != 0x4550 || BitConverter.ToUInt16(image, header + 4) != 0x8664)
                throw new Exception("Expected an x64 Windows installer.");
            byte[] native = File.ReadAllBytes(setup);
            if (!Contains(image, native)) throw new Exception("Installer embeds a different native engine.");
            using (SHA256 hash = SHA256.Create())
            {
                string digest = BitConverter.ToString(hash.ComputeHash(native)).Replace("-", "").ToLowerInvariant();
                if (!Contains(image, Encoding.ASCII.GetBytes(digest))) throw new Exception("Embedded engine digest mismatch.");
            }
            if (!Contains(image, File.ReadAllBytes(license))) throw new Exception("Missing embedded GPL text.");
        }

        public static string Manifest(string path)
        {
            IntPtr module = LoadLibraryEx(path, IntPtr.Zero, 0x22); // Data and image resources only.
            if (module == IntPtr.Zero) throw new Exception("Could not map " + path);
            try
            {
                IntPtr info = FindResource(module, new IntPtr(1), new IntPtr(24));
                if (info == IntPtr.Zero) throw new Exception("Missing RT_MANIFEST in " + path);
                byte[] bytes = new byte[SizeofResource(module, info)];
                IntPtr data = LockResource(LoadResource(module, info));
                if (data == IntPtr.Zero) throw new Exception("Unreadable RT_MANIFEST in " + path);
                Marshal.Copy(data, bytes, 0, bytes.Length);
                return Encoding.UTF8.GetString(bytes).Trim('\0', '\ufeff');
            }
            finally { FreeLibrary(module); }
        }
    }
}
