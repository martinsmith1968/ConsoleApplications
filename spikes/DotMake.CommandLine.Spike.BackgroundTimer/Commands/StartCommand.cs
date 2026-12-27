using BackgroundTimer.Services;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

[CliCommand(Name = "start", Description = "Start a named Stopwatch")]
[CliExamples("build", "build -f -q")]
public class StartCommand : NamedTimerSettings
{
    [CliOption(Aliases = ["-f"], Description = "Start it again, even if there is one with that name already (which is lost)")]
    public bool Force { get; set; }

    [CliOption(Aliases = ["-q"], Description = "Don't say that it has started")]
    public bool Quiet { get; set; }

    public int Run()
    {
        var store = Store;
        if (VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();
        TimerEntry timer = null!;

        store.Update(timers =>
        {
            if (timers.Find(Name) is not null)
            {
                if (!Force)
                    throw new InvalidOperationException($"Stopwatch '{Name}' already exists");

                timers.Remove(Name);
            }

            timer = TimerEntry.StartNew(Name, now);
            timers.Add(timer);

            return true;
        });

        if (!Quiet)
            Console.Out.WriteLine($"{timer.Name} started at {TimerFormatter.FormatTime(now.ToLocalTime(), "%H:%M:%S")}");

        return 0;
    }
}
