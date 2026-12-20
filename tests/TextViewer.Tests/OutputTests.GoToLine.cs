using Terminal.Gui.Input;
using TextViewer.Services;

namespace TextViewer.Tests;

/// <summary>Ctrl+G, and the line / line:column it reads</summary>
public partial class OutputTests
{
    [Theory]
    [InlineData("5", 5, 1)]
    [InlineData("  5  ", 5, 1)]
    [InlineData("5:7", 5, 7)]
    [InlineData("5,7", 5, 7)]
    [InlineData(" 5 : 7 ", 5, 7)]
    [InlineData("120:1", 120, 1)]
    public void A_line_or_line_and_column_is_read(string text, int expectedLine, int expectedColumn)
    {
        LinePosition.TryParse(text, out var line, out var column).ShouldBeTrue();

        line.ShouldBe(expectedLine);
        column.ShouldBe(expectedColumn);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("5:")]
    [InlineData(":5")]
    [InlineData("5:0")]
    [InlineData("5:x")]
    [InlineData("1:2:3")]
    [InlineData("1.5")]
    public void Anything_else_is_not_a_position(string? text)
    {
        LinePosition.TryParse(text, out _, out _).ShouldBeFalse();
    }

    [Fact]
    public void Ctrl_G_goes_to_a_line()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.G.WithCtrl))
            .Step(s =>
            {
                s.Capture();
                s.Type("40");
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Run();

        session.Screens[0].ShouldContain("Go to Line");
        session.Screens[0].ShouldContain("(1-100)");
        session.StatusLine.ShouldContain("Ln 40/100  Col 1");
        session.Screen.ShouldNotContain("Go to Line");
        session.Screen.ShouldContain("40  TAB needle");
    }

    [Fact]
    public void A_column_can_be_given_as_well()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.G.WithCtrl))
            .Step(s =>
            {
                s.Type("40:3");
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain("Ln 40/100  Col 3");
    }

    [Theory]
    [InlineData("999", "Ln 100/100  Col 1")]
    [InlineData("5:99", "Ln 5/100  Col 6")]
    public void A_position_past_the_end_goes_to_the_end(string typed, string expectedStatus)
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.G.WithCtrl))
            .Step(s =>
            {
                s.Type(typed);
                s.Press(Key.Enter);
            })
            .Step(s => s.Capture())
            .Run();

        session.StatusLine.ShouldContain(expectedStatus);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("5:")]
    public void Something_that_is_not_a_position_leaves_the_dialog_open_and_says_so(string typed)
    {
        string? top = null;

        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.G.WithCtrl))
            .Step(s =>
            {
                s.Type(typed);
                s.Press(Key.Enter);
            })
            .Step(s =>
            {
                s.Capture();
                top = s.TopView;
                s.Press(Key.Esc);
            })
            .Step(s => s.Capture())
            .Run();

        top.ShouldBe("GoToDialog");
        session.Screens[0].ShouldContain("Not a line");
        session.StatusLine.ShouldContain("Ln 1/100  Col 1");
    }

    [Fact]
    public void Esc_closes_the_go_to_dialog_without_moving()
    {
        string? top = null;

        var session = new ViewerSession(ViewerSession.NumberedLines(100), line: 7)
            .Step(s => s.Press(Key.G.WithCtrl))
            .Step(s =>
            {
                s.Type("40");
                s.Press(Key.Esc);
            })
            .Step(s =>
            {
                s.Capture();
                top = s.TopView;
            })
            .Run();

        top.ShouldBe("ViewerWindow");
        session.StatusLine.ShouldContain("Ln 7/100");
    }

    [Fact]
    public void Go_to_Line_is_in_the_search_menu()
    {
        var session = new ViewerSession(ViewerSession.NumberedLines(100))
            .Step(s => s.Press(Key.S.WithAlt))
            .Step(s =>
            {
                s.Capture();
                s.Press(Key.Esc);
            })
            .Run();

        session.Screens[0].ShouldContain("Go to Line...");
        session.Screens[0].ShouldContain("Ctrl+G");
    }
}
