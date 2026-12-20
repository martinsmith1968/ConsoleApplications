using Snapshooter.Xunit3;

namespace Toaster.Tests;

/// <summary>Snapshots of the help and version output - the shared help provider affects every app.</summary>
public partial class OutputTests
{
    [Fact]
    public void Help()
    {
        var result = Program.Main(["-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public void Version()
    {
        var result = Program.Main(["-!"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }
}
