using BackgroundTimer.Services;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

[CliCommand(Name = "resume", Description = "Resume a paused Stopwatch")]
[CliExamples("build", "build -s")]
public class ResumeCommand : NamedTimerSettings
{
    [CliOption(Aliases = ["-s"], Description = "Show the elapsed time")]
    public bool ShowElapsedTime { get; set; }

    [CliOption(Aliases = ["-e"], Description = "The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
    public string ElapsedTimeFormat { get; set; } = TimerFormatter.DefaultStateFormat;

    [CliOption(Aliases = ["-a"], Required = false, Description = "Text to add to the end of the output")]
    public string? AdditionalText { get; set; }

    [CliOption(Aliases = ["-i"], Description = "Don't fail if the Stopwatch is in the wrong state for this - just carry on")]
    public bool IgnoreInvalidState { get; set; }

    public int Run()
    {
        var store = Store;
        if (VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();

        store.Update(timers =>
        {
            var timer = timers.Get(Name);

            if (VerboseOutput)
                TimerOutput.ShowTimer(timer);

            if (!timer.CanResume && !IgnoreInvalidState)
                throw new InvalidOperationException($"Stopwatch '{timer.Name}' is not in the correct state to resume - {timer.State}");

            timer.Resume(now);

            Console.Out.WriteLine($"{timer.Name} resumed");

            if (ShowElapsedTime)
                TimerOutput.ShowElapsed(timer, ElapsedTimeFormat, "resumed", AdditionalText, now);

            return true;
        });

        return 0;
    }
}
