using Terminal.Gui.Editor;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace TextViewer.UI;

/// <summary>A modal "Find" dialog. Next / Previous search without closing it - Esc or Close does that.</summary>
internal sealed class FindDialog : Dialog
{
    private readonly Editor _editor;
    private readonly FindState _state;
    private readonly TextField _text;
    private readonly CheckBox _matchCase;
    private readonly CheckBox _wholeWord;
    private readonly CheckBox _regex;
    private readonly Label _status;

    public FindDialog(Editor editor, FindState state)
    {
        _editor = editor;
        _state = state;

        Title = "Find";
        Width = 60;
        Height = 11;

        var label = new Label { Text = "Find:", X = 1, Y = 1 };
        _text = new TextField { X = Pos.Right(label) + 1, Y = 1, Width = Dim.Fill(2), Value = state.Text };
        _matchCase = new CheckBox { Title = "_Match case", X = 1, Y = 3, Value = ToCheckState(state.MatchCase) };
        _wholeWord = new CheckBox { Title = "_Whole word", X = Pos.Right(_matchCase) + 2, Y = 3, Value = ToCheckState(state.WholeWord) };
        _regex = new CheckBox { Title = "_Regex", X = Pos.Right(_wholeWord) + 2, Y = 3, Value = ToCheckState(state.Regex) };
        _status = new Label { Text = "", X = 1, Y = 4, Width = Dim.Fill(1), Height = 1 };

        Add(label, _text, _matchCase, _wholeWord, _regex, _status);

        // Remember what was typed even if the dialog is closed without searching
        _text.ValueChanged += (_, _) => SyncState();
        _matchCase.ValueChanged += (_, _) => SyncState();
        _wholeWord.ValueChanged += (_, _) => SyncState();
        _regex.ValueChanged += (_, _) => SyncState();

        // Enter searches from the text box and the check boxes, rather than closing the dialog (handled stops that).
        // The buttons handle their own accept, so Enter on Previous / Close does what it says.
        EventHandler<CommandEventArgs> searchOnEnter = (_, e) =>
        {
            Search(forwards: true);
            e.Handled = true;
        };
        _text.Accepting += searchOnEnter;
        _matchCase.Accepting += searchOnEnter;
        _wholeWord.Accepting += searchOnEnter;
        _regex.Accepting += searchOnEnter;

        // The check boxes' hotkeys tick them without taking the focus, so what is typed next still goes in the text box
        // (Tab to a box and Space works as usual, and moves the focus because you did)
        KeyDown += (_, key) =>
        {
            var box = key == Key.M.WithAlt ? _matchCase
                : key == Key.W.WithAlt ? _wholeWord
                : key == Key.R.WithAlt ? _regex
                : null;

            if (box is null)
                return;

            box.Value = box.Value == CheckState.Checked ? CheckState.UnChecked : CheckState.Checked;
            key.Handled = true;
        };

        var next = CreateButton("_Next", () => Search(forwards: true));
        var previous = CreateButton("_Previous", () => Search(forwards: false));
        var close = CreateButton("_Close", RequestStop);

        AddButton(next);
        AddButton(previous);
        AddButton(close);

        // AddButton makes the last button the default - Enter should search
        close.IsDefault = false;
        next.IsDefault = true;
    }

    private static CheckState ToCheckState(bool value) => value ? CheckState.Checked : CheckState.UnChecked;

    private static Button CreateButton(string title, Action action)
    {
        var button = new Button { Title = title };

        // Handled stops the dialog from closing itself when a button is pressed
        button.Accepting += (_, e) =>
        {
            action();
            e.Handled = true;
        };

        return button;
    }

    private void SyncState()
    {
        _state.Text = _text.Value ?? "";
        _state.MatchCase = _matchCase.Value == CheckState.Checked;
        _state.WholeWord = _wholeWord.Value == CheckState.Checked;
        _state.Regex = _regex.Value == CheckState.Checked;
    }

    private void Search(bool forwards)
    {
        SyncState();

        var outcome = FindRunner.Find(_editor, _state, forwards);

        _status.Text = outcome.Found
            ? (_state.Current is { } current ? $"Match {current}" : "")
            : outcome.Error ?? "Not found";

        _text.SetFocus();
    }
}