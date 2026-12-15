using DiskSummary.Commands;
using DiskSummary.Services;

namespace DiskSummary.Tests;

public sealed class FolderScannerTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("DiskSummaryTests");

    public void Dispose() => _root.Delete(true);

    private void WriteFile(string relativePath, int size, DateTime? modified = null)
    {
        var path = Path.Combine(_root.FullName, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[size]);
        if (modified is not null)
            File.SetLastWriteTime(path, modified.Value);
    }

    [Fact]
    public void Scan_sums_nested_files_per_top_level_folder_and_reports_latest_modified()
    {
        var older = new DateTime(2020, 1, 1, 10, 0, 0);
        var newer = new DateTime(2024, 6, 15, 12, 30, 0);
        WriteFile(@"a\one.bin", 1000, older);
        WriteFile(@"a\deep\two.bin", 500, newer);
        WriteFile(@"b\three.bin", 10);

        var result = FolderScanner.Scan(_root);

        result.SkippedCount.ShouldBe(0);
        var a = result.Folders.Single(f => f.Name == "a");
        a.TotalBytes.ShouldBe(1500);
        a.LatestFileModifiedDate.ShouldBe(newer);
        result.Folders.Single(f => f.Name == "b").TotalBytes.ShouldBe(10);
    }

    [Fact]
    public void Scan_reports_loose_files_as_a_separate_entry()
    {
        WriteFile("loose.bin", 300);
        WriteFile(@"a\one.bin", 100);

        var result = FolderScanner.Scan(_root);

        result.Folders.Single(f => f.Name == FolderScanner.LooseFilesName).TotalBytes.ShouldBe(300);
        result.Folders.Count.ShouldBe(2);
    }

    [Fact]
    public void Scan_omits_loose_files_entry_when_there_are_none()
    {
        WriteFile(@"a\one.bin", 100);

        FolderScanner.Scan(_root).Folders.ShouldNotContain(f => f.Name == FolderScanner.LooseFilesName);
    }

    [Fact]
    public void Scan_includes_empty_folders()
    {
        Directory.CreateDirectory(Path.Combine(_root.FullName, "empty"));

        var empty = FolderScanner.Scan(_root).Folders.Single();

        empty.TotalBytes.ShouldBe(0);
        empty.LatestFileModifiedDate.ShouldBeNull();
    }

    [Fact]
    public void Order_by_total_size_descending()
    {
        var folders = new[]
        {
            new FolderSummary("small", 1, 1, null, null),
            new FolderSummary("big", 100, 100, null, null),
            new FolderSummary("mid", 50, 50, null, null),
        };

        var ordered = SpaceCommand.Order(folders, SummaryOrderBy.TotalSize, true);

        ordered.Select(f => f.Name).ShouldBe(["big", "mid", "small"]);
    }

    [Fact]
    public void Order_by_name_ascending_ignores_case()
    {
        var folders = new[]
        {
            new FolderSummary("b", 1, 1, null, null),
            new FolderSummary("A", 1, 1, null, null),
        };

        SpaceCommand.Order(folders, SummaryOrderBy.Name, false).Select(f => f.Name).ShouldBe(["A", "b"]);
    }

    [Theory]
    [InlineData(0, "0.00 KB")]
    [InlineData(1536, "1.50 KB")]
    [InlineData(1048576, "1.00 MB")]
    [InlineData(1610612736, "1.50 GB")]
    public void FormatSize_scales_units(long bytes, string expected)
        => SpaceCommand.FormatSize(bytes).ShouldBe(expected);

    [Fact]
    public void GetLargestFolders_returns_top_three_real_folders()
    {
        var folders = new[]
        {
            new FolderSummary("a", 10, 10, null, null),
            new FolderSummary("b", 40, 40, null, null),
            new FolderSummary("c", 30, 30, null, null),
            new FolderSummary("d", 20, 20, null, null),
            new FolderSummary(FolderScanner.LooseFilesName, 999, 999, null, null),
            new FolderSummary("empty", 0, 0, null, null),
        };

        SpaceCommand.GetLargestFolders(folders, 3).Select(f => f.Name).ShouldBe(["b", "c", "d"], ignoreOrder: true);
    }

    [Fact]
    public void GetLargestFolders_takes_as_many_as_asked_for()
    {
        var folders = new[]
        {
            new FolderSummary("a", 10, 10, null, null),
            new FolderSummary("b", 40, 40, null, null),
            new FolderSummary("c", 30, 30, null, null),
        };

        SpaceCommand.GetLargestFolders(folders, 1).Select(f => f.Name).ShouldBe(["b"]);
        SpaceCommand.GetLargestFolders(folders, 10).Count.ShouldBe(3);
        SpaceCommand.GetLargestFolders(folders, 0).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, 4096, 0)]
    [InlineData(1, 4096, 4096)]
    [InlineData(4096, 4096, 4096)]
    [InlineData(4097, 4096, 8192)]
    [InlineData(100, 1, 100)]
    public void RoundUp_rounds_a_length_up_to_whole_clusters(long length, long cluster, long expected)
        => ClusterSize.RoundUp(length, cluster).ShouldBe(expected);

    [Fact]
    public void Scan_rounds_each_file_up_to_whole_clusters_for_the_size_on_disk()
    {
        WriteFile(@"a\one.bin", 1000);
        WriteFile(@"a\deep\two.bin", 4097);
        WriteFile(@"b\empty.bin", 0);
        WriteFile("loose.bin", 10);

        var result = FolderScanner.Scan(_root, clusterSize: 4096);

        var a = result.Folders.Single(f => f.Name == "a");
        a.TotalBytes.ShouldBe(5097);
        a.SizeOnDiskBytes.ShouldBe(4096 + 8192);
        result.Folders.Single(f => f.Name == "b").SizeOnDiskBytes.ShouldBe(0);
        result.Folders.Single(f => f.Name == FolderScanner.LooseFilesName).SizeOnDiskBytes.ShouldBe(4096);
    }

    [Fact]
    public void Scan_uses_the_volumes_cluster_size_unless_given_one()
    {
        WriteFile(@"a\one.bin", 1);

        var cluster = ClusterSize.For(_root.FullName);

        cluster.ShouldBeGreaterThan(0);
        FolderScanner.Scan(_root).Folders.Single().SizeOnDiskBytes.ShouldBe(cluster);
    }

    [Fact]
    public void Order_by_size_on_disk()
    {
        var folders = new[]
        {
            new FolderSummary("a", 10, 8192, null, null),
            new FolderSummary("b", 20, 4096, null, null),
        };

        SpaceCommand.Order(folders, SummaryOrderBy.SizeOnDisk, false).Select(f => f.Name).ShouldBe(["b", "a"]);
        SpaceCommand.Order(folders, SummaryOrderBy.SizeOnDisk, true).Select(f => f.Name).ShouldBe(["a", "b"]);
    }
}
