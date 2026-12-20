using Terminal.Gui.Editor;
using Terminal.Gui.Input;

namespace TextViewer.Tests;

/// <summary>
/// The full screen viewer itself, run headless (see <see cref="ViewerSession"/>). Part of this class as the driver writes to the
/// console, which is global state.
/// </summary>
public partial class OutputTests
{
    [Fact]
    public void The_viewer_starts_at_the_top_of_the_file()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Capture())
            .Run();

        session.Screen.ShouldContain("1   TAB");
        session.StatusLine.ShouldContain("Ln 1/100");
        session.StatusLine.ShouldContain("Ctrl+F");
    }

    [Fact]
    public void Page_down_scrolls_the_text()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.PageDown))
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldNotContain("Ln 1/100");
        session.Window.Editor.HasSelection.ShouldBeFalse();
    }

    [Theory]
    [InlineData(2, "1 TAB")]
    [InlineData(4, "1   TAB")]
    [InlineData(8, "1       TAB")]
    public void Tabs_are_expanded_to_the_tab_width(int tabWidth, string expected)
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(10), tabWidth: tabWidth)
            .Step(s => s.Capture())
            .Run();

        session.Screen.ShouldContain(expected);
    }

    [Fact]
    public void The_tab_width_can_be_changed_from_the_options_menu()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(10), tabWidth: 4)
            .Step(s => s.Capture())
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s => s.Capture())
            .Step(s =>
            {
                // Line Numbers, Word Wrap, Syntax Highlighting, Follow, then the tab widths 2, 4 and 8
                for (var i = 0; i < 6; i++)
                    s.Press(Key.CursorDown);
                s.Press(Key.Enter);
                s.Capture();
            })
            .Run();

        session.Screens[0].ShouldContain("1   TAB");
        session.Screens[1].ShouldContain("(o) Tab Width 4");
        session.Screens[2].ShouldContain("1       TAB");
    }

    [Fact]
    public void Line_numbers_are_hidden_unless_asked_for()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Capture())
            .Run();

        session.Window.Editor.GutterOptions.ShouldBe(GutterOptions.None);
        session.Screen.ShouldNotContain("  1 1");
    }

    [Fact]
    public void Line_numbers_are_shown_when_asked_for()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), lineNumbers: true)
            .Step(s => s.Capture())
            .Run();

        session.Window.Editor.GutterOptions.ShouldBe(GutterOptions.LineNumbers);
        session.Screen.ShouldContain("  1 1   TAB");
        session.Screen.ShouldContain(" 12 12  TAB");
    }

    [Fact]
    public void Line_numbers_can_be_switched_on_and_off_from_the_options_menu()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Step(s =>
            {
                s.Press(Key.O.WithAlt);
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("☐ Line Numbers");
        session.Screens[1].ShouldContain("  1 1   TAB");
        session.Screens[2].ShouldNotContain("  1 1   TAB");
    }

    [Fact]
    public void Word_wrap_can_be_switched_on_from_the_options_menu()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(10))
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Press(Key.CursorDown);
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Run();

        session.Window.Editor.WordWrap.ShouldBeTrue();
    }

    [Fact]
    public void Ctrl_F_opens_the_find_dialog()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("Find:");
        session.Screens[0].ShouldContain("Match case");
        session.Screens[0].ShouldContain("Next");
        session.Screens[0].ShouldContain("Previous");
        session.Screens[0].ShouldContain("Close");
        session.Screens[1].ShouldNotContain("Match case");
    }

    [Fact]
    public void Enter_in_the_find_dialog_finds_the_next_match_and_leaves_the_dialog_open()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 10/100");
        session.Screens[0].ShouldContain("Match case");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 20/100");
    }

    [Fact]
    public void The_find_buttons_search_forwards_and_backwards()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s =>
            {
                s.Press(new Key('n').WithAlt);
                s.Press(new Key('n').WithAlt);
                s.Press(new Key('n').WithAlt);
                s.Capture();
                s.Press(new Key('p').WithAlt);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 30/100");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 20/100");
    }

    [Fact]
    public void F3_and_Shift_F3_move_between_matches_once_the_dialog_is_closed()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.F3);
                s.Capture();
                s.Press(Key.F3);
                s.Capture();
                s.Press(Key.F3.WithShift);
                s.Capture();
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 10/100");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 20/100");
        session.Screens[2].StatusLineOf().ShouldContain("Ln 30/100");
        session.Screens[3].StatusLineOf().ShouldContain("Ln 20/100");
    }

    [Fact]
    public void Searching_wraps_around_the_end_of_the_file()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s =>
            {
                // Previous from the first match wraps to the last (line 100)
                s.Press(Key.F3.WithShift);
                s.Capture();
                s.Press(Key.F3);
                s.Capture();
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 100/100");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 10/100");
    }

    [Fact]
    public void The_find_dialog_says_when_nothing_matches()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("no such text"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screen.Contains("Not found").ShouldBeTrue(session.Screen);
        session.StatusLine.ShouldContain("Ln 1/100");
    }

    [Fact]
    public void The_find_is_case_insensitive_unless_match_case_is_ticked()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("NEEDLE"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Capture();
                s.Press(new Key('m').WithAlt);
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 10/100");
        session.Screens[1].ShouldContain("Not found");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 10/100");
    }

    [Fact]
    public void The_find_dialog_remembers_the_last_search()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("TAB needle"))
            .Step(s => s.Press(Key.Esc))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screen.Contains("Find: TAB needle").ShouldBeTrue(session.Screen);
    }

    [Fact]
    public void Jumping_to_the_end_after_a_find_clears_the_match_rather_than_extending_it()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s =>
            {
                s.Window.Editor.HasSelection.ShouldBeTrue();
                s.Press(Key.End.WithCtrl);
                s.Capture();
            })
            .Run();

        session.Window.Editor.HasSelection.ShouldBeFalse();
        session.StatusLine.ShouldContain("Ln 100/100");
        session.Screen.ShouldContain("100 TAB needle");
    }

    [Fact]
    public void Ctrl_Home_returns_to_the_top()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.End.WithCtrl))
            .Step(s => s.Press(Key.Home.WithCtrl))
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Ln 1/100");
    }

    private const string CSharp = "public class Foo\n{\n    // a comment\n    private string _name = \"text\";\n}\n";

    [Fact]
    public void Syntax_None_switches_highlighting_off()
    {
        var session = new ViewerSession(CSharp, syntax: "None", extension: ".cs")
            .Step(s => s.Capture())
            .Run();

        session.AttributeOf("class").ShouldBe(session.AttributeOf("Foo"));
        session.Window.Editor.HighlightingDefinition.ShouldBeNull();
        session.StatusLine.ShouldContain("Plain text");
    }

    [Fact]
    public void Auto_highlights_by_the_file_extension()
    {
        var session = new ViewerSession(CSharp, syntax: "Auto", extension: ".cs")
            .Step(s => s.Capture())
            .Run();

        session.AttributeOf("class").ShouldNotBe(session.AttributeOf("Foo"));
        session.AttributeOf("// a comment").ShouldNotBe(session.AttributeOf("Foo"));
        session.AttributeOf("\"text\"").ShouldNotBe(session.AttributeOf("Foo"));
        session.Window.Editor.HighlightingDefinition!.Name.ShouldBe("C#");
        session.StatusLine.ShouldContain("C#");
    }

    [Fact]
    public void Auto_leaves_a_file_with_no_known_language_plain()
    {
        var session = new ViewerSession(CSharp, syntax: "Auto", extension: ".txt")
            .Step(s => s.Capture())
            .Run();

        session.Window.Editor.HighlightingDefinition.ShouldBeNull();
        session.AttributeOf("class").ShouldBe(session.AttributeOf("Foo"));
    }

    [Fact]
    public void A_language_can_be_named_whatever_the_extension()
    {
        var session = new ViewerSession(CSharp, syntax: "c#", extension: ".txt")
            .Step(s => s.Capture())
            .Run();

        session.AttributeOf("class").ShouldNotBe(session.AttributeOf("Foo"));
        session.Window.Editor.HighlightingDefinition!.Name.ShouldBe("C#");
    }

    [Fact]
    public void Syntax_highlighting_can_be_switched_on_and_off_from_the_options_menu()
    {
        Terminal.Gui.Drawing.Attribute? keywordOn = null, plainOn = null, keywordOff = null, plainOff = null;

        var session = new ViewerSession(CSharp, syntax: "None", extension: ".cs")
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Capture();
                // Line Numbers, Word Wrap, then Syntax Highlighting
                s.Press(Key.CursorDown);
                s.Press(Key.CursorDown);
                s.Press(Key.Enter);
            })
            .Step(s =>
            {
                s.Capture();
                keywordOn = s.AttributeOf("class");
                plainOn = s.AttributeOf("Foo");
            })
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Press(Key.CursorDown);
                s.Press(Key.CursorDown);
                s.Press(Key.Enter);
            })
            .Step(s =>
            {
                s.Capture();
                keywordOff = s.AttributeOf("class");
                plainOff = s.AttributeOf("Foo");
            })
            .Run();

        session.Screens[0].ShouldContain("☐ Syntax Highlighting");
        keywordOn.ShouldNotBe(plainOn);
        session.Screens[1].ShouldContain("C#");
        keywordOff.ShouldBe(plainOff);
        session.Screens[2].ShouldContain("Plain text");
    }
    [Theory]
    [InlineData(1, 1, "Ln 1/100  Col 1")]
    [InlineData(25, 1, "Ln 25/100  Col 1")]
    [InlineData(25, 4, "Ln 25/100  Col 4")]
    [InlineData(100, 2, "Ln 100/100  Col 2")]
    [InlineData(500, 1, "Ln 100/100  Col 1")]
    [InlineData(10, 99, "Ln 10/100  Col 14")]
    public void The_viewer_starts_at_the_line_and_column_asked_for(int line, int column, string expectedStatus)
    {
        // Lines look like "10<tab>TAB needle" (every tenth) or "25<tab>TAB", and the column is a character, not a screen, column
        var session = new ViewerSession(ViewerSession.NumberedLines(100), line: line, column: column)
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain(expectedStatus);
        session.Window.Editor.HasSelection.ShouldBeFalse();
    }

    [Fact]
    public void The_line_asked_for_is_scrolled_into_view()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), line: 80)
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Ln 80/100");
        session.Screen.ShouldContain("80  TAB needle");
    }

    [Fact]
    public void Searching_carries_on_from_the_starting_position()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), line: 25)
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 30/100");
    }

    [Fact]
    public void Ctrl_Q_quits()
    {
        // Nothing else ends the viewer here, so this only finishes if Ctrl+Q works (otherwise the session times out)
        new ViewerSession(ViewerSession.NumberedLines(10))
            .Step(s => s.Press(Key.Q.WithCtrl))
            .Run(stopAfterSteps: false);
    }
}

internal static class ScreenExtensions
{
    /// <summary>The last non blank line of a captured screen - the status bar</summary>
    public static string StatusLineOf(this string screen) => screen.Split('\n').Last(l => l.Trim().Length > 0);
}
