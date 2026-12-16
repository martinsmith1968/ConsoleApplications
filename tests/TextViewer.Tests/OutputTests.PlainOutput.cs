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

    [Fact]
    public void Syntax_highlighting_is_on_by_default()
    {
        new Commands.ViewCommand.Settings().Syntax.ShouldBe("Auto");
    }

    [Fact]
    public async Task A_syntax_that_is_not_a_language_is_rejected()
    {
        var path = CreateFile("text");
        try
        {
            var result = await Program.Main([path, "--Syntax", "Klingon"]);

            result.ShouldNotBe(0);
            var output = OutputText.ToString() + ErrorText;
            output.ShouldContain("Syntax must be Auto, None or one of:");
            output.ShouldContain("C#");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("None")]
    [InlineData("Auto")]
    [InlineData("c#")]
    [InlineData("JSON")]
    public async Task Syntax_highlighting_has_no_effect_on_redirected_output(string syntax)
    {
        var path = CreateFile("a\tb\n");
        try
        {
            var result = await Program.Main([path, "-s", syntax]);

            result.ShouldBe(0, OutputText.ToString());
            OutputText.ToString().ShouldBe($"a   b{Environment.NewLine}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("--Line", "0", "Line must be 1 or more")]
    [InlineData("-l", "-3", "Line must be 1 or more")]
    [InlineData("--Column", "0", "Column must be 1 or more")]
    [InlineData("-c", "-1", "Column must be 1 or more")]
    public async Task A_start_line_or_column_below_1_is_rejected(string option, string value, string expected)
    {
        var path = CreateFile("text");
        try
        {
            var result = await Program.Main([path, option, value]);

            result.ShouldNotBe(0);
            (OutputText.ToString() + ErrorText).ShouldContain(expected);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_viewer_starts_at_the_first_line_and_column_by_default()
    {
        var settings = new Commands.ViewCommand.Settings();

        settings.Line.ShouldBe(1);
        settings.Column.ShouldBe(1);
    }

    [Fact]
    public async Task The_start_line_and_column_have_no_effect_on_redirected_output()
    {
        var path = CreateFile("a\tb\nsecond\n");
        try
        {
            var result = await Program.Main([path, "-l", "2", "-c", "3"]);

            result.ShouldBe(0, OutputText.ToString());
            OutputText.ToString().ShouldBe($"a   b{Environment.NewLine}second{Environment.NewLine}");
        }
        finally
        {
            File.Delete(path);
        }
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
