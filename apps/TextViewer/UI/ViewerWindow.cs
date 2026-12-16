using System.Text;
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
    private readonly CheckBox _followCheck;
    private readonly Shortcut _language;
    private readonly IHighlightingDefinition? _syntax;
    private readonly TailReader? _tail;
    private readonly TimeSpan _pollInterval;
    private readonly Dictionary<int, MenuItem> _tabItems = new();
    private bool _dialogOpen;
    private bool _following;
    private bool _polling;
    private bool _appending;
    private bool _fileMissing;

    /// <summary>The text control - exposed for the tests.</summary>
    internal Editor Editor => _editor;

    /// <summary>Whether the viewer is keeping up with the end of the file - exposed for the tests.</summary>
    internal bool Following => _following;

    public ViewerWindow(IApplication app, TextSource source, ViewerOptions options)
    {
        _app = app;
        _tail = source.Tail;
        _pollInterval = options.PollInterval;
        _following = options.Follow && _tail is not null;

        Title = source.Name;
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
            IndentationSize = options.TabWidth,
            Text = source.Text
        };

        // Following starts at the end, as tail does
        var startOffset = _following ? TextLength : StartOffset(options.Line, options.Column);
        _editor.CaretOffset = startOffset;
        _editor.GutterOptions = options.LineNumbers ? GutterOptions.LineNumbers : GutterOptions.None;
        _editor.FindRequested += (_, _) => ShowFind();
        _editor.CaretChanged += (_, _) =>
        {
            StopFollowingIfMovedAway();
            UpdatePosition();
        };
        _editor.KeyDown += (_, key) =>
        {
            // The editor extends an existing selection (e.g. the last find match) when jumping to the start / end, rather than clearing it
            if (key == Key.Home.WithCtrl)
                GoTo(0);
            else if (key == Key.End.WithCtrl)
                GoTo(TextLength);
            else if (key == Key.F.WithShift || key.AsRune == new Rune('F'))
                ToggleFollow();
            else if (key == Key.G.WithCtrl)
                ShowGoTo();
            else
                return;

            key.Handled = true;
        };

        // What the menu switches on : the language asked for, or else the one for the extension
        _syntax = SyntaxSelector.Resolve(SyntaxSelector.IsNone(options.Syntax) ? SyntaxSelector.Auto : options.Syntax, source.Name);
        _editor.HighlightingDefinition = SyntaxSelector.IsNone(options.Syntax) ? null : _syntax;

        _lineNumbersCheck = new CheckBox { Title = "_Line Numbers", Value = ToCheckState(options.LineNumbers) };
        _wordWrapCheck = new CheckBox { Title = "_Word Wrap", Value = ToCheckState(false) };
        _syntaxCheck = new CheckBox { Title = "_Syntax Highlighting", Value = ToCheckState(_editor.HighlightingDefinition is not null) };
        _followCheck = new CheckBox { Title = "_Follow", Value = ToCheckState(_following) };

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
            app.Invoke(() => GoTo(_following ? TextLength : startOffset));

        if (_following)
            StartPolling();

        UpdatePosition();
        UpdateLanguage();
        SyncTabWidths(options.TabWidth);
    }

    private int TextLength => _editor.Document?.TextLength ?? 0;

    private MenuBar CreateMenuBar()
    {
        var tabItems = TabWidths
            .Select(w =>
            {
                var item = new MenuItem($"Tab Width {w}", "", () => SetTabWidth(w), null);
                _tabItems[w] = item;
                return item;
            });

        var options = new List<MenuItem>
        {
            new("_Line Numbers", "", ToggleLineNumbers, null) { CommandView = _lineNumbersCheck },
            new("_Word Wrap", "", ToggleWordWrap, null) { CommandView = _wordWrapCheck },
            new("_Syntax Highlighting", "", ToggleSyntax, null) { CommandView = _syntaxCheck }
        };

        // Only a file can grow
        if (_tail is not null)
            options.Add(new MenuItem("_Follow", "Shift+F", ToggleFollow, null) { CommandView = _followCheck });

        options.AddRange(tabItems);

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
                new MenuItem("Find _Previous", Key.F3.WithShift, () => FindAgain(forwards: false)),
                new MenuItem("_Go to Line...", Key.G.WithCtrl, ShowGoTo)
            ]),
            new MenuBarItem("_Options", options.ToArray())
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

    //----------------------------------------------------------------------------------------------
    // Follow

    private void ToggleFollow() => SetFollow(!_following);

    private void SetFollow(bool on)
    {
        // Text from standard input can't grow
        if (_tail is null || _following == on)
            return;

        _following = on;
        _followCheck.Value = ToCheckState(on);

        if (on)
        {
            Refresh();
            GoTo(TextLength);
            StartPolling();
        }

        UpdatePosition();
    }

    /// <summary>Following ends when the caret is moved away from the end of the text (scrolling back up to read something)</summary>
    private void StopFollowingIfMovedAway()
    {
        if (_following && !_appending && _editor.CaretOffset != TextLength)
            SetFollow(false);
    }

    private void StartPolling()
    {
        if (_polling)
            return;

        _polling = true;
        _app.AddTimeout(_pollInterval, () =>
        {
            if (!_following)
            {
                _polling = false;
                return false;
            }

            Refresh();
            return true;
        });
    }

    /// <summary>
    /// Adds whatever has been written to the end of the file since it was last read (or reloads it, if it was truncated), and - if following -
    /// moves to the end.
    /// </summary>
    internal void Refresh()
    {
        if (_tail is null)
            return;

        TailUpdate update;
        try
        {
            update = _tail.ReadNew();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Something else has the file for the moment - what is on screen is still right, so try again next time
            return;
        }

        // A file that has gone isn't an error - what was read stays on screen, and it is read again if it comes back
        if (update.Missing != _fileMissing)
        {
            _fileMissing = update.Missing;
            UpdatePosition();
        }

        if (update.IsEmpty)
            return;

        _appending = true;
        try
        {
            if (update.Reset)
                _editor.Text = update.Text;
            else if (_editor.Document is { } document)
                document.Insert(document.TextLength, update.Text);

            _editor.ClearSelection();
            _editor.CaretOffset = _following ? TextLength : Math.Min(_editor.CaretOffset, update.Reset ? 0 : TextLength);
        }
        finally
        {
            _appending = false;
        }

        UpdatePosition();
    }

    //----------------------------------------------------------------------------------------------
    // Dialogs

    private void ShowFind()
    {
        RunDialog(() =>
        {
            // Start from what is selected, if anything
            if (_editor.HasSelection && !_editor.SelectedText.Contains('\n'))
                _find.Text = _editor.SelectedText;

            return new FindDialog(_editor, _find);
        });
    }

    private void ShowGoTo()
    {
        RunDialog(() => new GoToDialog(_editor.Document?.LineCount ?? 1, (line, column) => GoTo(StartOffset(line, column))));
    }

    private void RunDialog(Func<Dialog> create)
    {
        if (_dialogOpen)
            return;

        _dialogOpen = true;
        try
        {
            using var dialog = create();
            _app.Run(dialog);
        }
        finally
        {
            _dialogOpen = false;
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
        _position.Title = $"Ln {location.Line}/{document.LineCount}  Col {location.Column}{(_following ? (_fileMissing ? "  [file deleted]" : "  [following]") : "")}";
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
