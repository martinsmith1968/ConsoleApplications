using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Editor;
using Terminal.Gui.Editor.Highlighting;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using TextViewer.Services;

namespace TextViewer.UI;

/// <summary>The full screen viewer : menu bar, a read-only scrollable editor and a status bar.</summary>
internal sealed class ViewerWindow : Window
{
    private static readonly int[] TabWidths = [2, 4, 8];

    private readonly IApplication _app;
    private readonly FindState _find = new();
    private readonly Editor _editor;
    private readonly Shortcut _position;
    private readonly CheckBox _lineNumbersCheck;
    private readonly CheckBox _wordWrapCheck;
    private readonly CheckBox _syntaxCheck;
    private readonly Shortcut _language;
    private readonly IHighlightingDefinition? _syntax;
    private readonly Dictionary<int, MenuItem> _tabItems = new();
    private bool _findOpen;

    /// <summary>The text control - exposed for the tests.</summary>
    internal Editor Editor => _editor;

    /// <param name="syntax">Auto, None or a language name - see <see cref="SyntaxSelector"/></param>
    /// <param name="line">The line to start on, counting from 1 (the last line if there are fewer)</param>
    /// <param name="column">The column to start at, counting from 1 (the end of the line if it is shorter)</param>
    public ViewerWindow(IApplication app, string path, bool lineNumbers, int tabWidth, string syntax, int line = 1, int column = 1)
    {
        _app = app;

        Title = Path.GetFileName(path);
        BorderStyle = LineStyle.None;
        X = 0;
        Y = 0;
        Width = Dim.Fill();
        Height = Dim.Fill();

        _editor = new Editor
        {
            X = 0,
            Y = 1,
            Width = Dim.Fill(),
            Height = Dim.Fill(1),
            ReadOnly = true,
            ViewportSettings = ViewportSettingsFlags.HasScrollBars,
            IndentationSize = tabWidth,
            Text = File.ReadAllText(path)
        };
        var startOffset = StartOffset(line, column);
        _editor.CaretOffset = startOffset;
        _editor.GutterOptions = lineNumbers ? GutterOptions.LineNumbers : GutterOptions.None;
        _editor.FindRequested += (_, _) => ShowFind();
        _editor.CaretChanged += (_, _) => UpdatePosition();
        _editor.KeyDown += (_, key) =>
        {
            // The editor extends an existing selection (e.g. the last find match) when jumping to the start / end, rather than clearing it
            if (key == Key.Home.WithCtrl)
                GoTo(0);
            else if (key == Key.End.WithCtrl)
                GoTo(_editor.Document?.TextLength ?? 0);
            else
                return;

            key.Handled = true;
        };

        // What the menu switches on : the language asked for, or else the one for the extension
        _syntax = SyntaxSelector.Resolve(SyntaxSelector.IsNone(syntax) ? SyntaxSelector.Auto : syntax, path);
        _editor.HighlightingDefinition = SyntaxSelector.IsNone(syntax) ? null : _syntax;

        _lineNumbersCheck = new CheckBox { Title = "_Line Numbers", Value = ToCheckState(lineNumbers) };
        _wordWrapCheck = new CheckBox { Title = "_Word Wrap", Value = ToCheckState(false) };
        _syntaxCheck = new CheckBox { Title = "_Syntax Highlighting", Value = ToCheckState(_editor.HighlightingDefinition is not null) };

        var menu = CreateMenuBar();

        _language = new Shortcut { Title = "", CanFocus = false };
        _position = new Shortcut { Title = "", CanFocus = false };
        var status = new StatusBar(
        [
            new Shortcut(Key.F.WithCtrl, "Find", ShowFind),
            new Shortcut(Key.F3, "Next", () => FindAgain(forwards: true)),
            new Shortcut(Key.F3.WithShift, "Previous", () => FindAgain(forwards: false)),
            new Shortcut(Key.Q.WithCtrl, "Quit", Quit),
            _language,
            _position
        ]);

        Add(menu, _editor, status);
        // Moving the caret before the first layout doesn't scroll to it, so do it again once the viewer is up
        if (startOffset > 0)
            app.Invoke(() => GoTo(startOffset));

        UpdatePosition();
        UpdateLanguage();
        SyncTabWidths(tabWidth);
    }

    private MenuBar CreateMenuBar()
    {
        var tabItems = TabWidths
            .Select(w =>
            {
                var item = new MenuItem($"Tab Width {w}", "", () => SetTabWidth(w), null);
                _tabItems[w] = item;
                return item;
            });

        return new MenuBar(
        [
            new MenuBarItem("_File",
            [
                new MenuItem("_Quit", Key.Q.WithCtrl, Quit)
            ]),
            new MenuBarItem("_Search",
            [
                new MenuItem("_Find...", Key.F.WithCtrl, ShowFind),
                new MenuItem("Find _Next", Key.F3, () => FindAgain(forwards: true)),
                new MenuItem("Find _Previous", Key.F3.WithShift, () => FindAgain(forwards: false))
            ]),
            new MenuBarItem("_Options",
            [
                new MenuItem("_Line Numbers", "", ToggleLineNumbers, null) { CommandView = _lineNumbersCheck },
                new MenuItem("_Word Wrap", "", ToggleWordWrap, null) { CommandView = _wordWrapCheck },
                new MenuItem("_Syntax Highlighting", "", ToggleSyntax, null) { CommandView = _syntaxCheck },
                ..tabItems
            ])
        ]);
    }

    private void ToggleLineNumbers()
    {
        var on = _editor.GutterOptions == GutterOptions.None;
        _editor.GutterOptions = on ? GutterOptions.LineNumbers : GutterOptions.None;
        _lineNumbersCheck.Value = ToCheckState(on);
    }

    private void ToggleWordWrap()
    {
        _editor.WordWrap = !_editor.WordWrap;
        _wordWrapCheck.Value = ToCheckState(_editor.WordWrap);
    }

    private void ToggleSyntax()
    {
        // Nothing to switch on when there is no language for the file
        var on = _editor.HighlightingDefinition is null && _syntax is not null;
        _editor.HighlightingDefinition = on ? _syntax : null;
        _syntaxCheck.Value = ToCheckState(on);
        UpdateLanguage();
    }

    private void UpdateLanguage() => _language.Title = _editor.HighlightingDefinition?.Name ?? "Plain text";

    private void SetTabWidth(int width)
    {
        _editor.IndentationSize = width;
        SyncTabWidths(width);
    }

    private void SyncTabWidths(int current)
    {
        foreach (var (width, item) in _tabItems)
            item.Title = $"{(width == current ? "(o)" : "( )")} Tab Width {width}";
    }

    private void ShowFind()
    {
        if (_findOpen)
            return;

        _findOpen = true;
        try
        {
            // Start from what is selected, if anything
            if (_editor.HasSelection && !_editor.SelectedText.Contains('\n'))
                _find.Text = _editor.SelectedText;

            using var dialog = new FindDialog(_editor, _find);
            _app.Run(dialog);
        }
        finally
        {
            _findOpen = false;
            _editor.SetFocus();
        }
    }

    private void FindAgain(bool forwards)
    {
        if (string.IsNullOrEmpty(_find.Text))
        {
            ShowFind();
            return;
        }

        if (!FindRunner.Find(_editor, _find, forwards))
            _position.Title = $"\"{_find.Text}\" not found";
    }

    private void UpdatePosition()
    {
        if (_editor.Document is not { } document)
            return;

        var location = document.GetLocation(_editor.CaretOffset);
        _position.Title = $"Ln {location.Line}/{document.LineCount}  Col {location.Column}";
    }

    /// <summary>The offset of a (1 based) line and column, kept within the text</summary>
    private int StartOffset(int line, int column)
    {
        if (_editor.Document is not { } document)
            return 0;

        var documentLine = document.GetLineByNumber(Math.Clamp(line, 1, document.LineCount));

        return documentLine.Offset + Math.Clamp(column - 1, 0, documentLine.Length);
    }

    private void GoTo(int offset)
    {
        _editor.ClearSelection();
        _editor.CaretOffset = offset;
    }

    private void Quit() => _app.RequestStop();

    private static CheckState ToCheckState(bool value) => value ? CheckState.Checked : CheckState.UnChecked;
}
