namespace DiskSummary.Services;

public static class FolderScanner
{
    public const string LooseFilesName = "(files)";

    private sealed class Totals
    {
        public long Bytes;
        public long OnDisk;
        public DateTime? Latest;
        public int Skipped;

        public void Add(long bytes, long onDisk, DateTime modified)
        {
            Bytes += bytes;
            OnDisk += onDisk;
            if (Latest is null || modified > Latest) Latest = modified;
        }
    }

    /// <summary>
    /// Scans the top level folders under <paramref name="baseFolder"/> (plus any loose files, as "(files)").
    /// Unreadable items and reparse points (junctions / symlinks) are skipped.
    /// </summary>
    /// <param name="baseFolder">The folder to scan.</param>
    /// <param name="clusterSize">The cluster size file sizes are rounded up to for the size on disk (the volume's own, if not given).</param>
    public static ScanResult Scan(DirectoryInfo baseFolder, long? clusterSize = null)
    {
        var cluster = clusterSize ?? ClusterSize.For(baseFolder.FullName);

        var results = new List<FolderSummary>();
        var skipped = 0;

        var loose = new Totals();
        var looseCount = 0;

        List<FileSystemInfo> entries;
        try
        {
            entries = baseFolder.EnumerateFileSystemInfos().ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ScanResult([], 1);
        }

        foreach (var entry in entries)
        {
            if (IsReparsePoint(entry))
            {
                skipped++;
                continue;
            }

            if (entry is DirectoryInfo dir)
            {
                var totals = new Totals();
                ScanFolder(dir, totals, cluster);
                skipped += totals.Skipped;

                results.Add(new FolderSummary(dir.Name, totals.Bytes, totals.OnDisk, SafeCreated(dir), totals.Latest));
            }
            else if (entry is FileInfo file)
            {
                if (TryAddFile(file, loose, cluster))
                    looseCount++;
                else
                    skipped++;
            }
        }

        if (looseCount > 0)
            results.Add(new FolderSummary(LooseFilesName, loose.Bytes, loose.OnDisk, null, loose.Latest));

        return new ScanResult(results, skipped);
    }

    private static void ScanFolder(DirectoryInfo dir, Totals totals, long cluster)
    {
        List<FileSystemInfo> entries;
        try
        {
            entries = dir.EnumerateFileSystemInfos().ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            totals.Skipped++;
            return;
        }

        foreach (var entry in entries)
        {
            if (IsReparsePoint(entry))
            {
                totals.Skipped++;
                continue;
            }

            if (entry is DirectoryInfo sub)
                ScanFolder(sub, totals, cluster);
            else if (entry is FileInfo file && !TryAddFile(file, totals, cluster))
                totals.Skipped++;
        }
    }

    private static bool TryAddFile(FileInfo file, Totals totals, long cluster)
    {
        try
        {
            var length = file.Length;
            totals.Add(length, ClusterSize.RoundUp(length, cluster), file.LastWriteTime);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool IsReparsePoint(FileSystemInfo entry)
        => entry.Attributes.HasFlag(FileAttributes.ReparsePoint);

    private static DateTime? SafeCreated(DirectoryInfo dir)
    {
        try
        {
            return dir.CreationTime;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
