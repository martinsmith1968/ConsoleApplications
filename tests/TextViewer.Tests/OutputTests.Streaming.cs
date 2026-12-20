using Terminal.Gui.Input;

namespace TextViewer.Tests;

/// <summary>
/// Text that arrives over time (what is piped in) : read on another thread, and added by the viewer. <see cref="ViewerSession.Wait"/> lets it arrive.
/// </summary>
public partial class OutputTests
{
    [Fact]
    public void Piped_in_text_shows_as_it_arrives_without_moving_the_view()
    {
        var session = new ViewerSession("first\nsecond\n", standardInput: true, endOfInput: false)
            .Wait()
            .Step(s => s.Capture())
            .Step(s => s.Input!.Push("third\n"))
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("first");
        session.Screens[0].StatusLineOf().ShouldContain("Ln 1/3");
        session.Screens[0].StatusLineOf().ShouldContain("[receiving]");
        session.Screens[1].ShouldContain("third");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 1/4");
        session.Screens[1].StatusLineOf().ShouldContain("[receiving]");
    }

    [Fact]
    public void Following_piped_in_text_stays_at_the_end()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), standardInput: true, endOfInput: false, follow: true)
            .Wait()
            .Step(s => s.Capture())
            .Step(s => s.Input!.Push("\n101\tTAB\n102\tTAB"))
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("Ln 100/100");
        session.Screens[0].StatusLineOf().ShouldContain("[following]");
        session.Screens[1].StatusLineOf().ShouldContain("Ln 102/102");
        session.Screens[1].ShouldContain("102 TAB");
    }

    [Fact]
    public void The_end_of_the_input_is_shown()
    {
        var session = new ViewerSession("one\ntwo", standardInput: true, endOfInput: false)
            .Wait()
            .Step(s => s.Capture())
            .Step(s => s.Input!.Complete())
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].StatusLineOf().ShouldContain("[receiving]");
        session.Screens[1].StatusLineOf().ShouldContain("[end of input]");
        session.Screens[1].StatusLineOf().ShouldNotContain("[receiving]");
    }

    [Fact]
    public void A_pipe_that_breaks_is_the_end_of_the_input_not_an_error()
    {
        var session = new ViewerSession("one\ntwo", standardInput: true, endOfInput: false)
            .Wait()
            .Step(s => s.Input!.Break())
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("[end of input]");
        session.Screen.ShouldContain("two");
    }

    [Fact]
    public void Moving_away_from_the_end_stops_following_piped_in_text()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), standardInput: true, endOfInput: false, follow: true)
            .Wait()
            .Step(s => s.Press(Key.PageUp))
            .Step(s => s.Input!.Push("\n101\tTAB"))
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Window.Following.ShouldBeFalse();
        session.StatusLine.ShouldContain("/101");
        session.StatusLine.ShouldNotContain("Ln 101/101");
        session.StatusLine.ShouldContain("[receiving]");
    }

    [Fact]
    public void Shift_F_follows_piped_in_text_from_then_on()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100), standardInput: true, endOfInput: false)
            .Wait()
            .Step(s => s.Press(Key.F.WithShift))
            .Step(s => s.Input!.Push("\n101\tTAB"))
            .Wait()
            .Step(s => s.Capture())
            .Run();

        session.Window.Following.ShouldBeTrue();
        session.StatusLine.ShouldContain("Ln 101/101");
        session.StatusLine.ShouldContain("[following]");
    }

    [Fact]
    public void Piped_in_text_can_be_followed_from_the_options_menu()
    {
        var session = new ViewerSession("one\ntwo", standardInput: true, endOfInput: false)
            .Wait()
            .Step(s => s.Press(Key.O.WithAlt))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain("Follow");
    }

    [Fact]
    public void A_find_match_stays_selected_while_text_arrives()
    {
        // Read while the viewer is running - the editor drops its selection as it shuts down
        var hasSelection = false;
        var selectedText = "";

        var session = new ViewerSession(ViewerSession.NumberedLines(100), standardInput: true, endOfInput: false)
            .Wait()
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s => s.Input!.Push("\n101\tTAB"))
            .Wait()
            .Step(s =>
            {
                hasSelection = s.Window.Editor.HasSelection;
                selectedText = s.Window.Editor.SelectedText;
                s.Capture();
            })
            .Run();

        hasSelection.ShouldBeTrue();
        selectedText.ShouldBe("needle");
        session.StatusLine.ShouldContain("Ln 10/101");
    }
    [Fact]
    public void A_lot_of_text_arriving_quickly_all_arrives_in_order()
    {
        var session = new ViewerSession("", standardInput: true, endOfInput: false)
            .Step(s =>
            {
                for (var i = 1; i <= 2000; i++)
                    s.Input!.Push($"line {i}\n");

                s.Input!.Complete();
            })
            .Wait(600)
            .Step(s => s.Capture())
            .Run();

        // 2000 lines, and the empty one after the last newline
        session.StatusLine.ShouldContain("Ln 1/2001");
        session.StatusLine.ShouldContain("[end of input]");
        session.Window.Editor.Document!.GetLineByNumber(2000).Length.ShouldBe("line 2000".Length);
        session.Window.Editor.Document!.GetText(session.Window.Editor.Document.GetLineByNumber(1)).ShouldBe("line 1");
    }

    [Fact]
    public void Quitting_while_text_is_still_arriving_works()
    {
        // Nothing else ends the viewer here, so this only finishes if Ctrl+Q works while the reader is still waiting for input
        new ViewerSession("one", standardInput: true, endOfInput: false)
            .Wait()
            .Step(s => s.Press(Key.Q.WithCtrl))
            .Run(stopAfterSteps: false);
    }
}
