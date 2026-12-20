using System.Text;
using Snapshooter.Xunit3;
using TextViewer.Services;

namespace TextViewer.Tests;

/// <summary>
/// Text piped in. The test run's real standard input is never touched - <see cref="StandardInput"/> is replaced, here and (to
/// something that fails if it is read) in the constructor.
/// </summary>
public partial class OutputTests
{
    private sealed class FakeStandardInput : IDisposable
    {
        /// <summary>How many times standard input was opened</summary>
        public int Reads { get; private set; }

        /// <summary>The encoding it was last opened with - null for Auto</summary>
        public Encoding? OpenedAs { get; private set; }

        /// <param name="text">What is piped in - or null for nothing (the keyboard)</param>
        public FakeStandardInput(string? text)
        {
            StandardInput.IsRedirected = () => text is not null;
            StandardInput.Open = encoding =>
            {
                Reads++;
                OpenedAs = encoding;
                return new StringReader(text ?? throw new InvalidOperationException("Standard input was read, but nothing was piped in"));
            };
        }

        public void Dispose() => ResetStandardInput();
    }

    private static void ResetStandardInput()
    {
        StandardInput.IsRedirected = () => false;
        StandardInput.Open = _ => throw new InvalidOperationException("Standard input was read");
    }

    [Fact]
    public async Task A_dash_views_standard_input()
    {
        using var input = new FakeStandardInput("first\tline\nsecond\n");

        var result = await Program.Main(["-"]);

        result.ShouldBe(0, OutputText.ToString());
        input.Reads.ShouldBe(1);
        OutputText.ToString().ShouldBe($"first   line{Environment.NewLine}second{Environment.NewLine}");
    }

    [Fact]
    public async Task With_no_filename_and_text_piped_in_it_is_viewed()
    {
        using var input = new FakeStandardInput("piped text\n");

        var result = await Program.Main([]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldBe($"piped text{Environment.NewLine}");
    }

    [Fact]
    public async Task Piped_in_text_can_have_line_numbers_and_a_tab_width()
    {
        using var input = new FakeStandardInput("a\tb\nc");

        var result = await Program.Main(["-", "-n", "-t", "2"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_filename_wins_over_piped_in_text()
    {
        using var input = new FakeStandardInput("from stdin");
        var path = CreateFile("from the file");
        try
        {
            var result = await Program.Main([path]);

            result.ShouldBe(0, OutputText.ToString());
            input.Reads.ShouldBe(0);
            OutputText.ToString().ShouldBe($"from the file{Environment.NewLine}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task A_dash_with_nothing_piped_in_is_rejected()
    {
        using var input = new FakeStandardInput(null);

        var result = await Program.Main(["-"]);

        result.ShouldNotBe(0);
        input.Reads.ShouldBe(0);
        (OutputText.ToString() + ErrorText).ShouldContain("Nothing is piped in");
    }

    [Fact]
    public async Task Following_has_no_effect_on_redirected_output_of_piped_in_text()
    {
        using var input = new FakeStandardInput("piped\n");

        var result = await Program.Main(["-", "--Follow"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldBe($"piped{Environment.NewLine}");
    }

    [Fact]
    public async Task Following_has_no_effect_on_redirected_output()
    {
        var path = CreateFile("a\tb\n");
        try
        {
            var result = await Program.Main([path, "-f"]);

            result.ShouldBe(0, OutputText.ToString());
            OutputText.ToString().ShouldBe($"a   b{Environment.NewLine}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Text_from_standard_input_is_shown_under_its_own_name()
    {
        var session = new ViewerSession("some piped\ntext", standardInput: true, extension: ".cs")
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Window.Title.ShouldBe("(stdin)");
        session.Screen.ShouldContain("some piped");
        session.StatusLine.ShouldContain("Ln 1/2");
    }

    [Fact]
    public void Text_from_standard_input_has_no_extension_so_auto_syntax_leaves_it_plain()
    {
        var session = new ViewerSession("public class Foo", standardInput: true, syntax: "Auto")
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Window.Editor.HighlightingDefinition.ShouldBeNull();
        session.StatusLine.ShouldContain("Plain text");
    }

    [Fact]
    public void Text_from_standard_input_can_still_be_given_a_language()
    {
        var session = new ViewerSession("public class Foo", standardInput: true, syntax: "C#")
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Window.Editor.HighlightingDefinition!.Name.ShouldBe("C#");
        session.AttributeOf("class").ShouldNotBe(session.AttributeOf("Foo"));
    }
}
