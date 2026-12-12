using Snapshooter.Xunit3;

namespace Calendar.Tests;

/// <summary>Snapshots of the help and version output - the shared help provider affects every app.</summary>
public partial class OutputTests
{
    [Fact]
    public async Task Help()
    {
        var result = await Program.Main(["-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Version()
    {
        var result = await Program.Main(["-!"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Help_for_the_month_command()
    {
        var result = await Program.Main(["month", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Help_for_the_year_command()
    {
        var result = await Program.Main(["year", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }
}
