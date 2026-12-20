using BackgroundTimer.Services;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

[CliCommand(Name = "stop", Description = "Stop a Stopwatch, showing how long it ran, and forget it")]
[CliExamples("build", "build -a Done")]
public class StopCommand : NamedTimerSettings
{
    [CliOption(Aliases = ["-s"], Description = "Show the elapsed time")]
    public bool ShowElapsedTime { get; set; } = true;

    [CliOption(Aliases = ["-e"], Description = "The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
    public string ElapsedTimeFormat { get; set; } = TimerFormatter.DefaultActionFormat;

    [CliOption(Aliases = ["-a"], Required = false, Description = "Text to add to the end of the output")]
    public string? AdditionalText { get; set; }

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

            timer.Pause(now);

            if (ShowElapsedTime)
                TimerOutput.ShowElapsed(timer, ElapsedTimeFormat, "stopped", AdditionalText, now);

            timers.Remove(Name);

            return true;
        });

        return 0;
    }
}
