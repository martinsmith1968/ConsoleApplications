using DiskSummary.Services;

namespace DiskSummary.Tests;

public class CsvRendererTests
{
    private static readonly DateTime Created = new(2024, 1, 2, 3, 4, 5);
    private static readonly DateTime Modified = new(2024, 5, 6, 7, 8, 9);

    [Fact]
    public void Writes_a_header_and_a_row_for_each_folder_with_sizes_in_bytes()
    {
        var csv = CsvRenderer.ToCsv(
            [new FolderSummary("alpha", 3072, 4096, Created, Modified), new FolderSummary("beta", 0, 0, null, null)],
            includeSizeOnDisk: false,
            newLine: "\n");

        csv.ShouldBe("Folder,TotalBytes,Created,LatestFileModified\nalpha,3072,2024-01-02 03:04:05,2024-05-06 07:08:09\nbeta,0,,\n");
    }

    [Fact]
    public void Includes_the_size_on_disk_if_asked()
    {
        var csv = CsvRenderer.ToCsv([new FolderSummary("alpha", 3072, 4096, Created, Modified)], includeSizeOnDisk: true, newLine: "\n");

        csv.ShouldBe("Folder,TotalBytes,SizeOnDiskBytes,Created,LatestFileModified\nalpha,3072,4096,2024-01-02 03:04:05,2024-05-06 07:08:09\n");
    }

    [Fact]
    public void Quotes_names_with_commas_and_guards_against_formulas()
    {
        var csv = CsvRenderer.ToCsv(
            [new FolderSummary("a,b", 1, 1, null, null), new FolderSummary("=cmd()", 1, 1, null, null)],
            includeSizeOnDisk: false,
            newLine: "\n");

        csv.ShouldContain("\"a,b\",1,,\n");
        csv.ShouldContain("'=cmd()");
    }
}
