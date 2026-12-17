using Terminal.Gui.Input;

namespace TextViewer.Tests;

/// <summary>Find : counting the matches, whole word and regular expression searches, and every match being highlighted</summary>
public partial class OutputTests
{
    private const string Cats = "cat concatenate cat\ncat";

    [Fact]
    public void The_status_bar_and_the_dialog_say_which_match_of_how_many()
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
            .Step(s =>
            {
                s.Press(Key.F3);
                s.Capture();
                s.Press(Key.F3.WithShift);
                s.Capture();
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("[match 1 of 10]");
        session.Screens[0].ShouldContain("Match 1 of 10");
        session.Screens[1].StatusLineOf().ShouldContain("[match 2 of 10]");
        session.Screens[1].ShouldContain("Match 2 of 10");
        session.Screens[2].StatusLineOf().ShouldContain("[match 3 of 10]");
        session.Screens[3].StatusLineOf().ShouldContain("[match 2 of 10]");
    }

    [Fact]
    public void The_count_wraps_round_with_the_search()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s =>
            {
                s.Press(Key.F3.WithShift);
                s.Capture();
                s.Press(Key.F3);
                s.Capture();
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("[match 10 of 10]");
        session.Screens[1].StatusLineOf().ShouldContain("[match 1 of 10]");
    }

    [Fact]
    public void A_huge_number_of_matches_is_counted_up_to_a_limit()
    {
        var session = new ViewerSession(string.Join("\n", Enumerable.Repeat("x", 20000)))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("x"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("[match 1 of 10000+]");
    }

    [Fact]
    public void The_match_note_goes_when_the_cursor_moves_away_from_the_match()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.CursorDown);
                s.Capture();
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("[match 1 of 10]");
        session.Screens[1].StatusLineOf().ShouldNotContain("[match");
    }

    [Fact]
    public void Whole_word_leaves_out_matches_inside_other_words()
    {
        var session = new ViewerSession(Cats)
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("cat"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Capture();
                s.Press(new Key('w').WithAlt);
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        // Four "cat"s, one of them inside "concatenate" - which isn't counted (or stopped at) as a whole word
        session.Screens[0].ShouldContain("Match 1 of 4");
        session.Screens[1].ShouldContain("Match 2 of 3");
        session.Screens[1].ShouldContain("☑ Whole word");
    }

    [Fact]
    public void A_regular_expression_can_be_searched_for()
    {
        var session = new ViewerSession("a1 b22 c333\n")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type(@"\d+"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Capture();
                s.Press(new Key('r').WithAlt);
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain("Not found");
        session.Screens[0].ShouldContain("☐ Regex");
        session.Screens[1].ShouldContain("Match 1 of 3");
        session.Screens[1].ShouldContain("☑ Regex");
        session.Screens[2].ShouldContain("Match 2 of 3");
        session.Window.Editor.SelectedText.ShouldBe("");
    }

    [Fact]
    public void A_regular_expression_that_is_not_one_is_reported_and_the_dialog_stays_open()
    {
        string? top = null;

        var session = new ViewerSession("a(b\n")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Type("(");
                s.Press(new Key('r').WithAlt);
                s.Press(Key.Enter);
            })
            .Step(s =>
            {
                s.Capture();
                top = s.TopView;
                s.Press(Key.Esc);
            })
            .Run();

        top.ShouldBe("FindDialog");
        session.Screens[0].ShouldContain("Not a valid regular expression");
    }

    [Fact]
    public void A_pattern_that_matches_nothing_in_particular_does_not_hang_the_search()
    {
        var session = new ViewerSession("abc\nabc\n")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Type("x*");
                s.Press(new Key('r').WithAlt);
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        // Whatever it makes of a pattern that matches the empty string, it comes back with an answer - and the dialog is still there to show it
        session.Screens[0].ShouldContain("Find: x*");
        session.Screens[0].ShouldContain("☑ Regex");
        (session.Screens[0].Contains("Match ") || session.Screens[0].Contains("Not found")).ShouldBeTrue(session.Screens[0]);
    }

    [Fact]
    public void F3_goes_on_using_the_regular_expression_and_whole_word_options_once_the_dialog_is_closed()
    {
        var session = new ViewerSession("a1 b22 c333\ncat concatenate cat\n")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Type(@"\d+");
                s.Press(new Key('r').WithAlt);
                s.Press(Key.Enter);
                s.Press(Key.Esc);
            })
            .Step(s =>
            {
                s.Press(Key.F3);
                s.Capture();
                s.Press(Key.F3.WithShift);
                s.Capture();
            })
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("[match 2 of 3]");
        session.Screens[1].StatusLineOf().ShouldContain("[match 1 of 3]");
    }

    [Fact]
    public void The_options_are_remembered_when_the_dialog_is_opened_again()
    {
        var session = new ViewerSession("text")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Press(new Key('w').WithAlt);
                s.Press(new Key('r').WithAlt);
                s.Press(Key.Esc);
            })
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain("☐ Match case");
        session.Screens[0].ShouldContain("☑ Whole word");
        session.Screens[0].ShouldContain("☑ Regex");
    }

    [Fact]
    public void A_selection_is_taken_into_a_regular_expression_as_it_is_not_as_a_pattern()
    {
        var session = new ViewerSession("a.b a.b axb\n")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Type("a.b");
                s.Press(Key.Enter);
                s.Press(new Key('r').WithAlt);
                s.Press(Key.Esc);
            })
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Enter);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain(@"Find: a\.b");
        session.Screens[1].ShouldContain("Match 2 of 2");
    }

    [Fact]
    public void Every_match_in_view_is_highlighted_not_just_the_one_selected()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Capture())
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s =>
            {
                s.Press(Key.Enter);
                s.Press(Key.Esc);
            })
            .Step(s => s.Capture())
            .Run();

        // Before searching nothing stands out. After, the other "needle" in view (the second) is coloured as a match, though it isn't the one selected
        session.Screens[0].ShouldContain("needle");
        var plain = session.AttributeOf("TAB");
        session.AttributeOf("needle", occurrence: 2).ShouldNotBe(plain);
    }

    [Fact]
    public void A_check_box_hotkey_ticks_it_without_taking_the_focus_from_the_text_box()
    {
        var session = new ViewerSession("a1 b22 c333\n")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                // The options first, then the text - which has to still be going into the text box
                s.Press(new Key('r').WithAlt);
                s.Press(new Key('m').WithAlt);
                s.Type(@"\d+");
                s.Press(Key.Enter);
                s.Capture();
                s.Press(new Key('m').WithAlt);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain(@"Find: \d+");
        session.Screens[0].ShouldContain("Match 1 of 3");
        session.Screens[0].ShouldContain("☑ Match case");
        session.Screens[0].ShouldContain("☑ Regex");
        session.Screens[1].ShouldContain("☐ Match case");
        session.Screens[1].ShouldContain(@"Find: \d+");
    }

    [Fact]
    public void Tabbing_to_a_check_box_and_pressing_space_still_ticks_it()
    {
        var session = new ViewerSession("text")
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Type("t");
                s.Press(Key.Tab);
                s.Press(Key.Space);
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain("☑ Match case");
        session.Screens[0].ShouldContain("Find: t");
    }

    [Fact]
    public void Nothing_is_highlighted_before_a_search()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Capture())
            .Run();

        session.AttributeOf("needle", occurrence: 2).ShouldBe(session.AttributeOf("TAB"));
    }
}