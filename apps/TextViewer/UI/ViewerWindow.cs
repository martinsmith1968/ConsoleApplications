using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Editor;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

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
    private readonly Dictionary<int, MenuItem> _tabItems = new();
    private bool _findOpen;

    /// <summary>The text control - exposed for the tests.</summary>
    internal Editor Editor => _editor;

    public ViewerWindow(IApplication app, string path, bool lineNumbers, int tabWidth)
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
        _editor.CaretOffset = 0;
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

        _lineNumbersCheck = new CheckBox { Title = "_Line Numbers", Value = ToCheckState(lineNumbers) };
        _wordWrapCheck = new CheckBox { Title = "_Word Wrap", Value = ToCheckState(false) };

        var menu = CreateMenuBar();

        _position = new Shortcut { Title = "", CanFocus = false };
        var status = new StatusBar(
        [
            new Shortcut(Key.F.WithCtrl, "Find", ShowFind),
            new Shortcut(Key.F3, "Next", () => FindAgain(forwards: true)),
            new Shortcut(Key.F3.WithShift, "Previous", () => FindAgain(forwards: false)),
            new Shortcut(Key.Q.WithCtrl, "Quit", Quit),
            _position
        ]);

        Add(menu, _editor, status);
        UpdatePosition();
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

    private void GoTo(int offset)
    {
        _editor.ClearSelection();
        _editor.CaretOffset = offset;
    }

    private void Quit() => _app.RequestStop();

    private static CheckState ToCheckState(bool value) => value ? CheckState.Checked : CheckState.UnChecked;
}
