using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace TextViewer.UI;

/// <summary>A modal "Encoding" dialog : Auto, or an encoding by name or code page number. Enter applies it and closes the dialog; Esc closes it without.</summary>
internal sealed class EncodingDialog : Dialog
{
    private readonly Func<string, string?> _apply;
    private readonly TextField _text;
    private readonly Label _status;

    /// <param name="current">What the encoding is set to now (Auto, or the name it was given as)</param>
    /// <param name="apply">Reads the text as that encoding - returning why it couldn't (and the dialog stays open), or null once it has</param>
    public EncodingDialog(string current, Func<string, string?> apply)
    {
        _apply = apply;

        Title = "Encoding";
        Width = 64;
        Height = 11;

        var label = new Label { Text = "Encoding:", X = 1, Y = 1 };
        _text = new TextField { X = Pos.Right(label) + 1, Y = 1, Width = Dim.Fill(2), Value = current };
        _status = new Label { Text = "", X = 1, Y = 3, Width = Dim.Fill(1), Height = 1 };
        var hint = new Label { Text = "Auto, utf-8, utf-16, windows-1252, iso-8859-1, ascii, or a code page", X = 1, Y = 4, Width = Dim.Fill(1), Height = 1 };

        Add(label, _text, _status, hint);

        // Enter applies it - handled, so it doesn't close the dialog when the text isn't an encoding
        _text.Accepting += (_, e) =>
        {
            Apply();
            e.Handled = true;
        };

        var ok = CreateButton("_OK", Apply);
        var cancel = CreateButton("_Cancel", RequestStop);

        AddButton(ok);
        AddButton(cancel);

        // AddButton makes the last button the default - Enter should apply
        cancel.IsDefault = false;
        ok.IsDefault = true;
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

    private void Apply()
    {
        var error = _apply(_text.Value ?? "");

        if (error is not null)
        {
            _status.Text = error;
            return;
        }

        RequestStop();
    }
}