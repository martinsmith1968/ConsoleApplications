using System.CommandLine;

namespace BackgroundTimer.Commands;

public sealed class CancelCommand : NamedTimerCommand
{
    public CancelCommand()
        : base("cancel", "Cancel a Stopwatch - stop it without showing the elapsed time, and forget it")
    {
        Examples = ["build"];

        SetAction(Run);
    }

    private int Run(ParseResult parseResult)
    {
        var name = TimerNameFrom(parseResult);

        var store = StoreFrom(parseResult);
        if (IsVerbose(parseResult))
            TimerOutput.ShowDataFile(store);

        store.Update(timers =>
        {
            var timer = timers.Get(name);

            if (IsVerbose(parseResult))
                TimerOutput.ShowTimer(timer);

            timers.Remove(name);

            return true;
        });

        return 0;
    }
}
