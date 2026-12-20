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
    private readonly TextReader? _stream;
    private readonly CancellationTokenSource _streamCancellation = new();
    private readonly object _pendingLock = new();
    private readonly StringBuilder _pending = new();
    private readonly TimeSpan _pollInterval;
    private readonly IClipboard? _clipboard;
    private readonly Dictionary<int, MenuItem> _tabItems = new();
    private bool _dialogOpen;
    private bool _following;
    private bool _polling;
    private bool _appending;
    private bool _fileMissing;
    private readonly Encoding? _streamEncoding;
    private string _encodingSetting;
    private bool _drainScheduled;
    private bool _streamEnded;

    /// <summary>The text control - exposed for the tests.</summary>
    internal Editor Editor => _editor;

    /// <summary>Whether the viewer is keeping up with the end of the file - exposed for the tests.</summary>
    internal bool Following => _following;

    public ViewerWindow(IApplication app, TextSource source, ViewerOptions options)
    {
        _app = app;
        _find.SearchFinished += UpdatePosition;
        _tail = source.Tail;
        _stream = source.Stream;
        _streamEncoding = source.Encoding;
        _encodingSetting = options.Encoding;
        _pollInterval = options.PollInterval;
        _clipboard = options.Clipboard;
        _following = options.Follow && CanFollow;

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
            else if (key == Key.C.WithCtrl)
                CopySelection();
            else if (key == Key.F3)
                FindAgain(forwards: true); // the editor would find the next match itself, but not say which it is
            else if (key == Key.F3.WithShift)
                FindAgain(forwards: false);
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

        if (_stream is not null)
            StartStreaming(_stream);

        UpdatePosition();
        UpdateLanguage();
        SyncTabWidths(options.TabWidth);
    }

    private int TextLength => _editor.Document?.TextLength ?? 0;

    /// <summary>Only text that grows can be followed : a file, or what is piped in</summary>
    private bool CanFollow => _tail is not null || _stream is not null;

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

        if (CanFollow)
            options.Add(new MenuItem("_Follow", "Shift+F", ToggleFollow, null) { CommandView = _followCheck });

        options.AddRange(tabItems);

        // Only a file can be read again as something else - what has been piped in has been turned into text already
        if (_tail is not null)
            options.Add(new MenuItem("_Encoding...", "", ShowEncoding, null));

        return new MenuBar(
        [
            new MenuBarItem("_File",
            [
                new MenuItem("_Quit", Key.Q.WithCtrl, Quit)
            ]),
            new MenuBarItem("_Edit",
            [
                new MenuItem("_Copy", Key.C.WithCtrl, CopySelection),
                new MenuItem("Select _All", Key.A.WithCtrl, SelectAll)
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

    /// <summary>Puts what is selected on the clipboard (as it is in the text, line endings and all), and says so - or says why not</summary>
    private void CopySelection()
    {
        if (!_editor.HasSelection)
        {
            _position.Title = "Nothing selected to copy";
            return;
        }

        var text = _editor.SelectedText;

        _position.Title = TryCopy(text)
            ? $"Copied {text.Length:N0} character{(text.Length == 1 ? "" : "s")}"
            : "Couldn't copy to the clipboard";
    }

    private bool TryCopy(string text)
    {
        try
        {
            return (_clipboard ?? _app.Clipboard) is { } clipboard && clipboard.TrySetClipboardData(text);
        }
        catch (Exception)
        {
            // The clipboard can be held by another program (it throws, rather than saying no) - a failed copy mustn't end the viewer
            return false;
        }
    }

    private void SelectAll()
    {
        _editor.SelectAll();
        _editor.SetFocus();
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

    /// <summary>The status bar's language - and how the text is being read, if that isn't UTF-8 (the usual case, and the status bar is short of room)</summary>
    private void UpdateLanguage()
    {
        var language = _editor.HighlightingDefinition?.Name ?? "Plain text";
        var encoding = _tail?.CurrentEncoding ?? _streamEncoding;

        _language.Title = encoding is null || encoding.CodePage == Encoding.UTF8.CodePage ? language : $"{language}, {encoding.WebName}";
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

    //----------------------------------------------------------------------------------------------
    // Follow

    private void ToggleFollow() => SetFollow(!_following);

    private void SetFollow(bool on)
    {
        if (!CanFollow || _following == on)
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
        // Only a file is polled - piped in text arrives by itself
        if (_polling || _tail is null)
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

        Apply(update.Text, update.Reset);

        if (update.Reset)
            UpdateLanguage();
    }

    /// <summary>
    /// Adds text to the end (or, for a <paramref name="reset"/>, replaces all of it). When following that moves to the end; otherwise where
    /// you are - and what is selected - is left alone.
    /// </summary>
    private void Apply(string text, bool reset)
    {
        // Inserting at the caret (which is at the end, if the text was empty, or you are at the end) carries the caret - and drops the
        // selection - along with it, so where things were is put back unless following
        var caret = _editor.CaretOffset;
        var hadSelection = _editor.HasSelection;
        var selectionStart = _editor.SelectionStart;
        var selectionLength = _editor.SelectionLength;

        _appending = true;
        try
        {
            if (reset)
            {
                _editor.Text = text;
                _editor.CaretOffset = _following ? TextLength : 0;
            }
            else if (_editor.Document is { } document)
            {
                document.Insert(document.TextLength, text);

                if (!_following)
                {
                    _editor.CaretOffset = caret;

                    if (hadSelection)
                        _editor.SelectRange(selectionStart, selectionLength);
                }
            }

            if (_following)
            {
                _editor.ClearSelection();
                _editor.CaretOffset = TextLength;
            }
        }
        finally
        {
            _appending = false;
        }

        UpdatePosition();
    }

    //----------------------------------------------------------------------------------------------
    // Piped in text

    /// <summary>Reads the stream, on another thread, handing what arrives to the viewer</summary>
    private void StartStreaming(TextReader stream)
    {
        var cancellation = _streamCancellation.Token;

        _ = Task.Run(async () =>
        {
            var buffer = new char[4096];

            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    var count = await stream.ReadAsync(buffer.AsMemory(), cancellation);
                    if (count == 0)
                        break;

                    Enqueue(new string(buffer, 0, count));
                }
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException)
            {
                // The pipe broke, or the viewer is closing - either way, that is the end of it
            }

            PostToViewer(() =>
            {
                _streamEnded = true;
                UpdatePosition();
            });
        });
    }

    /// <summary>Holds what has arrived, and asks for it to be added - once, however much arrives before the viewer gets to it</summary>
    private void Enqueue(string text)
    {
        lock (_pendingLock)
        {
            _pending.Append(text);

            if (_drainScheduled)
                return;

            _drainScheduled = true;
        }

        PostToViewer(Drain);
    }

    private void Drain()
    {
        string text;
        lock (_pendingLock)
        {
            text = _pending.ToString();
            _pending.Clear();
            _drainScheduled = false;
        }

        if (text.Length > 0)
            Apply(text, reset: false);
    }

    private void PostToViewer(Action action)
    {
        if (_streamCancellation.IsCancellationRequested)
            return;

        try
        {
            _app.Invoke(action);
        }
        catch (ObjectDisposedException)
        {
            // The viewer has closed
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _streamCancellation.Cancel();

        base.Dispose(disposing);
    }

    //----------------------------------------------------------------------------------------------
    // Dialogs

    private void ShowFind()
    {
        RunDialog(() =>
        {
            // Start from what is selected, if anything (as it is, not as a pattern)
            if (_editor.HasSelection && !_editor.SelectedText.Contains('\n'))
                _find.Text = _find.Regex ? System.Text.RegularExpressions.Regex.Escape(_editor.SelectedText) : _editor.SelectedText;

            return new FindDialog(_editor, _find);
        });
    }

    private void ShowGoTo()
    {
        RunDialog(() => new GoToDialog(_editor.Document?.LineCount ?? 1, (line, column) => GoTo(StartOffset(line, column))));
    }

    private void ShowEncoding() => RunDialog(() => new EncodingDialog(_encodingSetting, ChangeEncoding));

    /// <summary>Reads the file again as <paramref name="setting"/> - keeping the line and column you are at. Returns why it can't, or null.</summary>
    private string? ChangeEncoding(string setting)
    {
        if (_tail is null)
            return "Only a file can be read again as another encoding";

        if (!EncodingSelector.TryParse(setting, out var encoding))
            return $"'{setting.Trim()}' is not an encoding";

        var location = _editor.Document?.GetLocation(_editor.CaretOffset);

        string text;
        try
        {
            _tail.SetEncoding(encoding);
            text = _tail.ReadAll();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"The file can't be read: {e.Message}";
        }

        _encodingSetting = string.IsNullOrWhiteSpace(setting) ? EncodingSelector.Auto : setting.Trim();
        Apply(text, reset: true);

        if (!_following && location is { } where)
            GoTo(StartOffset(where.Line, where.Column));

        UpdateLanguage();

        return null;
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

        var outcome = FindRunner.Find(_editor, _find, forwards);
        if (!outcome.Found)
            _position.Title = outcome.Error is { } error ? $"\"{_find.Text}\": {error}" : $"\"{_find.Text}\" not found";
    }

    private void UpdatePosition()
    {
        if (_editor.Document is not { } document)
            return;

        var location = document.GetLocation(_editor.CaretOffset);
        _position.Title = $"Ln {location.Line}/{document.LineCount}  Col {location.Column}{MatchNote()}{StatusNote()}";
    }

    /// <summary>Which match is selected, while it still is - moving away from it takes the note away</summary>
    private string MatchNote() =>
        _find.Current is { } match && _editor.HasSelection && _editor.SelectionStart == match.Start ? $"  [match {match}]" : "";

    /// <summary>What the status bar says about following / receiving, if anything</summary>
    private string StatusNote()
    {
        if (_fileMissing && _following)
            return "  [file deleted]";

        if (_stream is not null)
        {
            if (_streamEnded)
                return "  [end of input]";

            return _following ? "  [following]" : "  [receiving]";
        }

        return _following ? "  [following]" : "";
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
