using Snapshooter.Xunit3;

namespace FigLetText.Tests;

public partial class OutputTests
{
    [Fact]
    public async Task Hello_in_the_default_font()
    {
        var result = await Program.Main(["Hello"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Hello_in_a_named_font()
    {
        var result = await Program.Main(["Hello", "--fn", "small"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Hello_aligned_right()
    {
        var result = await Program.Main(["Hi", "--ta", "Right"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Hello_aligned_centre()
    {
        var result = await Program.Main(["Hi", "--ta", "Centre"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task An_unknown_font_fails()
    {
        var result = await Program.Main(["Hello", "--fn", "no-such-font"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }
}
