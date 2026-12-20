using Snapshooter.Xunit3;

namespace IniFileHandler.Tests;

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
    public async Task Help_for_the_read_command()
    {
        var result = await Program.Main(["read", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Help_for_the_write_command()
    {
        var result = await Program.Main(["write", "-?"]);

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
    public async Task Help_for_the_remove_command()
    {
        var result = await Program.Main(["remove", "-?"]);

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
