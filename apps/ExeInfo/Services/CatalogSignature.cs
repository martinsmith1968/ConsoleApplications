using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ExeInfo.Services;

/// <summary>
/// Finds the Windows catalog (.cat) that signs a file - most of Windows itself, such as <c>notepad.exe</c>, has no signature
/// of its own but is covered by a catalog that holds the file's hash. The file is looked up by its hash (the Authenticode
/// hash, the same one a signature would cover), which is what <c>CryptCATAdmin</c> does.
/// </summary>
internal static class CatalogSignature
{
    /// <returns>The name of the catalog file, or null if there isn't one (or this isn't Windows).</returns>
    public static string? Find(string path)
    {
        if (!OperatingSystem.IsWindows())
            return null;

        try
        {
            return FindOnWindows(path);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? FindOnWindows(string path)
    {
        if (!CryptCATAdminAcquireContext(out var admin, IntPtr.Zero, 0))
            return null;

        try
        {
            using var file = File.OpenRead(path);

            uint hashLength = 0;
            CryptCATAdminCalcHashFromFileHandle(file.SafeFileHandle, ref hashLength, null, 0);
            if (hashLength == 0)
                return null;

            var hash = new byte[hashLength];
            if (!CryptCATAdminCalcHashFromFileHandle(file.SafeFileHandle, ref hashLength, hash, 0))
                return null;

            var catalog = CryptCATAdminEnumCatalogFromHash(admin, hash, hashLength, 0, IntPtr.Zero);
            if (catalog == IntPtr.Zero)
                return null;

            try
            {
                var info = new CatalogInfo { Size = (uint)Marshal.SizeOf<CatalogInfo>(), CatalogFile = string.Empty };
                return CryptCATCatalogInfoFromContext(catalog, ref info, 0) ? Path.GetFileName(info.CatalogFile) : "unknown catalog";
            }
            finally
            {
                CryptCATAdminReleaseCatalogContext(admin, catalog, 0);
            }
        }
        finally
        {
            CryptCATAdminReleaseContext(admin, 0);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CatalogInfo
    {
        public uint Size;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string CatalogFile;
    }

    [DllImport("wintrust.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptCATAdminAcquireContext(out IntPtr context, IntPtr subsystem, uint flags);

    [DllImport("wintrust.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptCATAdminReleaseContext(IntPtr context, uint flags);

    [DllImport("wintrust.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptCATAdminCalcHashFromFileHandle(SafeFileHandle file, ref uint hashLength, byte[]? hash, uint flags);

    [DllImport("wintrust.dll", SetLastError = true)]
    private static extern IntPtr CryptCATAdminEnumCatalogFromHash(IntPtr context, byte[] hash, uint hashLength, uint flags, IntPtr previous);

    [DllImport("wintrust.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptCATAdminReleaseCatalogContext(IntPtr context, IntPtr catalog, uint flags);

    [DllImport("wintrust.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptCATCatalogInfoFromContext(IntPtr catalog, ref CatalogInfo info, uint flags);
}
