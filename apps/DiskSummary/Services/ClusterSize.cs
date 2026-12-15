using System.Runtime.InteropServices;

namespace DiskSummary.Services;

/// <summary>The allocation unit (cluster) size of a volume, which is what a file's size on disk is rounded up to.</summary>
public static class ClusterSize
{
    /// <summary>NTFS's default, used when the volume can't be asked.</summary>
    public const long Default = 4096;

    public static long For(string folder)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(folder));

            if (!string.IsNullOrEmpty(root)
                && GetDiskFreeSpace(root, out var sectorsPerCluster, out var bytesPerSector, out _, out _))
            {
                var size = (long)sectorsPerCluster * bytesPerSector;
                if (size > 0)
                    return size;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException or DllNotFoundException or EntryPointNotFoundException)
        {
            // Fall through to the default
        }

        return Default;
    }

    /// <summary>The space a file of <paramref name="length"/> bytes takes up: its length rounded up to whole clusters.</summary>
    public static long RoundUp(long length, long clusterSize)
        => length <= 0 || clusterSize <= 1 ? Math.Max(length, 0) : (length + clusterSize - 1) / clusterSize * clusterSize;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetDiskFreeSpace(
        string rootPathName,
        out uint sectorsPerCluster,
        out uint bytesPerSector,
        out uint numberOfFreeClusters,
        out uint totalNumberOfClusters);
}
