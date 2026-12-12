using ConsoleApplications.Tests.Common;
using Snapshooter.Xunit3;

namespace BackgroundTimer.Tests;

/// <summary>
/// BackgroundTimer is only a stub so far (it prints a greeting, and has no command line handling), so that is all
/// there is to snapshot. These tests are here so the app has a test project to grow into.
/// </summary>
public class OutputTests : BaseOutputTest
{
    [Fact]
    public async Task Prints_a_greeting()
    {
        var result = await Program.Main([]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Ignores_its_arguments_for_now()
    {
        var result = await Program.Main(["-?", "--anything"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }
}
