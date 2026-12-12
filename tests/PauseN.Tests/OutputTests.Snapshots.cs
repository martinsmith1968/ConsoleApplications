using Snapshooter.Xunit3;

namespace PauseN.Tests;

/// <summary>
/// A real pause waits for a key press (or the timeout), which isn't practical in a test - so only the
/// validation is covered here.
/// </summary>
public partial class OutputTests
{
    [Fact]
    public async Task A_sleep_longer_than_the_timeout_is_rejected()
    {
        var result = await Program.Main(["1", "-s", "5000"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_non_numeric_timeout_is_rejected()
    {
        var result = await Program.Main(["soon"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }
}
