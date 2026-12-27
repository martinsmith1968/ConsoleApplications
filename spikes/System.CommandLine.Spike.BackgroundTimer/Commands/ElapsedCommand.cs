using System.CommandLine;
using BackgroundTimer.Services;

namespace BackgroundTimer.Commands;

public sealed class ElapsedCommand : NamedTimerCommand
{
    private readonly Option<string> _elapsedTimeFormat = new("-e", "--ElapsedTimeFormat")
    {
        Description = "The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes",
        DefaultValueFactory = _ => TimerFormatter.DefaultStateFormat,
    };

    private readonly Option<string?> _additionalText = new("-a", "--AdditionalText")
    {
        Description = "Text to add to the end of the output",
    };

    public ElapsedCommand()
        : base("elapsed", "Show how long a Stopwatch has run so far, without interrupting it")
    {
        Add(_elapsedTimeFormat);
        Add(_additionalText);

        Examples = ["build", "build -a Compiled"];

        SetAction(Run);
    }

    private int Run(ParseResult parseResult)
    {
        var name = TimerNameFrom(parseResult);

        var store = StoreFrom(parseResult);
        if (IsVerbose(parseResult))
            TimerOutput.ShowDataFile(store);

        var timer = store.Read().Get(name);

        if (IsVerbose(parseResult))
            TimerOutput.ShowTimer(timer);

        TimerOutput.ShowElapsed(timer, parseResult.GetRequiredValue(_elapsedTimeFormat), string.Empty, parseResult.GetValue(_additionalText), Clock.Now());

        return 0;
    }
}
