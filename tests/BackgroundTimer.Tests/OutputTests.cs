using BackgroundTimer.Services;
using ConsoleApplications.Tests.Common;

namespace BackgroundTimer.Tests;

/// <summary>
/// Runs the commands against a data file of their own, with the clock under the test's control (see <see cref="Clock"/>), so
/// a timer can be given an exact length. The start times are in the machine's own time zone, as that is how they are shown.
/// </summary>
public sealed partial class OutputTests : BaseOutputTest, IDisposable
{
    private static readonly DateTimeOffset Start = new(new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Local));

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("BackgroundTimerOutputTests");
    private readonly Func<DateTimeOffset> _realClock = Clock.Now;
    private DateTimeOffset _now = Start;

    public OutputTests() : base(typeof(Program))
    {
        Clock.Now = () => _now;
    }

    public void Dispose()
    {
        Clock.Now = _realClock;
        _root.Delete(true);
    }

    private string DataFile => Path.Combine(_root.FullName, "timers.json");

    /// <summary>Lets time pass.</summary>
    private void Advance(TimeSpan time) => _now += time;

    private void Advance(int seconds) => Advance(TimeSpan.FromSeconds(seconds));

    /// <summary>Runs a command against the test's data file, and returns what it exit code was.</summary>
    private Task<int> Run(params string[] args) => Program.Main([.. args, "--df", DataFile]);

    /// <summary>Runs a command and returns what it wrote (and forgets it, so the next one starts afresh).</summary>
    private async Task<string> Output(params string[] args)
    {
        OutputText.Clear();

        var result = await Run(args);
        result.ShouldBe(0, OutputText.ToString() + ErrorText);

        var text = OutputText.ToString();
        OutputText.Clear();

        return text;
    }
}
