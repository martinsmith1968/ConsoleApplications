using BackgroundTimer.Services;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

[CliCommand(Name = "elapsed", Description = "Show how long a Stopwatch has run so far, without interrupting it")]
[CliExamples("build", "build -a Compiled")]
public class ElapsedCommand : NamedTimerSettings
{
    [CliOption(Aliases = ["-e"], Description = "The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
    public string ElapsedTimeFormat { get; set; } = TimerFormatter.DefaultStateFormat;

    [CliOption(Aliases = ["-a"], Required = false, Description = "Text to add to the end of the output")]
    public string? AdditionalText { get; set; }

    public int Run()
    {
        var store = Store;
        if (VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var timer = store.Read().Get(Name);

        if (VerboseOutput)
            TimerOutput.ShowTimer(timer);

        TimerOutput.ShowElapsed(timer, ElapsedTimeFormat, string.Empty, AdditionalText, Clock.Now());

        return 0;
    }
}
