using Snapshooter.Xunit3;

namespace DiskSummary.Tests;

/// <summary>
/// Snapshots of each style, over a folder tree with fixed sizes and dates (so the output is the same on every machine).
/// </summary>
public partial class OutputTests
{
    private static readonly DateTime Jan10 = new(2024, 1, 10, 8, 30, 0);
    private static readonly DateTime Mar05 = new(2024, 3, 5, 14, 0, 0);
    private static readonly DateTime Dec01 = new(2023, 12, 1, 9, 15, 0);
    private static readonly DateTime Feb02 = new(2024, 2, 2, 10, 0, 0);

    /// <summary>
    /// alpha : 3 KB over two files (one in a sub folder), beta : 5 MB, gamma : empty, plus a 512 byte file in the root.
    /// </summary>
    private string CreateSampleTree()
    {
        var root = Directory.CreateDirectory(Path.Combine(_root.FullName, "tree")).FullName;

        void CreateFile(string relativePath, int size, DateTime modified)
        {
            var path = Path.Combine(root, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, new byte[size]);
            File.SetLastWriteTime(path, modified);
        }

        CreateFile(Path.Combine("alpha", "a1.bin"), 1024, Jan10);
        CreateFile(Path.Combine("alpha", "sub", "a2.bin"), 2048, Mar05);
        CreateFile(Path.Combine("beta", "b1.bin"), 5 * 1024 * 1024, Dec01);
        Directory.CreateDirectory(Path.Combine(root, "gamma"));
        CreateFile("loose.txt", 512, Feb02);

        Directory.SetCreationTime(Path.Combine(root, "alpha"), new DateTime(2023, 11, 1, 10, 0, 0));
        Directory.SetCreationTime(Path.Combine(root, "beta"), new DateTime(2023, 10, 15, 12, 30, 0));
        Directory.SetCreationTime(Path.Combine(root, "gamma"), new DateTime(2024, 4, 1, 0, 0, 0));

        return root;
    }

    [Fact]
    public async Task Space_table_by_name()
    {
        var result = await Program.Main(["space", CreateSampleTree()]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_table_ordered_by_size_descending()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-o", "TotalSize", "-d"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_table_can_show_the_size_on_disk()
    {
        // (The size on disk depends on the volume's cluster size, so this checks the columns rather than snapshotting them)
        var result = await Program.Main(["space", CreateSampleTree(), "--size-on-disk"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldContain("Size on Disk");
    }

    [Fact]
    public async Task Space_table_has_no_size_on_disk_column_by_default()
    {
        var result = await Program.Main(["space", CreateSampleTree()]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldNotContain("Size on Disk");
    }

    [Fact]
    public async Task A_negative_highlight_count_is_rejected()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-n", "-1"]);

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain("highlight");
    }

    [Fact]
    public async Task Space_table_without_the_totals_row()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "--totals-row-"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_breakdown_chart()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-s", "Breakdown", "-o", "TotalSize", "-d"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_bar_chart()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-s", "Barchart", "-o", "TotalSize", "-d"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_csv()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-t", "Csv", "-o", "TotalSize", "-d"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_csv_can_include_the_size_on_disk()
    {
        // (The size on disk depends on the volume's cluster size, so this checks the columns rather than snapshotting them)
        var result = await Program.Main(["space", CreateSampleTree(), "-t", "Csv", "--size-on-disk"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldStartWith("Folder,TotalBytes,SizeOnDiskBytes,Created,LatestFileModified");
    }

    [Fact]
    public async Task Space_json()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-t", "Json", "-o", "TotalSize", "-d"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_xml()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-t", "Xml", "-o", "TotalSize", "-d"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Space_json_can_include_the_size_on_disk()
    {
        // (The size on disk depends on the volume's cluster size, so this checks the name rather than snapshotting it)
        var result = await Program.Main(["space", CreateSampleTree(), "-t", "Json", "--size-on-disk"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldContain("\"sizeOnDiskBytes\"");
    }

    [Fact]
    public async Task Space_xml_can_include_the_size_on_disk()
    {
        var result = await Program.Main(["space", CreateSampleTree(), "-t", "Xml", "--size-on-disk"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldContain("<sizeOnDiskBytes>");
    }
}
