using System.CommandLine;
using BackgroundTimer.Services;

namespace BackgroundTimer.Commands;

public sealed class StartCommand : NamedTimerCommand
{
    private readonly Option<bool> _force = new("-f", "--Force")
    {
        Description = "Start it again, even if there is one with that name already (which is lost)",
    };

    private readonly Option<bool> _quiet = new("-q", "--Quiet")
    {
        Description = "Don't say that it has started",
    };

    public StartCommand()
        : base("start", "Start a named Stopwatch")
    {
        Add(_force);
        Add(_quiet);

        Examples = ["build", "build -f -q"];

        SetAction(Run);
    }

    private int Run(ParseResult parseResult)
    {
        var name = TimerNameFrom(parseResult);
        var force = parseResult.GetValue(_force);
        var quiet = parseResult.GetValue(_quiet);

        var store = StoreFrom(parseResult);
        if (IsVerbose(parseResult))
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();
        TimerEntry timer = null!;

        store.Update(timers =>
        {
            if (timers.Find(name) is not null)
            {
                if (!force)
                    throw new InvalidOperationException($"Stopwatch '{name}' already exists");

                timers.Remove(name);
            }

            timer = TimerEntry.StartNew(name, now);
            timers.Add(timer);

            return true;
        });

        if (!quiet)
            parseResult.InvocationConfiguration.Output.WriteLine($"{timer.Name} started at {TimerFormatter.FormatTime(now.ToLocalTime(), "%H:%M:%S")}");

        return 0;
    }
}
