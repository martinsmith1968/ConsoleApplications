using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using TextViewer.Services;

namespace TextViewer.UI;

/// <summary>A modal "Go to Line" dialog : a line, or line:column, counting from 1. Enter goes there and closes it; Esc closes it without.</summary>
internal sealed class GoToDialog : Dialog
{
    private readonly Action<int, int> _goTo;
    private readonly TextField _text;
    private readonly Label _status;

    /// <param name="goTo">Moves to a line and column (counting from 1) - which it keeps within the text</param>
    public GoToDialog(int lineCount, Action<int, int> goTo)
    {
        _goTo = goTo;

        Title = "Go to Line";
        Width = 50;
        Height = 9;

        var label = new Label { Text = $"Line[:column] (1-{lineCount}):", X = 1, Y = 1 };
        _text = new TextField { X = Pos.Right(label) + 1, Y = 1, Width = Dim.Fill(2) };
        _status = new Label { Text = "", X = 1, Y = 2, Width = Dim.Fill(1), Height = 1 };

        Add(label, _text, _status);

        // Enter goes there - handled, so it doesn't close the dialog when the text isn't a position
        _text.Accepting += (_, e) =>
        {
            Go();
            e.Handled = true;
        };

        var go = CreateButton("_Go", Go);
        var cancel = CreateButton("_Cancel", RequestStop);

        AddButton(go);
        AddButton(cancel);

        // AddButton makes the last button the default - Enter should go
        cancel.IsDefault = false;
        go.IsDefault = true;
    }

    private static Button CreateButton(string title, Action action)
    {
        var button = new Button { Title = title };

        button.Accepting += (_, e) =>
        {
            action();
            e.Handled = true;
        };

        return button;
    }

    private void Go()
    {
        if (!LinePosition.TryParse(_text.Value, out var line, out var column))
        {
            _status.Text = "Not a line - use a number, or line:column";
            return;
        }

        _goTo(line, column);
        RequestStop();
    }
}
