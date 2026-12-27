using System.CommandLine;
using BackgroundTimer.Services;

namespace BackgroundTimer.Commands;

public sealed class ResumeCommand : NamedTimerCommand
{
    private readonly Option<bool> _showElapsedTime = new("-s", "--ShowElapsedTime")
    {
        Description = "Show the elapsed time",
    };

    private readonly Option<string> _elapsedTimeFormat = new("-e", "--ElapsedTimeFormat")
    {
        Description = "The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes",
        DefaultValueFactory = _ => TimerFormatter.DefaultStateFormat,
    };

    private readonly Option<string?> _additionalText = new("-a", "--AdditionalText")
    {
        Description = "Text to add to the end of the output",
    };

    private readonly Option<bool> _ignoreInvalidState = new("-i", "--IgnoreInvalidState")
    {
        Description = "Don't fail if the Stopwatch is in the wrong state for this - just carry on",
    };

    public ResumeCommand()
        : base("resume", "Resume a paused Stopwatch")
    {
        Add(_showElapsedTime);
        Add(_elapsedTimeFormat);
        Add(_additionalText);
        Add(_ignoreInvalidState);

        Examples = ["build", "build -s"];

        SetAction(Run);
    }

    private int Run(ParseResult parseResult)
    {
        var name = TimerNameFrom(parseResult);
        var showElapsedTime = parseResult.GetValue(_showElapsedTime);
        var elapsedTimeFormat = parseResult.GetRequiredValue(_elapsedTimeFormat);
        var additionalText = parseResult.GetValue(_additionalText);
        var ignoreInvalidState = parseResult.GetValue(_ignoreInvalidState);

        var store = StoreFrom(parseResult);
        if (IsVerbose(parseResult))
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();

        store.Update(timers =>
        {
            var timer = timers.Get(name);

            if (IsVerbose(parseResult))
                TimerOutput.ShowTimer(timer);

            if (!timer.CanResume && !ignoreInvalidState)
                throw new InvalidOperationException($"Stopwatch '{timer.Name}' is not in the correct state to resume - {timer.State}");

            timer.Resume(now);

            parseResult.InvocationConfiguration.Output.WriteLine($"{timer.Name} resumed");

            if (showElapsedTime)
                TimerOutput.ShowElapsed(timer, elapsedTimeFormat, "resumed", additionalText, now);

            return true;
        });

        return 0;
    }
}
