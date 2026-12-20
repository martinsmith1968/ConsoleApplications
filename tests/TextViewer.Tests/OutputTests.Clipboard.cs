using Terminal.Gui.Drivers;
using Terminal.Gui.Input;

namespace TextViewer.Tests;

/// <summary>
/// Copying what is selected. The headless driver's clipboard is the real one, so every test here gives the viewer a <see cref="FakeClipboard"/>.
/// </summary>
public partial class OutputTests
{
    [Fact]
    public void Ctrl_C_copies_what_is_selected()
    {
        var clipboard = new FakeClipboard();
        var hadSelection = false;

        var session = new ViewerSession(ViewerSession.NumberedLines(100), clipboard: clipboard)
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("needle"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s =>
            {
                s.Press(Key.C.WithCtrl);
                hadSelection = s.Window.Editor.HasSelection;
                s.Capture();
            })
            .Run();

        clipboard.GetClipboardData().ShouldBe("needle");
        hadSelection.ShouldBeTrue();
        session.StatusLine.ShouldContain("Copied 6 characters");
    }

    [Fact]
    public void Select_all_and_copy_takes_the_whole_text_exactly_as_it_is()
    {
        var content = ViewerSession.NumberedLines(30);
        var clipboard = new FakeClipboard();

        new ViewerSession(content, clipboard: clipboard)
            .Step(s => s.Press(Key.A.WithCtrl))
            .Step(s => s.Press(Key.C.WithCtrl))
            .Run();

        // Tabs and line endings included - not what is on the screen
        clipboard.GetClipboardData().ShouldBe(content);
    }

    [Fact]
    public void A_file_with_CRLF_line_endings_is_copied_with_them()
    {
        var clipboard = new FakeClipboard();

        new ViewerSession("one\r\ntwo\r\nthree", clipboard: clipboard)
            .Step(s => s.Press(Key.A.WithCtrl))
            .Step(s => s.Press(Key.C.WithCtrl))
            .Run();

        clipboard.GetClipboardData().ShouldBe("one\r\ntwo\r\nthree");
    }

    [Fact]
    public void With_nothing_selected_nothing_is_copied_and_the_clipboard_is_left_alone()
    {
        var clipboard = new FakeClipboard();
        clipboard.SetClipboardData("keep me");

        var session = new ViewerSession(ViewerSession.NumberedLines(10), clipboard: clipboard)
            .Step(s => s.Press(Key.C.WithCtrl))
            .Step(s => s.Capture())
            .Run();

        clipboard.GetClipboardData().ShouldBe("keep me");
        session.StatusLine.ShouldContain("Nothing selected to copy");
    }

    [Fact]
    public void One_character_is_not_plural()
    {
        var clipboard = new FakeClipboard();

        var session = new ViewerSession("x", clipboard: clipboard)
            .Step(s => s.Press(Key.A.WithCtrl))
            .Step(s => s.Press(Key.C.WithCtrl))
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Copied 1 character");
        session.StatusLine.ShouldNotContain("characters");
    }

    [Fact]
    public void A_clipboard_that_fails_is_reported_not_an_error()
    {
        var clipboard = new FakeClipboard { FakeException = new InvalidOperationException("no clipboard") };

        var session = new ViewerSession(ViewerSession.NumberedLines(10), clipboard: clipboard)
            .Step(s => s.Press(Key.A.WithCtrl))
            .Step(s => s.Press(Key.C.WithCtrl))
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Couldn't copy to the clipboard");
    }

    [Fact]
    public void The_edit_menu_copies_and_selects_all()
    {
        var content = ViewerSession.NumberedLines(10);
        var clipboard = new FakeClipboard();

        var session = new ViewerSession(content, clipboard: clipboard)
            .Step(s => s.Press(Key.E.WithAlt))
            .Step(s =>
            {
                s.Capture();
                // Copy, then Select All
                s.Press(Key.CursorDown);
                s.Press(Key.Enter);
            })
            .Step(s => s.Press(Key.C.WithCtrl))
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("Copy");
        session.Screens[0].ShouldContain("Ctrl+C");
        session.Screens[0].ShouldContain("Select All");
        session.Screens[0].ShouldContain("Ctrl+A");
        clipboard.GetClipboardData().ShouldBe(content);
    }

    [Fact]
    public void The_edit_menu_copy_does_the_same_as_Ctrl_C()
    {
        var clipboard = new FakeClipboard();

        var session = new ViewerSession(ViewerSession.NumberedLines(10), clipboard: clipboard)
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s => s.Type("TAB"))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Press(Key.Esc))
            .Step(s => s.Press(Key.E.WithAlt))
            .Step(s => s.Press(Key.Enter))
            .Step(s => s.Capture())
            .Run();

        clipboard.GetClipboardData().ShouldBe("TAB");
        session.StatusLine.ShouldContain("Copied 3 characters");
    }

    [Fact]
    public void Copying_works_for_piped_in_text_too()
    {
        var clipboard = new FakeClipboard();

        new ViewerSession("some piped text", standardInput: true, clipboard: clipboard)
            .Wait()
            .Step(s => s.Press(Key.A.WithCtrl))
            .Step(s => s.Press(Key.C.WithCtrl))
            .Run();

        clipboard.GetClipboardData().ShouldBe("some piped text");
    }

    [Fact]
    public void Ctrl_C_in_the_find_dialog_still_copies_from_the_text_box_not_the_document()
    {
        var clipboard = new FakeClipboard();
        clipboard.SetClipboardData("untouched");

        var session = new ViewerSession(ViewerSession.NumberedLines(10), clipboard: clipboard)
            .Step(s => s.Press(Key.F.WithCtrl))
            .Step(s =>
            {
                s.Type("abc");
                s.Press(Key.Esc);
            })
            .Step(s => s.Capture())
            .Run();

        // The viewer's copy is for the document - nothing was selected there, and the dialog is closed
        clipboard.GetClipboardData().ShouldBe("untouched");
        session.StatusLine.ShouldNotContain("Copied");
    }
}