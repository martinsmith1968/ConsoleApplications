using System.Text;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.Testing;
using TextViewer.Services;
using TextViewer.UI;

namespace TextViewer.Tests;

/// <summary>
/// Runs the real <see cref="ViewerWindow"/>, headless (Terminal.Gui's ANSI driver and input injector), through a list of steps.
/// </summary>
/// <remarks>
/// Each step is run from a timer on the application's loop, so a step that opens a modal dialog (Ctrl+F) leaves the following
/// steps to run inside the dialog's loop - and the dialog is closed (Esc) by a later step.
/// </remarks>
internal sealed class ViewerSession
{
    private readonly string _path;
    private readonly bool _lineNumbers;
    private readonly int _tabWidth;
    private readonly string _syntax;
    private readonly int _line;
    private readonly int _column;
    private readonly bool _follow;
    private readonly Encoding? _encoding;
    private readonly IClipboard? _clipboard;
    private readonly List<Action<ViewerSession>> _steps = [];

    private IApplication _app = null!;
    private ViewerWindow _window = null!;
    private IInputInjector _injector = null!;

    /// <param name="extension">The file's extension - which is what "Auto" syntax highlighting goes by</param>
    /// <param name="follow">Start by following the file (the poll interval is short, so a test needn't wait long - or can call <see cref="ViewerWindow.Refresh"/>)</param>
    /// <param name="standardInput">Show the content as text piped in (see <see cref="Input"/>), rather than as a file</param>
    /// <param name="fileEncoding">What the file is written as (UTF-8, without a byte order mark, if not given)</param>
    /// <param name="encoding">What the viewer is asked to read it as - or null for Auto</param>
    /// <param name="clipboard">Where copied text goes - the headless driver would use the real clipboard, so tests that copy give a fake one</param>
    /// <param name="endOfInput">Whether the piped in content is all of it - or more is to come (<see cref="Input"/>)</param>
    public ViewerSession(string content, bool lineNumbers = false, int tabWidth = 4, string syntax = "None", string extension = ".txt", int line = 1, int column = 1, bool follow = false, bool standardInput = false, bool endOfInput = true, Encoding? fileEncoding = null, Encoding? encoding = null, IClipboard? clipboard = null)
    {
        _clipboard = clipboard;
        _follow = follow;
        _encoding = encoding;

        if (standardInput)
        {
            Input = new ControlledReader();
            Input.Push(content);

            if (endOfInput)
                Input.Complete();
        }
        _path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + extension);
        File.WriteAllText(_path, content, fileEncoding ?? new UTF8Encoding(false));
        _lineNumbers = lineNumbers;
        _tabWidth = tabWidth;
        _syntax = syntax;
        _line = line;
        _column = column;
    }

    /// <summary>What is piped in, when it is - so a step can add to it, end it or break it</summary>
    public ControlledReader? Input { get; }

    /// <summary>The file being viewed - so a step can add to it, or truncate it</summary>
    public string FilePath => _path;

    /// <summary>Text lines "1&lt;tab&gt;TAB", "2&lt;tab&gt;TAB" etc, with "needle" on every tenth line.</summary>
    public static string NumberedLines(int count) =>
        string.Join("\n", Enumerable.Range(1, count).Select(i => $"{i}\tTAB{(i % 10 == 0 ? " needle" : "")}"));

    /// <summary>The screen, as plain text, as captured by <see cref="Capture"/> - one entry per call</summary>
    public List<string> Screens { get; } = [];

    // The colours of each cell, for each of the screens (the driver is gone once the viewer has ended)
    private readonly List<Terminal.Gui.Drawing.Attribute?[,]> _attributes = [];

    /// <summary>What the steps did, for working out why a test failed</summary>
    public List<string> Log { get; } = [];

    public ViewerWindow Window => _window;

    /// <summary>The type of the view currently on top - the viewer itself, or a dialog.</summary>
    public string? TopView => _app.TopRunnable?.GetType().Name;

    public ViewerSession Step(Action<ViewerSession> step)
    {
        _steps.Add(step);
        return this;
    }

    /// <summary>
    /// Lets piped in text arrive : it is read on another thread, and added by the viewer's loop - which a step that sleeps lets run once it
    /// is over. (The step after that makes sure the loop has been round again.)
    /// </summary>
    public ViewerSession Wait(int milliseconds = 300) => Step(_ => Thread.Sleep(milliseconds)).Step(_ => { });

    public void Press(Key key) => _injector.InjectKey(key, new InputInjectionOptions { AutoProcess = true });

    public void Type(string text)
    {
        foreach (var c in text)
            Press(new Key(c));
    }

    /// <summary>Draws the screen and keeps a copy of it - the last one is <see cref="Screen"/></summary>
    public string Capture()
    {
        _app.LayoutAndDraw(true);
        Screens.Add(_app.Driver!.ToString());

        var contents = _app.Driver!.Contents!;
        var attributes = new Terminal.Gui.Drawing.Attribute?[contents.GetLength(0), contents.GetLength(1)];
        for (var row = 0; row < attributes.GetLength(0); row++)
            for (var column = 0; column < attributes.GetLength(1); column++)
                attributes[row, column] = contents[row, column].Attribute;
        _attributes.Add(attributes);

        return Screens[^1];
    }

    public string Screen => Screens[^1];

    /// <summary>
    /// The colours of the place <paramref name="text"/> appears on the screen as it was last captured (so call <see cref="Capture"/> first) - the first
    /// time it appears, or (counting the first on each row) the <paramref name="occurrence"/>th
    /// </summary>
    public Terminal.Gui.Drawing.Attribute? AttributeOf(string text, int occurrence = 1)
    {
        var rows = Screen.Split('\n');
        var seen = 0;
        for (var row = 0; row < rows.Length; row++)
        {
            var column = rows[row].IndexOf(text, StringComparison.Ordinal);
            if (column >= 0 && ++seen == occurrence)
                return _attributes[^1][row, column];
        }

        throw new InvalidOperationException($"\"{text}\" (number {occurrence}) is not on the screen:{Environment.NewLine}{Screen}");
    }

    /// <summary>The status bar's line</summary>
    public string StatusLine => Screen.Split('\n').Last(l => l.Trim().Length > 0);

    /// <param name="stopAfterSteps">False to leave it to the steps to end the viewer (e.g. Ctrl+Q) - otherwise it is stopped once they are done</param>
    public ViewerSession Run(bool stopAfterSteps = true)
    {
        try
        {
            using var app = Application.Create();
            app.ForceDriver = "ansi";
            app.Init();

            _app = app;
            _injector = app.GetInputInjector();

            var source = Input is null ? TextSource.FromFile(_path, _encoding) : TextSource.FromStream(StandardInput.Name, Input, _encoding);
            var options = new ViewerOptions(_lineNumbers, _tabWidth, _syntax, _line, _column, _follow, EncodingSelector.Describe(_encoding)) { Clipboard = _clipboard, PollInterval = TimeSpan.FromMilliseconds(50) };

            using var window = new ViewerWindow(app, source, options);
            _window = window;

            Exception? failure = null;
            var next = 0;

            // Each step is run by a timer, which first sets up the timer for the step after it. So when a step opens a modal dialog,
            // whose loop then blocks that step, the later steps (typing into it, closing it) still run - inside the dialog's loop.
            void ScheduleNext()
            {
                app.AddTimeout(TimeSpan.FromMilliseconds(50), () =>
                {
                    if (next >= _steps.Count)
                    {
                        if (stopAfterSteps)
                            app.RequestStop();

                        return false;
                    }

                    var step = _steps[next++];
                    Log.Add($"step {next}/{_steps.Count} starting, top={TopView}");
                    ScheduleNext();

                    if (failure is not null)
                        return false;

                    try
                    {
                        step(this);
                        Log.Add($"step {next} done, top={TopView}");
                    }
                    catch (Exception e)
                    {
                        failure = e;
                        Log.Add($"step {next} FAILED: {e}");
                        app.RequestStop();
                    }

                    return false;
                });
            }

            ScheduleNext();

            // A step that leaves a dialog open would never end otherwise
            var timedOut = false;
            app.AddTimeout(TimeSpan.FromSeconds(30), () =>
            {
                timedOut = true;
                app.RequestStop();
                return false;
            });

            app.Run(window);

            if (failure is not null)
                throw new InvalidOperationException("A step failed: " + failure.Message, failure);

            if (timedOut)
                throw new TimeoutException("The viewer was still running after 30 seconds - did a step leave a dialog open?" + Environment.NewLine + string.Join(Environment.NewLine, Log));
        }
        finally
        {
            File.Delete(_path);
        }

        return this;
    }
}
