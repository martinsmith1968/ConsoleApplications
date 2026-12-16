using System.Text;
using Terminal.Gui.Input;
using TextViewer.Services;

namespace TextViewer.Tests;

/// <summary>Reading what is added to a file (<see cref="TailReader"/>), and the viewer following it</summary>
public partial class OutputTests
{
    private sealed class TempFile : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

        public TempFile(string content = "") => File.WriteAllText(Path, content);

        public void Dispose() => File.Delete(Path);
    }

    //----------------------------------------------------------------------------------------------
    // TailReader

    [Fact]
    public void The_tail_reader_reads_all_of_a_file_and_then_nothing_new()
    {
        using var file = new TempFile("one\ntwo\n");
        var reader = new TailReader(file.Path);

        reader.ReadAll().ShouldBe("one\ntwo\n");
        reader.ReadNew().IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void The_tail_reader_returns_what_was_added()
    {
        using var file = new TempFile("one\n");
        var reader = new TailReader(file.Path);
        reader.ReadAll();

        File.AppendAllText(file.Path, "two\n");
        var first = reader.ReadNew();
        File.AppendAllText(file.Path, "three\nfour");
        var second = reader.ReadNew();

        first.ShouldBe(new TailUpdate("two\n", Reset: false));
        second.ShouldBe(new TailUpdate("three\nfour", Reset: false));
        reader.ReadNew().IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void The_tail_reader_starts_again_when_the_file_is_truncated()
    {
        using var file = new TempFile("a long first line\nand another\n");
        var reader = new TailReader(file.Path);
        reader.ReadAll();

        File.WriteAllText(file.Path, "new\n");

        reader.ReadNew().ShouldBe(new TailUpdate("new\n", Reset: true));

        File.AppendAllText(file.Path, "more\n");
        reader.ReadNew().ShouldBe(new TailUpdate("more\n", Reset: false));
    }

    [Fact]
    public void The_tail_reader_joins_a_character_split_between_two_reads()
    {
        using var file = new TempFile("a");
        var reader = new TailReader(file.Path);
        reader.ReadAll();

        // The euro sign is the three bytes E2 82 AC - the first one arrives alone
        using (var stream = new FileStream(file.Path, FileMode.Append))
            stream.Write([0xE2]);
        var half = reader.ReadNew();

        using (var stream = new FileStream(file.Path, FileMode.Append))
            stream.Write([0x82, 0xAC]);
        var rest = reader.ReadNew();

        half.Text.ShouldBe("");
        rest.Text.ShouldBe("€");
    }

    [Fact]
    public void The_tail_reader_uses_the_encoding_the_byte_order_mark_says()
    {
        using var file = new TempFile();
        File.WriteAllText(file.Path, "héllo", Encoding.Unicode);
        var reader = new TailReader(file.Path);

        reader.ReadAll().ShouldBe("héllo");

        File.AppendAllText(file.Path, " wörld", Encoding.Unicode);
        reader.ReadNew().Text.ShouldBe(" wörld");
    }

    [Fact]
    public void The_tail_reader_drops_a_UTF8_byte_order_mark()
    {
        using var file = new TempFile();
        File.WriteAllText(file.Path, "text", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        new TailReader(file.Path).ReadAll().ShouldBe("text");
    }

    [Fact]
    public void The_tail_reader_reports_a_deleted_file_as_missing_not_as_an_error()
    {
        using var file = new TempFile("one\n");
        var reader = new TailReader(file.Path);
        reader.ReadAll();

        File.Delete(file.Path);

        reader.ReadNew().Missing.ShouldBeTrue();
        reader.ReadNew().Missing.ShouldBeTrue();
        reader.ReadNew().IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void The_tail_reader_reads_a_file_that_comes_back_from_the_start()
    {
        using var file = new TempFile("the original text, which is long\n");
        var reader = new TailReader(file.Path);
        reader.ReadAll();

        File.Delete(file.Path);
        reader.ReadNew().Missing.ShouldBeTrue();

        // Longer than the old one, so it can't be told from an append by its length
        File.WriteAllText(file.Path, "a replacement file that is rather longer than the original was\n");
        var update = reader.ReadNew();

        update.ShouldBe(new TailUpdate("a replacement file that is rather longer than the original was\n", Reset: true));
        reader.ReadNew().IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void The_tail_reader_skips_a_file_that_is_locked_for_the_moment()
    {
        using var file = new TempFile("one\n");
        var reader = new TailReader(file.Path);
        reader.ReadAll();

        using (new FileStream(file.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            reader.ReadNew().IsEmpty.ShouldBeTrue();

        File.AppendAllText(file.Path, "two\n");
        reader.ReadNew().Text.ShouldBe("two\n");
    }

    //----------------------------------------------------------------------------------------------
    // The viewer

    [Fact]
    public void Following_starts_at_the_end_whatever_line_was_asked_for()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true, line: 5)
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Ln 100/100");
        session.StatusLine.ShouldContain("[following]");
        session.Screen.ShouldContain("100 TAB needle");
        session.Window.Following.ShouldBeTrue();
    }

    [Fact]
    public void Text_added_to_the_file_appears_and_the_view_stays_at_the_end()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s => File.AppendAllText(s.FilePath, "\n101\tTAB\n102\tTAB"))
            .Step(s =>
            {
                s.Window.Refresh();
                s.Capture();
            })
            .Run();

        session.StatusLine.ShouldContain("Ln 102/102");
        session.StatusLine.ShouldContain("[following]");
        session.Screen.ShouldContain("102 TAB");
        session.Window.Editor.HasSelection.ShouldBeFalse();
    }

    [Fact]
    public void The_file_is_checked_for_new_text_every_poll_interval()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s => File.AppendAllText(s.FilePath, "\n101\tTAB"))
            .Step(s => Thread.Sleep(300))
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Ln 101/101");
        session.Screen.ShouldContain("101 TAB");
    }

    [Fact]
    public void Without_following_new_text_is_added_but_the_view_stays_where_it_was()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), line: 7)
            .Step(s => File.AppendAllText(s.FilePath, "\n101\tTAB\n102\tTAB"))
            .Step(s =>
            {
                s.Window.Refresh();
                s.Capture();
            })
            .Run();

        session.StatusLine.ShouldContain("Ln 7/102");
        session.StatusLine.ShouldNotContain("[following]");
    }

    [Fact]
    public void Nothing_is_added_while_not_following_until_asked_to_refresh()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => File.AppendAllText(s.FilePath, "\n101\tTAB"))
            .Step(s => Thread.Sleep(300))
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Ln 1/100");
    }

    [Theory]
    [InlineData("Up")]
    [InlineData("PageUp")]
    [InlineData("Ctrl+Home")]
    public void Moving_away_from_the_end_stops_following(string key)
    {
        var pressed = key switch
        {
            "Up" => Key.CursorUp,
            "PageUp" => Key.PageUp,
            _ => Key.Home.WithCtrl
        };

        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s => s.Press(pressed))
            .Step(s =>
            {
                File.AppendAllText(s.FilePath, "\n101\tTAB");
                s.Window.Refresh();
                s.Capture();
            })
            .Run();

        session.Window.Following.ShouldBeFalse();
        session.StatusLine.ShouldNotContain("[following]");
        session.StatusLine.ShouldContain("/101");
        session.StatusLine.ShouldNotContain("Ln 101/101");
    }

    [Fact]
    public void Jumping_to_the_end_does_not_stop_following()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s => s.Press(Key.End.WithCtrl))
            .Step(s => s.Capture())
            .Run();

        session.Window.Following.ShouldBeTrue();
        session.StatusLine.ShouldContain("[following]");
    }

    [Fact]
    public void Shift_F_switches_following_on_and_off()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithShift))
            .Step(s => s.Capture())
            .Step(s => s.Press(Key.F.WithShift))
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 100/100");
        session.Screens[0].StatusLineOf().ShouldContain("[following]");
        session.Screens[1].StatusLineOf().ShouldNotContain("[following]");
        session.Window.Following.ShouldBeFalse();
    }

    [Fact]
    public void A_typed_capital_F_switches_following_on()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(new Key('F')))
            .Step(s => s.Capture())
            .Run();

        session.Window.Following.ShouldBeTrue();
    }

    [Fact]
    public void A_lower_case_f_does_nothing()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(new Key('f')))
            .Step(s => s.Capture())
            .Run();

        session.Window.Following.ShouldBeFalse();
    }

    [Fact]
    public void Following_can_be_switched_on_from_the_options_menu()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Capture();
                // Line Numbers, Word Wrap, Syntax Highlighting, then Follow
                for (var i = 0; i < 3; i++)
                    s.Press(Key.CursorDown);
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("☐ Follow");
        session.Screens[0].ShouldContain("Shift+F");
        session.Window.Following.ShouldBeTrue();
        session.StatusLine.ShouldContain("Ln 100/100");
    }

    [Fact]
    public void A_truncated_file_is_read_again_from_the_start()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s =>
            {
                File.WriteAllText(s.FilePath, "fresh 1\nfresh 2");
                s.Window.Refresh();
                s.Capture();
            })
            .Step(s =>
            {
                File.AppendAllText(s.FilePath, "\nfresh 3");
                s.Window.Refresh();
                s.Capture();
            })
            .Run();

        session.Screens[0].ShouldContain("fresh 1");
        session.Screens[0].ShouldNotContain("TAB");
        session.Screens[0].StatusLineOf().ShouldContain("Ln 2/2");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 3/3");
        session.Window.Following.ShouldBeTrue();
    }

    [Fact]
    public void A_file_that_is_deleted_while_following_stays_on_screen_and_is_not_an_error()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s =>
            {
                File.Delete(s.FilePath);
                s.Window.Refresh();
                s.Capture();
            })
            .Step(s => Thread.Sleep(300))
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("[file deleted]");
        session.Screens[0].StatusLineOf().ShouldNotContain("[following]");
        session.Screens[0].ShouldContain("100 TAB needle");
        session.StatusLine.ShouldContain("[file deleted]");
        session.Window.Following.ShouldBeTrue();
    }

    [Fact]
    public void A_file_that_comes_back_is_read_again_and_followed()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s =>
            {
                File.Delete(s.FilePath);
                s.Window.Refresh();
            })
            .Step(s =>
            {
                File.WriteAllText(s.FilePath, "rotated 1\nrotated 2");
                s.Window.Refresh();
                s.Capture();
            })
            .Step(s =>
            {
                File.AppendAllText(s.FilePath, "\nrotated 3");
                s.Window.Refresh();
                s.Capture();
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 2/2");
        session.Screens[0].StatusLineOf().ShouldContain("[following]");
        session.Screens[0].StatusLineOf().ShouldNotContain("deleted");
        session.Screens[0].ShouldContain("rotated 1");
        session.Screens[0].ShouldNotContain("TAB");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 3/3");
    }

    [Fact]
    public void The_viewer_can_still_be_used_and_quit_after_the_file_is_deleted()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), follow: true)
            .Step(s =>
            {
                File.Delete(s.FilePath);
                s.Window.Refresh();
            })
            .Step(s => s.Press(Key.PageUp))
            .Step(s => s.Capture())
            .Step(s => s.Press(Key.Q.WithCtrl))
            .Run(stopAfterSteps: false);

        // Moving away from the end stops following, so there is nothing left to show about the file
        session.Window.Following.ShouldBeFalse();
        session.StatusLine.ShouldNotContain("[file deleted]");
    }

    [Fact]
    public void Text_from_standard_input_can_not_be_followed()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), standardInput: true)
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Step(s => s.Press(Key.F.WithShift))
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("Syntax Highlighting");
        session.Screens[0].ShouldNotContain("Follow");
        session.Window.Following.ShouldBeFalse();
        session.StatusLine.ShouldContain("Ln 1/100");
    }
}
