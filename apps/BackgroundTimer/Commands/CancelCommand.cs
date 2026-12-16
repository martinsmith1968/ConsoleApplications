using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

[Description("Cancel a Stopwatch - stop it without showing the elapsed time, and forget it")]
public sealed class CancelCommand : Command<CancelCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "cancel";

    public sealed class Settings : NamedTimerSettings;

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "cancel", "build" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var store = settings.Store;
        if (settings.VerboseOutput)
            TimerOutput.ShowDataFile(store);

        store.Update(timers =>
        {
            var timer = timers.Get(settings.Name);

            if (settings.VerboseOutput)
                TimerOutput.ShowTimer(timer);

            timers.Remove(settings.Name);

            return true;
        });

        return 0;
    }
}
