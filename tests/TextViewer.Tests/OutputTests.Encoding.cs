using System.Text;
using Terminal.Gui.Input;
using TextViewer.Services;

namespace TextViewer.Tests;

/// <summary>Reading text as an encoding : choosing one, the file reader, the command line, and the Encoding dialog</summary>
public partial class OutputTests
{
    // "café" as windows-1252 is 63 61 66 E9 - which isn't UTF-8, so Auto can't make anything of the last byte
    private static Encoding Windows1252 => EncodingSelector.TryParse("windows-1252", out var encoding) ? encoding! : throw new InvalidOperationException();

    //----------------------------------------------------------------------------------------------
    // EncodingSelector

    [Theory]
    [InlineData("Auto")]
    [InlineData("auto")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Auto_is_no_particular_encoding(string? value)
    {
        EncodingSelector.TryParse(value, out var encoding).ShouldBeTrue();

        encoding.ShouldBeNull();
    }

    [Theory]
    [InlineData("utf-8", 65001)]
    [InlineData("UTF-8", 65001)]
    [InlineData(" utf-8 ", 65001)]
    [InlineData("utf-16", 1200)]
    [InlineData("windows-1252", 1252)]
    [InlineData("1252", 1252)]
    [InlineData("iso-8859-1", 28591)]
    [InlineData("latin1", 28591)]
    [InlineData("ascii", 20127)]
    [InlineData("us-ascii", 20127)]
    public void An_encoding_is_found_by_name_or_code_page(string value, int expectedCodePage)
    {
        EncodingSelector.TryParse(value, out var encoding).ShouldBeTrue();

        encoding!.CodePage.ShouldBe(expectedCodePage);
    }

    [Theory]
    [InlineData("klingon")]
    [InlineData("999999")]
    [InlineData("utf")]
    public void Anything_else_is_not_an_encoding(string value)
    {
        EncodingSelector.TryParse(value, out _).ShouldBeFalse();
    }

    [Fact]
    public void An_encoding_is_shown_by_its_standard_name()
    {
        EncodingSelector.Describe(null).ShouldBe("Auto");
        EncodingSelector.Describe(Windows1252).ShouldBe("windows-1252");
        EncodingSelector.Describe(Encoding.UTF8).ShouldBe("utf-8");
    }

    //----------------------------------------------------------------------------------------------
    // TailReader

    [Fact]
    public void Auto_reads_a_windows_1252_file_wrongly_and_the_encoding_asked_for_reads_it_rightly()
    {
        using var file = new TempFile();
        File.WriteAllText(file.Path, "café", Windows1252);

        new TailReader(file.Path).ReadAll().ShouldBe("caf\uFFFD");
        new TailReader(file.Path, Windows1252).ReadAll().ShouldBe("café");
    }

    [Fact]
    public void Text_added_to_a_file_is_read_in_the_encoding_asked_for()
    {
        using var file = new TempFile();
        File.WriteAllText(file.Path, "café", Windows1252);
        var reader = new TailReader(file.Path, Windows1252);
        reader.ReadAll();

        File.AppendAllText(file.Path, " naïve", Windows1252);

        reader.ReadNew().Text.ShouldBe(" naïve");
    }

    [Fact]
    public void A_file_can_be_read_again_as_another_encoding()
    {
        using var file = new TempFile();
        File.WriteAllText(file.Path, "café", Windows1252);
        var reader = new TailReader(file.Path);

        reader.ReadAll().ShouldBe("caf\uFFFD");
        reader.CurrentEncoding.CodePage.ShouldBe(65001);

        reader.SetEncoding(Windows1252);

        reader.ReadAll().ShouldBe("café");
        reader.CurrentEncoding.CodePage.ShouldBe(1252);

        reader.SetEncoding(null);
        reader.ReadAll().ShouldBe("caf\uFFFD");
    }

    [Fact]
    public void Auto_reports_the_encoding_the_byte_order_mark_gave()
    {
        using var file = new TempFile();
        File.WriteAllText(file.Path, "text", Encoding.Unicode);
        var reader = new TailReader(file.Path);

        reader.ReadAll().ShouldBe("text");

        reader.CurrentEncoding.WebName.ShouldBe("utf-16");
    }

    [Fact]
    public void An_encoding_asked_for_skips_its_own_byte_order_mark()
    {
        using var file = new TempFile();
        File.WriteAllText(file.Path, "text", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        new TailReader(file.Path, Encoding.GetEncoding("utf-8")).ReadAll().ShouldBe("text");
    }

    //----------------------------------------------------------------------------------------------
    // The command line

    [Theory]
    [InlineData("windows-1252")]
    [InlineData("1252")]
    [InlineData("-e")]
    public async Task A_file_is_read_as_the_encoding_asked_for(string value)
    {
        var path = CreateFile("");
        File.WriteAllText(path, "café\n", Windows1252);
        try
        {
            string[] args = value == "-e" ? [path, "-e", "windows-1252"] : [path, "--Encoding", value];
            var result = await Program.Main(args);

            result.ShouldBe(0, OutputText.ToString());
            OutputText.ToString().ShouldBe($"café{Environment.NewLine}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Without_an_encoding_a_file_is_read_by_its_byte_order_mark_or_as_UTF8()
    {
        var path = CreateFile("");
        File.WriteAllText(path, "café\n", Windows1252);
        try
        {
            var result = await Program.Main([path]);

            result.ShouldBe(0, OutputText.ToString());
            OutputText.ToString().ShouldBe($"caf\uFFFD{Environment.NewLine}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task An_encoding_that_is_not_one_is_rejected()
    {
        var path = CreateFile("text");
        try
        {
            var result = await Program.Main([path, "--Encoding", "klingon"]);

            result.ShouldNotBe(0);
            (OutputText.ToString() + ErrorText).ShouldContain("Encoding 'klingon' is not known");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Auto", null)]
    [InlineData("utf-16", "utf-16")]
    [InlineData("windows-1252", "windows-1252")]
    public async Task Piped_in_text_is_opened_as_the_encoding_asked_for(string? asked, string? expected)
    {
        using var input = new FakeStandardInput("text\n");

        string[] args = asked is null ? ["-"] : ["-", "-e", asked];
        var result = await Program.Main(args);

        result.ShouldBe(0, OutputText.ToString());
        input.OpenedAs?.WebName.ShouldBe(expected);
        (input.OpenedAs is null).ShouldBe(expected is null);
    }

    //----------------------------------------------------------------------------------------------
    // The viewer

    private const string CafeLines = "first\ncafé au lait\nthird";

    [Fact]
    public void A_file_is_shown_in_the_encoding_asked_for()
    {
        var session = new ViewerSession(CafeLines, fileEncoding: Windows1252, encoding: Windows1252)
            .Step(s => s.Capture())
            .Run();

        session.Screen.ShouldContain("café au lait");
        session.StatusLine.ShouldContain("windows-1252");
    }

    [Fact]
    public void With_Auto_a_file_that_is_not_UTF8_is_not_shown_right_and_UTF8_is_not_mentioned()
    {
        var session = new ViewerSession(CafeLines, fileEncoding: Windows1252)
            .Step(s => s.Capture())
            .Run();

        session.Screen.ShouldNotContain("café");
        session.StatusLine.ShouldNotContain("utf-8");
        session.StatusLine.ShouldContain("Plain text");
    }

    [Fact]
    public void With_Auto_the_status_bar_says_when_the_byte_order_mark_gave_another_encoding()
    {
        var session = new ViewerSession(CafeLines, fileEncoding: Encoding.Unicode)
            .Step(s => s.Capture())
            .Run();

        session.Screen.ShouldContain("café au lait");
        session.StatusLine.ShouldContain("utf-16");
    }

    [Fact]
    public void The_encoding_can_be_changed_from_the_options_menu_keeping_the_place()
    {
        var session = new ViewerSession(CafeLines, fileEncoding: Windows1252, line: 2, column: 4)
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Capture();
                s.Press(new Key('e'));
            })
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.A.WithCtrl);
                s.Type("windows-1252");
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("Encoding...");
        session.Screens[1].ShouldContain("Encoding:");
        session.Screens[1].ShouldContain("Auto, utf-8, utf-16");
        session.Screens[2].ShouldNotContain("Encoding:");
        session.Screens[2].ShouldContain("café au lait");
        session.StatusLine.ShouldContain("windows-1252");
        session.StatusLine.ShouldContain("Ln 2/3  Col 4");
    }

    [Fact]
    public void The_encoding_dialog_starts_from_what_it_is_set_to()
    {
        var session = new ViewerSession(CafeLines, fileEncoding: Windows1252, encoding: Windows1252)
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s => s.Press(new Key('e')))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain("Encoding: windows-1252");
    }

    [Fact]
    public void An_encoding_that_is_not_one_leaves_the_dialog_open_and_says_so()
    {
        string? top = null;

        var session = new ViewerSession(CafeLines, fileEncoding: Windows1252)
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s => s.Press(new Key('e')))
            .Step(s =>
            {
                s.Press(Key.A.WithCtrl);
                s.Type("klingon");
                s.Press(Key.Enter);
            })
            .Step(s =>
            {
                s.Capture();
                top = s.TopView;
                s.Press(Key.Esc);
            })
            .Run();

        top.ShouldBe("EncodingDialog");
        session.Screens[0].ShouldContain("'klingon' is not an encoding");
        session.Screens[0].ShouldNotContain("café");
    }

    [Fact]
    public void Esc_closes_the_encoding_dialog_without_changing_it()
    {
        var session = new ViewerSession(CafeLines, fileEncoding: Windows1252)
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s => s.Press(new Key('e')))
            .Step(s =>
            {
                s.Press(Key.A.WithCtrl);
                s.Type("windows-1252");
                s.Press(Key.Esc);
            })
            .Step(s => s.Capture())
            .Run();

        session.Screen.ShouldNotContain("café");
        session.StatusLine.ShouldNotContain("windows-1252");
    }

    [Fact]
    public void Text_added_to_a_followed_file_is_read_as_the_encoding_chosen()
    {
        var session = new ViewerSession(CafeLines, fileEncoding: Windows1252, encoding: Windows1252, follow: true)
            .Step(s =>
            {
                File.AppendAllText(s.FilePath, "\nnaïve", Windows1252);
                s.Window.Refresh();
                s.Capture();
            })
            .Run();

        session.Screen.ShouldContain("naïve");
        session.StatusLine.ShouldContain("Ln 4/4");
    }

    [Fact]
    public void Piped_in_text_shows_the_encoding_it_is_read_as_and_can_not_be_changed()
    {
        var session = new ViewerSession("text", standardInput: true, encoding: Encoding.Unicode)
            .Wait()
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain("Syntax Highlighting");
        session.Screens[0].ShouldNotContain("Encoding...");
        session.StatusLine.ShouldContain("utf-16");
    }
}