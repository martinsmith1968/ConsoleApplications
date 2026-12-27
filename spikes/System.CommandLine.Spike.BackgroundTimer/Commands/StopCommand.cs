using System.CommandLine;
using BackgroundTimer.Services;

namespace BackgroundTimer.Commands;

public sealed class StopCommand : NamedTimerCommand
{
    private readonly Option<bool> _showElapsedTime = new("-s", "--ShowElapsedTime")
    {
        Description = "Show the elapsed time",
        DefaultValueFactory = _ => true,
    };

    private readonly Option<string> _elapsedTimeFormat = new("-e", "--ElapsedTimeFormat")
    {
        Description = "The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes",
        DefaultValueFactory = _ => TimerFormatter.DefaultActionFormat,
    };

    private readonly Option<string?> _additionalText = new("-a", "--AdditionalText")
    {
        Description = "Text to add to the end of the output",
    };

    public StopCommand()
        : base("stop", "Stop a Stopwatch, showing how long it ran, and forget it")
    {
        Add(_showElapsedTime);
        Add(_elapsedTimeFormat);
        Add(_additionalText);

        Examples = ["build", "build -a Done"];

        SetAction(Run);
    }

    private int Run(ParseResult parseResult)
    {
        var name = TimerNameFrom(parseResult);
        var showElapsedTime = parseResult.GetValue(_showElapsedTime);
        var elapsedTimeFormat = parseResult.GetRequiredValue(_elapsedTimeFormat);
        var additionalText = parseResult.GetValue(_additionalText);

        var store = StoreFrom(parseResult);
        if (IsVerbose(parseResult))
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();

        store.Update(timers =>
        {
            var timer = timers.Get(name);

            if (IsVerbose(parseResult))
                TimerOutput.ShowTimer(timer);

            timer.Pause(now);

            if (showElapsedTime)
                TimerOutput.ShowElapsed(timer, elapsedTimeFormat, "stopped", additionalText, now);

            timers.Remove(name);

            return true;
        });

        return 0;
    }
}
