using Snapshooter.Xunit3;

namespace TomlFileHandler.Tests;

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
    public async Task Help_for_the_get_command()
    {
        var result = await Program.Main(["get", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Help_for_the_set_command()
    {
        var result = await Program.Main(["set", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Help_for_the_delete_command()
    {
        var result = await Program.Main(["delete", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Help_for_the_export_command()
    {
        var result = await Program.Main(["export", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }
}
