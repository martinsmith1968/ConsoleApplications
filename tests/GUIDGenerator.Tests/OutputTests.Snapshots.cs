using Snapshooter;
using Snapshooter.Xunit3;

namespace GUIDGenerator.Tests;

/// <summary>
/// Random GUIDs can't be snapshotted, so these all use --Text, which makes a GUID from the text (the same one every time).
/// </summary>
public partial class OutputTests
{
    [Fact]
    public async Task Guid_from_text()
    {
        var result = await Program.Main(["-t", "hello"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Several_guids_from_text_with_an_index_and_upper_case()
    {
        var result = await Program.Main(["-t", "one", "-t", "two", "-d", "{INDEX}: {GUID}", "-a", "Upper"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Theory]
    [InlineData("N")]
    [InlineData("B")]
    [InlineData("P")]
    public async Task Guid_from_text_in_each_format(string format)
    {
        var result = await Program.Main(["-t", "hello", "-f", format]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(format));
    }

    [Fact]
    public async Task Guids_from_text_with_a_delimiter()
    {
        var result = await Program.Main(["-t", "one", "-t", "two", "-e", " | "]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task The_same_text_always_gives_the_same_guid()
    {
        (await Program.Main(["-t", "stable"])).ShouldBe(0);
        var first = OutputText.ToString();
        OutputText.Clear();

        (await Program.Main(["-t", "stable"])).ShouldBe(0);

        OutputText.ToString().ShouldBe(first);
    }

    [Theory]
    [InlineData("Standard")]
    [InlineData("Sequential")]
    [InlineData("EntityFramework")]
    [InlineData("NHibernate")]
    public async Task Generated_guids_are_valid_and_unique(string mode)
    {
        var result = await Program.Main(["-m", mode, "-c", "5"]);

        result.ShouldBe(0, OutputText.ToString());
        var guids = OutputText.ToString().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList();
        guids.Count.ShouldBe(5);
        guids.Distinct().Count().ShouldBe(5);
    }
}
