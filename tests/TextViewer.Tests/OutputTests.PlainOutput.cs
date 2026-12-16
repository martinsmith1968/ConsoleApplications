using Snapshooter.Xunit3;
using TextViewer.Services;

namespace TextViewer.Tests;

/// <summary>
/// The full screen viewer needs a real terminal - when the input or output is redirected (as it is in these tests) the
/// file is written out instead, with tabs expanded and (optionally) numbered lines. Also covers the argument validation.
/// </summary>
public partial class OutputTests
{
    private static string CreateFile(string content)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public async Task The_file_is_written_out_with_tabs_expanded()
    {
        var path = CreateFile("a\tb\nabcd\te\n\tindented\n");
        try
        {
            var result = await Program.Main([path]);

            result.ShouldBe(0, OutputText.ToString());
            Snapshot.Match(NormalisedOutput);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Line_numbers_are_added_on_request_and_aligned()
    {
        var path = CreateFile(string.Join("\n", Enumerable.Range(1, 12).Select(i => $"line {i}")));
        try
        {
            var result = await Program.Main([path, "--LineNumbers"]);

            result.ShouldBe(0, OutputText.ToString());
            Snapshot.Match(NormalisedOutput);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task The_tab_width_can_be_changed()
    {
        var path = CreateFile("a\tb\n");
        try
        {
            var result = await Program.Main([path, "-t", "8"]);

            result.ShouldBe(0, OutputText.ToString());
            OutputText.ToString().ShouldBe($"a{new string(' ', 7)}b{Environment.NewLine}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task A_missing_file_is_rejected()
    {
        var result = await Program.Main([Path.Combine(Path.GetTempPath(), "this-file-does-not-exist.txt")]);

        result.ShouldNotBe(0);
        (OutputText.ToString() + ErrorText).ShouldContain("File not found");
    }

    [Fact]
    public async Task No_filename_is_rejected()
    {
        var result = await Program.Main([]);

        result.ShouldNotBe(0);
        Snapshot.Match(Normalise(OutputText.ToString() + ErrorText));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("17")]
    public async Task A_tab_width_out_of_range_is_rejected(string tabs)
    {
        var path = CreateFile("text");
        try
        {
            var result = await Program.Main([path, "--Tabs", tabs]);

            result.ShouldNotBe(0);
            (OutputText.ToString() + ErrorText).ShouldContain("Tabs must be between 1 and 16");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("", 4, "")]
    [InlineData("no tabs", 4, "no tabs")]
    [InlineData("\tx", 4, "    x")]
    [InlineData("ab\tx", 4, "ab  x")]
    [InlineData("abcd\tx", 4, "abcd    x")]
    [InlineData("a\tb\tc", 2, "a b c")]
    [InlineData("a\tb", 8, "a       b")]
    public void Tabs_are_expanded_to_the_next_tab_stop(string line, int tabWidth, string expected)
    {
        PlainTextRenderer.ExpandTabs(line, tabWidth).ShouldBe(expected);
    }
}
