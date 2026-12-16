using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.Testing;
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
    private readonly List<Action<ViewerSession>> _steps = [];

    private IApplication _app = null!;
    private ViewerWindow _window = null!;
    private IInputInjector _injector = null!;

    public ViewerSession(string content, bool lineNumbers = false, int tabWidth = 4)
    {
        _path = Path.GetTempFileName();
        File.WriteAllText(_path, content);
        _lineNumbers = lineNumbers;
        _tabWidth = tabWidth;
    }

    /// <summary>Text lines "1&lt;tab&gt;TAB", "2&lt;tab&gt;TAB" etc, with "needle" on every tenth line.</summary>
    public static string NumberedLines(int count) =>
        string.Join("\n", Enumerable.Range(1, count).Select(i => $"{i}\tTAB{(i % 10 == 0 ? " needle" : "")}"));

    /// <summary>The screen, as plain text, as captured by <see cref="Capture"/> - one entry per call</summary>
    public List<string> Screens { get; } = [];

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
        return Screens[^1];
    }

    public string Screen => Screens[^1];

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

            using var window = new ViewerWindow(app, _path, _lineNumbers, _tabWidth);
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
