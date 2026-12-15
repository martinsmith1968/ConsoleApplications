namespace DiskSummary.Services;

public sealed record FolderSummary(
    string Name,
    long TotalBytes,
    long SizeOnDiskBytes,
    DateTime? CreatedDate,
    DateTime? LatestFileModifiedDate);

public sealed record ScanResult(IReadOnlyList<FolderSummary> Folders, int SkippedCount);
