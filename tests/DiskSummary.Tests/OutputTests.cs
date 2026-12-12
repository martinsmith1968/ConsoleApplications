using ConsoleApplications.Tests.Common;

namespace DiskSummary.Tests;

public sealed partial class OutputTests : BaseOutputTest, IDisposable
{
    public OutputTests() : base(typeof(Program))
    {
    }

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("DiskSummaryOutputTests");

    public void Dispose() => _root.Delete(true);

    [Theory]
    [InlineData("--totals-row")]
    [InlineData("--totals-row-")]
    [InlineData("--totals-row+")]
    [InlineData("--totals-row=false")]
    public async Task Totals_row_can_be_switched_on_or_off(string option)
    {
        File.WriteAllBytes(Path.Combine(_root.CreateSubdirectory("alpha").FullName, "a.bin"), new byte[2048]);

        var result = await Program.Main(["space", _root.FullName, option]);

        result.ShouldBe(0, ErrorText.ToString());
    }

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
