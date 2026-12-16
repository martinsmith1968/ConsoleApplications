using Snapshooter;
using Snapshooter.Xunit3;

namespace BackgroundTimer.Tests;

/// <summary>Snapshots of the help and version output - the shared help provider affects every app.</summary>
public sealed partial class OutputTests
{
    [Fact]
    public async Task Help()
    {
        (await Program.Main(["-?"])).ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Version()
    {
        (await Program.Main(["-!"])).ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Theory]
    [InlineData("list")]
    [InlineData("start")]
    [InlineData("stop")]
    [InlineData("cancel")]
    [InlineData("elapsed")]
    [InlineData("pause")]
    [InlineData("resume")]
    [InlineData("purge")]
    public async Task Help_for_each_command(string command)
    {
        (await Program.Main([command, "-?"])).ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(command));
    }
}
