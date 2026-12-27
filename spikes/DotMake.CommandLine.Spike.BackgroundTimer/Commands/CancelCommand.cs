using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

[CliCommand(Name = "cancel", Description = "Cancel a Stopwatch - stop it without showing the elapsed time, and forget it")]
[CliExamples("build")]
public class CancelCommand : NamedTimerSettings
{
    public int Run()
    {
        var store = Store;
        if (VerboseOutput)
            TimerOutput.ShowDataFile(store);

        store.Update(timers =>
        {
            var timer = timers.Get(Name);

            if (VerboseOutput)
                TimerOutput.ShowTimer(timer);

            timers.Remove(Name);

            return true;
        });

        return 0;
    }
}
