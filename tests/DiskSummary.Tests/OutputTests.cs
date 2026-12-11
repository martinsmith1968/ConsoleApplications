using ConsoleApplications.Tests.Common;

namespace DiskSummary.Tests;

public sealed class OutputTests : BaseOutputTest, IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("DiskSummaryOutputTests");

    public void Dispose() => _root.Delete(true);

    [Theory]
    [InlineData("Table")]
    [InlineData("Breakdown")]
    [InlineData("Barchart")]
    public async Task Space_command_succeeds_for_each_style(string style)
    {
        File.WriteAllBytes(Path.Combine(_root.CreateSubdirectory("alpha").FullName, "a.bin"), new byte[2048]);

        var result = await Program.Main(["space", _root.FullName, "-s", style]);

        result.ShouldBe(0, ErrorText.ToString());
    }
}
